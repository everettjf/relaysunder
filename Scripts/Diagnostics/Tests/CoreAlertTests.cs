// CoreAlertTests.cs — 回归验证核心警报的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
namespace SignalFront;
/// <summary>回归验证核心警报的正常路径与边界条件。</summary>
public static class CoreAlertTests
{
    /// <summary>回归验证核心警报的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};var alert=new CoreDamageAlert();
        check(!alert.Update(sim)&&!alert.Visible(sim),"core alert: opening state is silent");
        sim.Time=1;sim.Base(1).Hp-=50;
        check(!alert.Update(sim)&&!alert.Visible(sim),"core alert: enemy damage cannot reveal an alarm");
        sim.Base(0).Hp-=20;
        check(alert.Update(sim)&&alert.Visible(sim),"core alert: own damage triggers visible warning and sound");
        sim.Time=3;sim.Base(0).Hp-=20;
        check(!alert.Update(sim)&&alert.Visible(sim),"core alert: repeated damage refreshes display without sound spam");
        sim.Time=10;sim.Base(0).Hp+=10;
        check(!alert.Update(sim)&&!alert.Visible(sim),"core alert: repair does not trigger and old warning expires");
        sim.Time=14;sim.Base(0).Hp-=20;
        check(alert.Update(sim),"core alert: later attack can sound again");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(!alert.Update(restored)&&!alert.Visible(restored),"core alert: loaded damaged core starts without false warning");
        restored.Finished=true;restored.Base(0).Hp=0;
        check(!alert.Update(restored)&&!alert.Visible(restored),"core alert: match result supersedes core warning");
    }
}
