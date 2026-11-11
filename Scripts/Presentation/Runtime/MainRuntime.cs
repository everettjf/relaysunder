// MainRuntime.cs — 在 Godot 帧回调中协调输入状态、固定步模拟和界面刷新。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：_Process、PauseAfterDestruction。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
// 本分文件负责：在 Godot 帧回调中协调输入状态、固定步模拟和界面刷新；与同名 partial 类型共享状态。
public partial class Main
{
    /// <summary>Godot 每帧入口：协调运行状态、模型结果和界面；模拟时间由 BattleSession 固定步推进。</summary>
    public override void _Process(double delta)
    {
        TickJev();
        TickParticipantExternalDrivers();
        long processCallbackStarted=System.Diagnostics.Stopwatch.GetTimestamp();
        long allocMark=metrics.profileAllocations?GC.GetAllocatedBytesForCurrentThread():0;
        // Grouped timing of this callback (FrameMetrics.effectDrawTotals, "process*") while draw submission is
        // being measured, so a long frame can be laid to the simulation, the model drivers or the interface.
        long processGroupStarted=metrics.measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("processDrivers",ref processGroupStarted);
        if(running&&!BattleSuspended&&(!sim.Finished||replayUi.Session!=null))
        {
            battle.AddFrameTime(delta);
            if(replayUi.Session!=null){ProcessReplayFrame();unitPoses.BeginFrame(sim,replayUi.Paused?1:accumulator/BattleSession.StepSeconds,(float)delta);return;}
            AdvanceSimulation();
            if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("processSimulation",ref processGroupStarted);
            UpdateSiegeDrill();
            UpdateTutorial();
            UpdateNavalTraining();
            TickParticipantModels();
            CancelObsoleteRequest();
            ApplyCompletedDecision();
            ScheduleDecision();
            if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("processModels",ref processGroupStarted);
        }
        if(running&&sim.Finished&&!result.Visible)
        {
            AutoSaveRecording("Match complete");
            session.Cancel();
            ResetTrackedRequest();
            modelDecisions.Reset();
            status="Match complete";
            result.Visible=true;
            sidebar.Visible=false;
            UpdateDebrief();
            GD.Print($"MATCH_END winner={sim.Winner} time={sim.Time} decisions={sim.Applied}");
        }
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocProcessSim+=allocNow-allocMark;allocMark=allocNow;}
        if(!sim.Finished)destructionAfterEnd=0;else if(running&&!paused)destructionAfterEnd+=MathF.Min((float)delta,.1f);
        selected.RemoveWhere(id=>sim.Get(id)==null);
        UpdateAnnouncer();
        UpdateAudio();
        UpdateMusic(delta);
        if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("processAudio",ref processGroupStarted);
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocUiAudio+=allocNow-allocMark;allocMark=allocNow;}
        unitPoses.BeginFrame(sim,battle.Accumulator/BattleSession.StepSeconds,(float)delta);
        UpdateCoreAlert();
        TrackLastEvent();
        if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("processPoses",ref processGroupStarted);
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocUiAlert+=allocNow-allocMark;allocMark=allocNow;}
        UpdateEconomyUI();
        UpdateMissionView();
        if(metrics.measureDrawSubmission)metrics.RecordEffectDraw("processInterface",ref processGroupStarted);
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocUiEconomy+=allocNow-allocMark;allocMark=allocNow;}
        if(running&&drillMode){hud.Text=Loc.T("ARTILLERY DRILL / Destroy the training battery");economyHint.Text=Loc.T("Dodge rings / close within 2.5 tiles");feed.Text=Loc.T("Right-click to move. Approach the battery to exploit its minimum range.");}
        UpdateSupportUI();
        UpdateStormButton();
        UpdateWarheadButton();
        UpdateChronoFieldButtons();
        UpdateTransportButton();
        LayoutAbilityPanel(true);
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocUiSupport+=allocNow-allocMark;allocMark=allocNow;}
        UpdateAiDiagnostics();
        UpdateParticipantView();
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocUiAi+=allocNow-allocMark;allocMark=allocNow;}
        UpdateTutorialUI();
        UpdateNavalTrainingUI();
        if(airControlsFixture)hud.Text=Loc.T("DEV AIR CONTROLS / Manual fixture / AI disabled");
        UpdateNukeSpectacle();
        UpdateCombatShake();
        UpdateResourceReadout();
        EdgeScroll((float)delta);
        ContinuousCameraScroll((float)delta);
        UpdateContextCursor();
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocProcessUi+=allocNow-allocMark;allocMark=allocNow;}
        QueueRedraw();
        if(metrics.profileAllocations){metrics.allocProcessOther+=GC.GetAllocatedBytesForCurrentThread()-allocMark;metrics.allocFrames++;}
        LastProcessMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(processCallbackStarted).TotalMilliseconds;
    }
    /// <summary>把当前帧时间交给固定步时钟，围绕世界推进维护录制与暂停条件。</summary>
    private void AdvanceSimulation()=>battle.Advance(
        !airControlsFixture&&!drillMode&&(tutorial==null||tutorial.Stage==10),recording,pauseAfterTick);

    private bool PauseAfterDestruction()
    {
        if(!pauseOnDestruction||!sim.Destructions.Any(ViewerWitnessed))return false;
        pauseOnDestruction=false;
        return true;
    }
}
