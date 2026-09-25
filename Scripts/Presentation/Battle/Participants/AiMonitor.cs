// AiMonitor.cs — 显示模型延迟、单位诊断和请求统计。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UpdateAiStatus、SelectedUnitDiagnostics、SetupAiDiagnostics、UpdateAiDiagnostics。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：显示模型延迟、单位诊断和请求统计；与同名 partial 类型共享状态。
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
    private string SelectedUnitDiagnostics()
    {
        var unit=sim.Units.FirstOrDefault(u=>u.Alive&&u.Team==LocalOwner&&!u.Building&&selected.Contains(u.Id));
        if(unit==null)return "";
        var age=unit.LastDecisionAt>=0?Loc.F("{0:F0}s ago",Math.Max(0,sim.Time-unit.LastDecisionAt)):Loc.T("None yet");
        return "\n\n"+Loc.F("Selected unit: {0} #{1} / {2}: {3} / decisions {4}",unit.Name,unit.Id,Loc.Maybe(unit.Source),Loc.Maybe(unit.Action),unit.Decisions)+
            "\n"+Loc.F("AI level: {0} / last decision: {1}",Loc.T(unit.AiLevel==0?"BASIC":"TACTICAL"),age)+
            "\n"+Loc.F("Reason: {0}",Loc.Maybe(unit.Reason));
    }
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
        aiStatusButton.Visible=false; // Available from the battle menu and F8.
        if(!running||drillMode||sim.Finished){aiPanel.Visible=false;return;}
        if(sim.Participants!=null){UpdateParticipantMonitor();return;}
        aiPanel.Size=new(560,350);aiClose.Position=new(22,304);participantAiActions.Visible=false;
        ulong now=observedAt??Time.GetTicksMsec();
        UpdateAiStatus(now);
        if(model==RulesOnlyModel)
        {
            eligibleSince.Clear();
            aiReport.Text=Loc.T("RULES ONLY / no model requests\nEconomy: automatic mining and production orders.\nComputer: ground strike groups and drone raids.\nAir: scout sectors and intercept visible aircraft.\nTactical: danger retreat, shell evasion, drone repairs.\nPlayer: issue movement and attack commands.\nH holds position; Q releases manual control.\nSelect a model in the main menu for hybrid tactics.")+SelectedUnitDiagnostics();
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
            Loc.T(ModelTacticsDelayed(now)?"Model tactics delayed / local rules remain active.":"Hybrid AI: model tactics + local reactions."))+SelectedUnitDiagnostics();
    }
}
