// DebriefUI.cs — 显示战斗结算并连接训练结束后的对战入口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupDebrief、UpdateDebrief、StartSkirmishAfterTraining。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Globalization;
namespace SignalFront;
// 本分文件负责：显示战斗结算并连接训练结束后的对战入口；与同名 partial 类型共享状态。
public partial class Main
{
    private Label debriefReason=null!,debriefStats=null!,debriefPlayer=null!,debriefOpponent=null!,debriefAdvice=null!;
    private Control debriefComparison=null!;
    private Button debriefSkirmish=null!,debriefReplay=null!,debriefMenu=null!,debriefWatch=null!;
    private ColorRect debriefShade=null!;
    private void SetupDebrief()
    {
        debriefShade=new ColorRect{Color=new Color(0,0,0,.55f),Size=ScreenSize,Visible=false,MouseFilter=Control.MouseFilterEnum.Stop};ui.AddChild(debriefShade);
        result=Panel(ui,new(260,225),new(680,330),ink);result.Visible=false;
        LabelAt(result,"AFTER ACTION REPORT",new(36,24),new(608,20),11,muted);
        outcome=LabelAt(result,"",new(36,53),new(608,44),32);
        debriefReason=LabelAt(result,"",new(36,107),new(608,56),14,muted);
        debriefStats=LabelAt(result,"",new(36,180),new(608,44),13);
        debriefComparison=new Control{Position=new(36,232),Size=new(608,154),MouseFilter=Control.MouseFilterEnum.Ignore};result.AddChild(debriefComparison);
        LabelAt(debriefComparison,"BATTLE SUMMARY",Vector2.Zero,new(280,22),12,muted);
        // This caption denotes the allied side, not an interactive UI accent.
        LabelAt(debriefComparison,"YOU",new(290,0),new(135,22),12).AddThemeColorOverride("font_color",cyan);
        LabelAt(debriefComparison,"OPPONENT",new(440,0),new(160,22),12,red);
        LabelAt(debriefComparison,"Credits earned\nUnits built\nSurviving combat units\nCredits remaining\nUnits and structures lost\nEnemy losses inflicted",new(0,28),new(280,126),13,muted);
        debriefPlayer=LabelAt(debriefComparison,"",new(290,28),new(135,126),13);
        debriefOpponent=LabelAt(debriefComparison,"",new(440,28),new(160,126),13);
        debriefAdvice=LabelAt(result,"",new(36,401),new(608,84),13,muted);
        debriefAdvice.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        debriefSkirmish=ButtonAt(result,"Start skirmish  →",new(36,244),new(608,40),()=>{if(debriefNextMission is {} next)StartCampaignMission(next);else StartSkirmishAfterTraining();});
        debriefSkirmish.Visible=false;
        debriefReplay=ButtonAt(result,"Play again",new(36,254),new(292,40),()=>
        {
            if(sim.Mission is {} mission)
            {
                if(editorPlaytest)StartEditorPlaytest(Simulation.ForMission(mission.Definition,sim.CaptureCustomMap()));
                else StartCampaignMission(mission.Definition);
            }
            else if(navalTraining)StartNavalTraining();
            else if(tutorial!=null)StartTutorial();
            else if(drillMode)StartSiegeDrill();
            else if(sim.Participants!=null)StartParticipantMatch(sim.Participants);
            else StartMatch(sim.ModernControls,sim.OpponentStyle);
        });
        debriefWatch=ButtonAt(result,"Watch this recording",new(36,454),new(608,34),WatchDebriefRecording);
        debriefWatch.Visible=false;
        debriefMenu=ButtonAt(result,"Main menu",new(352,254),new(292,40),ShowMenu);
    }
    // The mission the debrief offers next, set only after a won shipped mission that has a successor.
    private MissionDefinition? debriefNextMission;
    private void UpdateDebrief()
    {
        debriefNextMission=null;
        debriefWatch.Visible=false;
        if(sim.Mission!=null){UpdateMissionDebrief();return;}
        if(sim.Participants!=null){UpdateParticipantDebrief();return;}
        debriefSkirmish.Position=new(36,244);
        debriefAdvice.Position=new(36,401);debriefAdvice.Size=new(608,84);
        bool training=tutorial!=null||navalTraining||drillMode;
        bool graduate=training&&sim.Winner==0;
        outcome.Text=Loc.T(graduate?"TRAINING COMPLETE":sim.Winner==0?"VICTORY":sim.Winner==1?"DEFEAT":"DRAW");
        outcome.Modulate=sim.Winner==1?red:cyan;
        debriefReason.Text=Loc.Maybe(sim.EndReason);
        if(graduate&&tutorial!=null)debriefReason.Text+="\n"+Loc.T("In a skirmish, build and power a radar station to unlock the minimap.");
        debriefStats.Text=Loc.F("TIME  {0}     /     UNITS BUILT  {1}\nCREDITS EARNED  ${2}     /     MODEL ORDERS  {3}",$"{(int)sim.Time/60:00}:{(int)sim.Time%60:00}",sim.Teams[LocalOwner].Produced,sim.Teams[LocalOwner].Earned,sim.Applied);
        debriefSkirmish.Visible=graduate;
        debriefSkirmish.Text=Loc.F("Start skirmish / {0}  →",BattleMapName);
        debriefComparison.Visible=debriefAdvice.Visible=!training;
        string TeamSummary(int team)
        {
            var economy=sim.Teams[team];
            int surviving=sim.Units.Count(u=>u.Team==team&&u.Alive&&!u.Building&&u.Armed);
            string Money(float value)=>"$"+Math.Max(0,value).ToString("N0",CultureInfo.InvariantCulture);
            return $"{Money(economy.Earned)}\n{economy.Produced}\n{surviving}\n{Money(economy.Credits)}\n{economy.Lost}\n{economy.Destroyed}";
        }
        if(!training)
        {
            debriefStats.Text=Loc.F("TIME  {0}  /  {1}  /  {2}\nMODEL ORDERS (BOTH SIDES)  {3}",$"{(int)sim.Time/60:00}:{(int)sim.Time%60:00}",BattleMapName,Difficulties.Get(sim.Difficulty).Name,sim.Applied);
            debriefPlayer.Text=TeamSummary(0);debriefOpponent.Text=TeamSummary(1);
            debriefAdvice.Text=DefenseGuidance.Debrief(sim,0);
            if(sim.Winner!=0 && firstHomeContactTick is { } tick && barracksReadyAtContact)
                debriefAdvice.Text=Loc.F("{0} · Your barracks was ready to place when enemies reached your base.",TimeText(tick))+"\n"+debriefAdvice.Text;
            if(matchRecording is { } segment && System.IO.File.Exists(segment.Path))
            {
                debriefWatch.Visible=true;
                debriefWatch.Text=firstHomeContactTick is { } contact && contact>=segment.Start && contact<=segment.End
                    ? Loc.F("Review the first threat near your base · {0}",TimeText(contact)):Loc.T("Watch this recording");
            }
        }
        debriefWatch.Position=new(36,488);
        int footer=training?(graduate?304:254):debriefWatch.Visible?534:498;
        result.Size=new(680,footer+76);
        debriefReplay.Position=new(36,footer);debriefMenu.Position=new(352,footer);
        debriefShade.MoveToFront();result.MoveToFront();
        ApplyResponsiveLayout();
    }
    // A mission debrief: the result, how each objective ended, the usual side-by-side numbers, and the next mission
    // when this one is won. Winning records the mission as complete, which opens the next one in the campaign.
    private void UpdateMissionDebrief()
    {
        var mission=sim.Mission!;bool won=sim.Winner==0;
        if(won&&!editorPlaytest)MissionCatalog.MarkCompleted(mission.Definition.Id);
        debriefNextMission=won?NextCampaignMission(mission.Definition):null;
        outcome.Text=Loc.T(won?"MISSION ACCOMPLISHED":"MISSION FAILED");
        outcome.Modulate=won?cyan:red;
        debriefReason.Text=Loc.T(mission.Definition.Title)+"  /  "+Loc.Maybe(sim.EndReason);
        debriefStats.Text=Loc.F("TIME  {0}     /     UNITS BUILT  {1}\nCREDITS EARNED  ${2}     /     MODEL ORDERS  {3}",$"{(int)sim.Time/60:00}:{(int)sim.Time%60:00}",sim.Teams[LocalOwner].Produced,sim.Teams[LocalOwner].Earned,sim.Applied);
        debriefComparison.Visible=debriefAdvice.Visible=true;
        debriefAdvice.Position=new(36,401);debriefAdvice.Size=new(608,84);
        string Money(float value)=>"$"+Math.Max(0,value).ToString("N0",CultureInfo.InvariantCulture);
        string Summary(int team)=>$"{Money(sim.Teams[team].Earned)}\n{sim.Teams[team].Produced}\n{sim.Units.Count(u=>u.Team==team&&u.Alive&&!u.Building&&u.Armed)}\n{Money(sim.Teams[team].Credits)}\n{sim.Teams[team].Lost}\n{sim.Teams[team].Destroyed}";
        debriefPlayer.Text=Summary(0);debriefOpponent.Text=Summary(1);
        debriefAdvice.Text=string.Join("\n",mission.Definition.Objectives.Where(o=>mission.Revealed.Contains(o.Id)).Select(o=>
            (mission.States[o.Id] switch{ObjectiveState.Complete=>"■ ",ObjectiveState.Failed=>"× ",_=>"□ "})+ObjectiveLine(o)));
        debriefSkirmish.Visible=debriefNextMission!=null;
        if(debriefNextMission!=null)debriefSkirmish.Text=Loc.F("Next mission: {0}  →",Loc.T(debriefNextMission.Title));
        int footer=498;
        debriefSkirmish.Position=new(36,footer);
        if(debriefNextMission!=null)footer+=50;
        result.Size=new(680,footer+76);
        debriefReplay.Position=new(36,footer);debriefMenu.Position=new(352,footer);
        debriefShade.MoveToFront();result.MoveToFront();
        ApplyResponsiveLayout();
    }
    // Retain the completed world only while the player reviews this result. A normal
    // replay or a new battle releases it through ResetReplayPlaybackState.
    private sealed record DebriefReview(Simulation World,int? Contact,bool BarracksReady,(string Path,int Start,int End) Recording);
    private DebriefReview? debriefReview;
    private void WatchDebriefRecording()
    {
        if(matchRecording is not { } segment)return;
        int at=firstHomeContactTick is { } tick && tick>=segment.Start && tick<=segment.End ? tick:segment.Start;
        try
        {
            var review=new DebriefReview(sim,firstHomeContactTick,barracksReadyAtContact,segment);
            var log=ReplayIO.Load(segment.Path);
            StartReplayPlayback(segment.Path,log);
            if(replayUi.Session==null)throw new InvalidOperationException(lastEvent);
            debriefReview=review;
            SeekReplay(at,Loc.T("Battle review"));
            replayUi.Paused=true;
        }
        catch(Exception error)
        {
            if(debriefReview!=null)StopReplayPlayback();
            debriefWatch.Visible=false;
            debriefAdvice.Text=Loc.F("Could not open the recording: {0}",error.Message);
        }
    }
    private void StartSkirmishAfterTraining()
    {
        mapChoice.Select(sim.MapIndex);
        for(int i=0;i<models.ItemCount;i++)
            if(ModelChoiceName(i)==model){models.Select(i);StartMatch(true);return;}
        AddModelChoice(model);models.Select(models.ItemCount-1);StartMatch(true);
    }
}
