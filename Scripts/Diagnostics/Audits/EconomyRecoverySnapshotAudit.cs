// EconomyRecoverySnapshotAudit.cs — 从保存的经济场景检查恢复行为。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.IO;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>从保存的经济场景检查恢复行为。</summary>
public static class EconomyRecoverySnapshotAudit
{
    public static void Run(Action<bool,string> check,string path)
    {
        var sim=Simulation.Restore(SaveGame.Decode(File.ReadAllText(path)));
        int income=sim.Teams[1].Earned;float start=sim.Time;bool captured=sim.RelayOwner==1;
        check(sim.MapIndex==5&&sim.RelayOwner==0&&sim.Teams[1].Credits<3,"coastal recovery snapshot begins at the recorded depleted economy");
        GD.Print("COAST_RECOVERY_CAPTURERS "+string.Join(";",sim.Units.Where(u=>u.Team==1&&u.Alive&&u.Kind is Kind.Infantry or Kind.Rocket).Select(u=>$"{u.Id}:hp={u.Hp}:threshold={u.MaxHp*u.RetreatThreshold}")));
        GD.Print("COAST_RECOVERY_THREATS "+string.Join(";",sim.Units.Where(u=>u.Team==0&&u.Ready&&u.Armed&&sim.CanSee(1,u)).Select(u=>$"{u.Id}:{u.Kind}:{u.Position}:range={u.Range}")));
        for(int i=0;i<7200&&!sim.Finished;i++)
        {
            sim.TickHybridAi();sim.Tick(1f/30);captured|=sim.RelayOwner==1;
            if(i%900==0)GD.Print($"COAST_RECOVERY elapsed={sim.Time-start:F1} relay={sim.RelayOwner} income={sim.Teams[1].Earned-income} credits={sim.Teams[1].Credits:F0}");
            if(captured&&sim.Teams[1].Earned>=income+320)break;
        }
        check(captured,"coastal recovery: a surviving capturer restores construction rights");
        check(sim.Teams[1].Earned>=income+320,"coastal recovery: the recorded stalled economy funds a refinery and delivers new ore");
    }
}
