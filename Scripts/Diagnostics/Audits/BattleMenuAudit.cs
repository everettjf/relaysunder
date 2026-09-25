// BattleMenuAudit.cs — 检查战斗菜单与暂停交互。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditBattleMenu。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查战斗菜单与暂停交互；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditBattleMenu()
    {
        var oldSim=sim;var oldModel=model;bool oldFocus=pauseWhenUnfocused;
        var popup=battleOptions.GetPopup();
        try
        {
            sim=new Simulation{ComputerEnabled=false};model=RulesOnlyModel;
            // This step asserts popup suspension, not the focus-loss auto pause, and the popup can take
            // focus before the window manager reports it. Auto pause on focus loss is exercised later.
            pauseWhenUnfocused=false;
            GetWindow().GrabFocus();
            for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            paused=false;
            // Opening this game's own popup should not behave like switching applications.
            dragging=true;panningBattle=true;battleOptions.ShowPopup();
            // The popup's AboutToPopup signal and its visibility both settle asynchronously, so wait
            // for them instead of assuming a single frame.
            for(int settle=0;settle<8&&(!popup.Visible||dragging||panningBattle);settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!popup.Visible||!BattleSuspended||paused||dragging||panningBattle)throw new Exception("Battle menu did not suspend without changing explicit pause state");
            float time=sim.Time;var credits=sim.Teams[0].Credits;float zoom=camera.Zoom;
            _Process(.1);
            _Input(new InputEventKey{Keycode=Key.Equal,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=Key.Space,Pressed=true});
            if(sim.Time!=time||sim.Teams[0].Credits!=credits||camera.Zoom!=zoom||paused||!hud.TooltipText.Contains("PAUSED"))throw new Exception("Menu leaked simulation/input or pause feedback");
            popup.Hide();_Process(.1);
            if(BattleSuspended||sim.Time<=time||sim.Time>time+.101f)throw new Exception("Menu close did not resume at ordinary speed");
            paused=true;time=sim.Time;battleOptions.ShowPopup();popup.Hide();_Process(.1);
            if(!paused||sim.Time!=time)throw new Exception("Menu close resumed an explicitly paused game");
            paused=false;battleOptions.ShowPopup();popup.EmitSignal(PopupMenu.SignalName.IdPressed,3L);popup.Hide();
            var close=audioSettings.GetChildren().OfType<Control>().First().GetChildren().OfType<Button>().Single(b=>b.Text=="Close unsaved");
            if(!audioSettings.Visible||!paused)throw new Exception("Settings lost pause while leaving menu");
            close.EmitSignal(Button.SignalName.Pressed);
            battleOptions.ShowPopup();popup.EmitSignal(PopupMenu.SignalName.IdPressed,7L);popup.Hide();
            if(!fieldManual.Visible||!paused)throw new Exception("Battle menu manual entry did not pause and open");
            ToggleFieldManual();
            if(paused)throw new Exception("Battle menu manual close retained temporary suspension");
            battleOptions.ShowPopup();popup.EmitSignal(PopupMenu.SignalName.IdPressed,8L);popup.Hide();
            if(!aiPanel.Visible||paused)throw new Exception("Battle menu AI monitor entry failed");
            ToggleAiMonitor();
            if(audioSettings.Visible||BattleSuspended)throw new Exception("Settings inherited temporary menu suspension");
            battleOptions.ShowPopup();popup.EmitSignal(PopupMenu.SignalName.IdPressed,0L);popup.Hide();
            if(!paused)throw new Exception("Menu pause command failed");
            battleOptions.ShowPopup();popup.EmitSignal(PopupMenu.SignalName.IdPressed,0L);popup.Hide();
            if(paused)throw new Exception("Menu resume command failed");
            battleOptions.ShowPopup();pauseWhenUnfocused=true;PauseForLostFocus();popup.Hide();
            if(!paused)throw new Exception("Menu close cleared application focus pause");
            // Red Alert 2 alignment: Escape opens the suspending menu instead of toggling pause.
            // Auto-pause on focus loss is disabled for this step so the popup's focus transition
            // cannot pause the battle underneath the assertion.
            paused=false;pauseWhenUnfocused=false;popup.Hide();
            for(int settle=0;settle<3;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
            for(int settle=0;settle<3&&!popup.Visible;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!popup.Visible||!BattleSuspended||paused)throw new Exception("Escape did not open the suspending battle menu");
            popup.Hide();_Process(.1);
            if(BattleSuspended)throw new Exception("Escape menu close did not resume the battle");
            GD.Print("BATTLE_MENU_OK: actual popup suspension, no catch-up, input/drag isolation, explicit pause, settings close, focus loss and Escape-to-menu");
        }
        finally{popup.Hide();sim=oldSim;model=oldModel;paused=false;pauseWhenUnfocused=oldFocus;UpdateEconomyUI();}
    }
}
