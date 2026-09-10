using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private async Task AuditBattleMenu()
    {
        var oldSim=sim;var oldModel=model;bool oldFocus=pauseWhenUnfocused;
        var popup=battleOptions.GetPopup();
        try
        {
            sim=new Simulation{ComputerEnabled=false};model=RulesOnlyModel;
            GetWindow().GrabFocus();
            for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            paused=false;
            // Opening this game's own popup should not behave like switching applications.
            dragging=true;panningBattle=true;battleOptions.ShowPopup();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!popup.Visible||!BattleSuspended||paused||dragging||panningBattle)throw new Exception("Battle menu did not suspend without changing explicit pause state");
            float time=sim.Time;var credits=sim.Teams[0].Credits;float zoom=battleZoom;
            _Process(.1);
            _Input(new InputEventKey{Keycode=Key.Equal,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Space,Pressed=true});
            if(sim.Time!=time||sim.Teams[0].Credits!=credits||battleZoom!=zoom||paused||!hud.Text.Contains("PAUSED"))throw new Exception("Menu leaked simulation/input or pause feedback");
            popup.Hide();_Process(.1);
            if(BattleSuspended||sim.Time<=time||sim.Time>time+.101f)throw new Exception("Menu close did not resume at ordinary speed");
            paused=true;time=sim.Time;battleOptions.ShowPopup();popup.Hide();_Process(.1);
            if(!paused||sim.Time!=time)throw new Exception("Menu close resumed an explicitly paused game");
            paused=false;battleOptions.ShowPopup();popup.EmitSignal(PopupMenu.SignalName.IdPressed,3L);popup.Hide();
            var close=audioSettings.GetChildren().OfType<Control>().First().GetChildren().OfType<Button>().Single(b=>b.Text=="Close unsaved");
            if(!audioSettings.Visible||!paused)throw new Exception("Settings lost pause while leaving menu");
            close.EmitSignal(Button.SignalName.Pressed);
            if(audioSettings.Visible||BattleSuspended)throw new Exception("Settings inherited temporary menu suspension");
            battleOptions.ShowPopup();popup.EmitSignal(PopupMenu.SignalName.IdPressed,0L);popup.Hide();
            if(!paused)throw new Exception("Menu pause command failed");
            battleOptions.ShowPopup();popup.EmitSignal(PopupMenu.SignalName.IdPressed,0L);popup.Hide();
            if(paused)throw new Exception("Menu resume command failed");
            battleOptions.ShowPopup();pauseWhenUnfocused=true;PauseForLostFocus();popup.Hide();
            if(!paused)throw new Exception("Menu close cleared application focus pause");
            GD.Print("BATTLE_MENU_OK: actual popup suspension, no catch-up, input/drag isolation, explicit pause, settings close, focus loss");
        }
        finally{popup.Hide();sim=oldSim;model=oldModel;paused=false;pauseWhenUnfocused=oldFocus;UpdateEconomyUI();}
    }
}
