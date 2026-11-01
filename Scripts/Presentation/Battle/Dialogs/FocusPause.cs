// FocusPause.cs — 处理窗口失焦和原生弹窗焦点转移时的暂停。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupFocusPause、OnFocusLost、CheckBattleMenuFocus、PauseForLostFocus。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：处理窗口失焦和原生弹窗焦点转移时的暂停；与同名 partial 类型共享状态。
public partial class Main
{
    private bool pauseWhenUnfocused=true;
    private Window? focusWindow;
    private void SetupFocusPause()
    {
        focusWindow=GetWindow();focusWindow.FocusExited+=OnFocusLost;
    }
    private void OnFocusLost()
    {
        // Clear held gestures immediately, including native popup transfers. A release
        // delivered to another window must never complete a stale order on return.
        dragging=false;panningBattle=false;CancelRightButtonGesture();
        minimapDragging=minimapRightHeld=swallowRightRelease=false;
        lastLeftClickUnit=-1;lastLeftClickAt=0;keyScrollHeld=0;
        if(openingQuitDialog)return;
        Callable.From(CheckBattleMenuFocus).CallDeferred();
    }
    private void CheckBattleMenuFocus()
    {
        // A native popup transfers focus away from the main window without leaving the game.
        if(GetWindow().HasFocus()||battleOptions.GetPopup().HasFocus()||quitDialog.HasFocus())return;
        PauseForLostFocus();
    }
    private void PauseForLostFocus()
    {
        GD.Print($"WINDOW_FOCUS_LOST running={running} enabled={pauseWhenUnfocused} at={sim.Time:F2}");
        dragging=false;panningBattle=false;CancelRightButtonGesture();minimapDragging=minimapRightHeld=false;
        if(!pauseWhenUnfocused||!running||sim.Finished)return;
        if(audioSettings.Visible)settingsWasPaused=true;
        if(fieldManual.Visible)manualWasPaused=true;
        if(quitDialog.Visible)quitWasPaused=true;
        if(paused)return;
        paused=true;
        lastEvent=Loc.T("Window lost focus. Press Pause to resume.");
        GD.Print($"FOCUS_PAUSE at={sim.Time:F2}");
    }
    private void TeardownFocusPause()
    {
        if(GodotObject.IsInstanceValid(focusWindow))focusWindow!.FocusExited-=OnFocusLost;
        focusWindow=null;
    }
}
