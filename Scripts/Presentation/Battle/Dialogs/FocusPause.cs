using Godot;
namespace SignalFront;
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
