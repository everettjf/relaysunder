using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
public static class AiScheduling
{
    // Bounded urgency bonus lets old requests overtake repeatedly urgent units.
    public static float Age(Unit u,float now)=>Math.Max(0,now-Math.Max(u.SchedulingStartedAt,Math.Max(0,u.LastRequest)));
    public static float Priority(Unit u,float now)=>Age(u,now)+(u.Source=="Pending"?12:0)+(u.Hp<u.MaxHp*.35f?20:0);
    public static bool Urgent(Simulation sim,Unit unit)=>unit.Hp<unit.MaxHp*Math.Max(.35f,unit.RetreatThreshold)&&OllamaBrain.IncomingThreats(sim,unit)>0;
    public static Unit[] Next(Simulation sim,bool adaptive=false,bool separateSupport=false)
    {
        var eligible=sim.Units.Where(u=>sim.AiReviewReason(u)!="").OrderByDescending(u=>Priority(u,sim.Time)).ThenBy(u=>u.Id).ToArray();
        if(eligible.Length==0)return Array.Empty<Unit>();
        var team=eligible.Where(u=>u.Team==eligible[0].Team);
        if(!adaptive)return team.Take(4).ToArray();
        team=team.Where(u=>u.Airborne==eligible[0].Airborne&&(!u.Airborne||u.Kind==eligible[0].Kind));
        if(separateSupport)team=team.Where(u=>(u.Kind==Kind.Medic)==(eligible[0].Kind==Kind.Medic));
        // Keep the oldest/most urgent leader so bounded priority still prevents starvation.
        // Do not pad urgent requests with ordinary work or bury an urgent unit in a large batch.
        return Urgent(sim,eligible[0])?team.Where(u=>Urgent(sim,u)).Take(2).ToArray():
            team.TakeWhile(u=>!Urgent(sim,u)).Take(8).ToArray();
    }
}
public partial class Main
{
    private Control aiPanel=null!;
    private Label aiReport=null!;
    private Button aiStatusButton=null!;
    private readonly Queue<double> inferenceSamples=new();
    private readonly Dictionary<int,float> eligibleSince=new();
    private BrainResult? lastInference;
    private int failedCalls,rejectedOrders,cancelledObsoleteCalls,consecutiveModelFailures;
    private float modelRetryAt,aiLongestQueueWait;
    private bool ModelTacticsDelayed(ulong now)=>model!=RulesOnlyModel&&consecutiveModelFailures==0&&
        (aiLongestQueueWait>=30||pending is {IsCompleted:false}&&!obsoleteRequestCancelled&&now>=inferenceStarted&&now-inferenceStarted>=10000);
    private void UpdateAiStatus(ulong now)
    {
        bool offline=model!=RulesOnlyModel&&consecutiveModelFailures>0,slow=ModelTacticsDelayed(now);
        aiStatusButton.Text=Loc.T(offline?"AI fallback [F8]":slow?"AI delayed [F8]":"AI monitor [F8]");
        aiStatusButton.TooltipText=Loc.T(offline?"Model unavailable. Local rules and your orders remain active.":
            slow?"Model tactics are delayed. Local rules and your orders remain active.\nOpen the monitor to inspect response time and queue wait.":"Inspect model timing and the unit review queue.");
    }
    private int[] inFlight=Array.Empty<int>();
    private ulong inferenceStarted,nextAiDiagnosticsAt;
    private void ToggleAiMonitor(){aiPanel.Visible=!aiPanel.Visible;nextAiDiagnosticsAt=0;}
    private void ResetAiMetrics(){nextAiDiagnosticsAt=0;aiLongestQueueWait=0;ResetTrackedRequest();inferenceSamples.Clear();eligibleSince.Clear();lastInference=null;failedCalls=0;consecutiveModelFailures=0;modelRetryAt=0;rejectedOrders=0;cancelledObsoleteCalls=0;inFlight=Array.Empty<int>();}
    private void SetupAiDiagnostics()
    {
        aiStatusButton=ButtonAt(ui,"AI monitor [F8]",new(520,105),new(190,32),ToggleAiMonitor);
        StyleSidebarAction(aiStatusButton);
        aiPanel=Panel(ui,new(220,270),new(560,350),ink);aiPanel.Visible=false;
        LabelAt(aiPanel,"LOCAL AI / LIVE MONITOR",new(22,15),new(516,28),21,cyan);
        var scroll=new ScrollContainer{Position=new(22,55),Size=new(516,240),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        aiPanel.AddChild(scroll);
        aiReport=LabelAt(scroll,"",Vector2.Zero,new(498,0),14);
        aiReport.CustomMinimumSize=new(498,0);
        aiClose=ButtonAt(aiPanel,"Close [F8] / match continues while open",new(22,304),new(516,30),()=>aiPanel.Visible=false);
        SetupParticipantMonitor();
    }
    private void UpdateAiDiagnostics(ulong? observedAt=null)
    {
        aiStatusButton.Visible=running&&!drillMode&&!sim.Finished;
        if(!running||drillMode||sim.Finished){aiPanel.Visible=false;return;}
        if(sim.Participants!=null){UpdateParticipantMonitor();return;}
        aiPanel.Size=new(560,350);aiClose.Position=new(22,304);participantAiActions.Visible=false;
        ulong now=observedAt??Time.GetTicksMsec();
        UpdateAiStatus(now);
        if(model==RulesOnlyModel)
        {
            eligibleSince.Clear();
            aiReport.Text=Loc.T("RULES ONLY / no model requests\nEconomy: automatic mining and production orders.\nComputer: ground strike groups and drone raids.\nAir: scout sectors and intercept visible aircraft.\nTactical: danger retreat, shell evasion, drone repairs.\nPlayer: issue movement and attack commands.\nH holds position; Q releases manual control.\nSelect a model in the main menu for hybrid tactics.");
            return;
        }
        if(now<nextAiDiagnosticsAt)return;
        nextAiDiagnosticsAt=now+250;
        var eligible=sim.Units.Where(u=>sim.AiReviewReason(u)!=""&&!inFlight.Contains(u.Id)).ToArray();
        var liveIds=eligible.Select(u=>u.Id).ToHashSet();foreach(int id in eligibleSince.Keys.Where(id=>!liveIds.Contains(id)).ToArray())eligibleSince.Remove(id);
        foreach(var unit in eligible)if(!eligibleSince.ContainsKey(unit.Id))eligibleSince[unit.Id]=sim.Time;
        aiLongestQueueWait=eligible.Length==0?0:eligible.Max(u=>Math.Max(0,sim.Time-Math.Max(eligibleSince[u.Id],u.LastRequest)));
        UpdateAiStatus(now);
        if(!aiPanel.Visible)return;
        var samples=inferenceSamples.OrderBy(x=>x).ToArray();
        string timing=samples.Length==0?Loc.T("No completed calls yet"):Loc.F("Last {0} successful calls: median {1:F1}s / P95 {2:F1}s",samples.Length,samples[(samples.Length-1)/2],samples[(int)Math.Ceiling(samples.Length*.95)-1]);
        float oldest=aiLongestQueueWait;
        string active=pending==null?(consecutiveModelFailures>0?Loc.F("Local rules active / retry in {0}s",Math.Max(0,modelRetryAt-sim.Time)):Loc.T("Idle / waiting for next eligible batch")):pending.IsCompleted?Loc.T("Reply ready / resume to apply"):obsoleteRequestCancelled?Loc.T("Cancelling obsolete request..."):Loc.F("In flight: {0} units / {1:F1}s wall time",inFlight.Length,(Time.GetTicksMsec()-inferenceStarted)/1000.0);

        string tokens=lastInference==null?Loc.T("Token timing available after first reply"):Loc.F("Input {0} tokens / {1:F1}s; output {2} / {3:F1}s",lastInference.PromptTokens,lastInference.PromptSeconds,lastInference.OutputTokens,lastInference.OutputSeconds);
        aiReport.Text=Loc.F("{0}\n{1}\nDue: {2} / longest queue wait: {3:F1}s\nFailed: {4} / cancelled: {5} / rejected orders: {6}\n{7}\n{8}\nTactical units retreat in danger; Hornets continue raids.",
            active,timing,eligible.Length,oldest,failedCalls,cancelledObsoleteCalls,rejectedOrders,tokens,
            Loc.T(ModelTacticsDelayed(now)?"Model tactics delayed / local rules remain active.":"Hybrid AI: model tactics + local reactions."));
    }
}
