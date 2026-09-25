using System.Threading;

namespace SignalFront;
public partial class Main
{
    // All entry paths retire old-world work before rebinding any view or command gateway.
    private void TransitionBattle(Simulation? world, BattleMode mode, string recordingReason)
    {
        AutoSaveRecording(recordingReason);
        StopJev();
        StopParticipantModels();
        StopParticipantExternalDrivers();
        session.Cancel();
        session.Dispose();
        session = new CancellationTokenSource();
        ResetTrackedRequest();
        modelDecisions.Reset();
        ResetReplayPlaybackState();
        battle.Transition(world, mode);
        selection.Clear();
        placing = null;
        commandFeedbackUntil = -1;
        targetingSupport = false;
        attackMove = false;
        dragging = false;
        panningBattle = false;
        CancelRightButtonGesture();
        minimapDragging = minimapRightHeld = false;
        airControlsFixture = false;
        drillMode = false;
        tutorial = null;
        navalTraining = false;
        requests = 0;
        cursor = 0;
        nextDecision = 0;
        ResetAiMetrics();
        menu.Visible = mode == BattleMode.Menu;
        sidebar.Visible = mode != BattleMode.Menu;
        result.Visible = false;
    }
}
