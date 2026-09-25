// EmbeddedPauseOverlay.cs — 验证暂停覆盖层与输入处理。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditPauseInteraction。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;
// 本分文件负责：验证暂停覆盖层与输入处理；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditPauseInteraction()
    {
        paused=false;dragging=true;panningBattle=true;
        _UnhandledInput(new InputEventKey{Keycode=Key.Pause,Pressed=true});
        if(!paused||dragging||panningBattle)throw new Exception("Pause retained an active selection or camera drag");
        var troop=sim.Units.First(u=>u.Team==0&&u.Alive&&!u.Building);
        selected.Clear();selected.Add(troop.Id);UpdateEconomyUI();
        int revision=troop.Revision,aiLevel=troop.AiLevel;var policy=troop.RetreatPolicy;var action=troop.Action;
        foreach(var button in new[]{aiControlButton,holdControlButton,unitAiLevelButton,retreatPolicyButton})
        {
            if(!button.Disabled)throw new Exception("Paused command button still appears enabled");
            button.EmitSignal(Button.SignalName.Pressed);
        }
        if(troop.Revision!=revision||troop.AiLevel!=aiLevel||troop.RetreatPolicy!=policy||troop.Action!=action)
            throw new Exception("Paused sidebar modified a unit command or AI policy");
        float time=sim.Time;var offset=camera.Offset;
        _Process(.1);
        _UnhandledInput(new InputEventMouseMotion{Position=new(450,350),Relative=new(35,20)});
        if(sim.Time!=time||camera.Offset!=offset)throw new Exception("Paused battle advanced or retained camera drag");
        if(PauseBounds.End!=new Vector2(BattleRight,BattleBottom))throw new Exception("Pause overlay does not cover the responsive battlefield");
        attackMove=true;
        _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
        if(!paused||attackMove)throw new Exception("Escape did not cancel a pending command without resuming the paused battle");
        _UnhandledInput(new InputEventKey{Keycode=Key.Pause,Pressed=true});
        if(paused)throw new Exception("Pause key failed to resume the paused battle");
        paused=true;
        _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=PauseResumeBounds.GetCenter()});
        if(paused||troop.Revision!=revision)throw new Exception("Resume card failed to resume without issuing an order");
        attackMove=false;UpdateEconomyUI();
        foreach(var button in new[]{aiControlButton,holdControlButton,unitAiLevelButton,retreatPolicyButton})
            if(button.Disabled)throw new Exception("Command controls did not re-enable after resume");
        selected.Clear();
        bool priorFocusPreference=pauseWhenUnfocused;
        try
        {
            pauseWhenUnfocused=false;paused=false;dragging=panningBattle=true;
            PauseForLostFocus();
            if(paused||dragging||panningBattle)throw new Exception("Disabled auto-pause retained drag or paused gameplay");
        }
        finally{pauseWhenUnfocused=priorFocusPreference;}
        GD.Print("PAUSE_INTERACTION_OK: simulation freeze, drag cancellation, responsive bounds and keyboard resume");
    }
}
