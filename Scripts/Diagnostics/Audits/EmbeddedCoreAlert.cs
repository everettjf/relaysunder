// EmbeddedCoreAlert.cs — 验证核心警报控件的可见状态。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditCoreAlertUi。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;

namespace SignalFront;
// 本分文件负责：验证核心警报控件的可见状态；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditCoreAlertUi()
    {
        var previous=sim;var offset=camera.Offset;float zoom=camera.Zoom;
        try
        {
            sim=new Simulation{ComputerEnabled=false};UpdateCoreAlert();
            sim.Time=2;sim.Base(0).Hp-=20;UpdateCoreAlert();
            if(!coreAlertButton.Visible||!TopHudContains(coreAlertButton.GetGlobalRect().GetCenter()))throw new System.Exception("Core alert missing or not isolated from world labels");
            camera.Zoom=1.7f;camera.Offset=new(150,-90);coreAlertButton.EmitSignal(Button.SignalName.Pressed);
            if(Project(sim.Base(0).Position).DistanceTo(battleCenter)>.01f)throw new System.Exception("Core alert did not center camera at current zoom");
            sim.Finished=true;UpdateCoreAlert();if(coreAlertButton.Visible)throw new System.Exception("Core alert obscures result");
            sim=new Simulation(3){ComputerEnabled=false};
            sim.Spawn(1,Kind.Hornet,sim.Base(0).Position+new Vector2(5,0));sim.RefreshVision();UpdateCoreAlert();
            if(!coreAlertButton.Visible||homeThreat!=HomeThreat.Aircraft||sim.Base(0).Hp!=sim.Base(0).MaxHp)
                throw new System.Exception("Visible air threat did not warn before core damage");
            coreAlertButton.EmitSignal(Button.SignalName.Pressed);
            if(lastEvent!=DefenseGuidance.Counter(HomeThreat.Aircraft))throw new System.Exception("Warning click omitted actionable counterplay");
            GD.Print("CORE_ALERT_UI_OK: damage warning, world-label exclusion, camera locate at zoom and result suppression");
        }
        finally{sim=previous;camera.Offset=offset;camera.Zoom=zoom;UpdateCoreAlert();}
    }
}
