// BattleTransition.cs — 退出旧世界的录制与异步工作，再绑定新世界和界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：TransitionBattle。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Threading;

namespace SignalFront;
// 本分文件负责：退出旧世界的录制与异步工作，再绑定新世界和界面；与同名 partial 类型共享状态。
public partial class Main
{
    // All entry paths retire old-world work before rebinding any view or command gateway.
    /// <summary>先保存旧录制、停止代理和取消旧请求，再替换会话并清理选择与目标状态；所有换局路径共用此入口。</summary>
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
        ResetBattleAudio();
        ResetCoreAlerts();
        firstHomeContactTick=null;barracksReadyAtContact=false;
        matchRecording=null;
        movementFeedback.Clear();
        commandFeedbackUntil=commandRejectionUntil=-1;pendingSalvage=-1;
        PrepareGroundDecorations();
        // These frame-local caches otherwise keep old Unit references or visual
        // state until another battlefield draw; a menu transition may never draw one.
        landscapeFocusUnits.Clear();landscapeOccludedUnits.Clear();
        officeIndexWorld=null;officePlotIds.Clear();officePlotCells.Clear();hoveredOfficeId=-1;
        buildingVisualStates.Clear();damagedBuildingGroupsRemaining=0;
        smokeDensity.Clear();
        secondaryParticlesRemaining=reservedDestructionParticles=destructionGroupsRemaining=0;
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
        tutorialTabMark?.Hide();tutorialCardMark?.Hide();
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
