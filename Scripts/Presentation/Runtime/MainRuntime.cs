using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
public partial class Main
{
    public override void _Process(double delta)
    {
        TickJev();
        TickParticipantExternalDrivers();
        long processCallbackStarted=System.Diagnostics.Stopwatch.GetTimestamp();
        long allocMark=metrics.profileAllocations?GC.GetAllocatedBytesForCurrentThread():0;
        if(running&&!BattleSuspended&&(!sim.Finished||replayUi.Session!=null))
        {
            battle.AddFrameTime(delta);
            if(replayUi.Session!=null){ProcessReplayFrame();return;}
            AdvanceSimulation();
            UpdateSiegeDrill();
            UpdateTutorial();
            UpdateNavalTraining();
            TickParticipantModels();
            CancelObsoleteRequest();
            ApplyCompletedDecision();
            ScheduleDecision();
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
        UpdateAudio();
        UpdateMusic(delta);
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocUiAudio+=allocNow-allocMark;allocMark=allocNow;}
        UpdateCoreAlert();
        TrackLastEvent();
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocUiAlert+=allocNow-allocMark;allocMark=allocNow;}
        UpdateEconomyUI();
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
        EdgeScroll((float)delta);
        if(metrics.profileAllocations){long allocNow=GC.GetAllocatedBytesForCurrentThread();metrics.allocProcessUi+=allocNow-allocMark;allocMark=allocNow;}
        QueueRedraw();
        if(metrics.profileAllocations){metrics.allocProcessOther+=GC.GetAllocatedBytesForCurrentThread()-allocMark;metrics.allocFrames++;}
        LastProcessMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(processCallbackStarted).TotalMilliseconds;
    }
    private void AdvanceSimulation()=>battle.Advance(
        !airControlsFixture&&!drillMode&&(tutorial==null||tutorial.Stage==10),recording,pauseAfterTick);

    private bool PauseAfterDestruction()
    {
        if(!pauseOnDestruction||!sim.Destructions.Any(e=>(e.SeenBy&1)!=0&&ViewerVisible(e.Position)))return false;
        pauseOnDestruction=false;
        return true;
    }
}
