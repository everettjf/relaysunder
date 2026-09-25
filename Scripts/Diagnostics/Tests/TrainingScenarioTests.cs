// TrainingScenarioTests.cs — 回归验证训练场景的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
namespace SignalFront;

/// <summary>回归验证训练场景的正常路径与边界条件。</summary>
public static class TrainingScenarioTests
{
    /// <summary>回归验证训练场景的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var siege=new SiegeTrainingScenario(Faction.Veil,Faction.Resonance);
        check(!siege.World.ComputerEnabled&&siege.World.Get(siege.TankId)?.Faction==Faction.Veil,
            "siege scenario owns its world and preserves player faction");
        siege.World.Get(siege.BatteryId)!.Hp=0;siege.Advance();
        check(siege.World.Finished&&siege.World.Winner==0,"siege scenario resolves destroyed battery without UI");
        var retry=new SiegeTrainingScenario(Faction.Veil,Faction.Resonance);
        retry.World.Get(retry.TankId)!.Hp=0;retry.Advance();
        check(retry.World.Finished&&retry.World.Winner==1&&siege.World.Winner==0,"siege retry has independent state and resolves tank loss");
        var naval=new NavalTrainingScenario(Faction.Veil,Faction.Resonance);
        check(naval.Stage==0&&naval.ShipId==-1&&!naval.World.ComputerEnabled&&naval.World.Teams[0].Credits==2600,
            "naval scenario begins with a fresh lesson and supported economy");
        var world=new Simulation();var tutorial=new TutorialProgress();tutorial.Initialize(world);
        check(!world.ComputerEnabled&&!world.Units.Any(u=>u.Team==1&&u.Alive&&!u.Building)&&
            world.Units.Where(u=>u.Team==0&&u.Armed&&!u.Building).All(u=>float.IsPositiveInfinity(u.LockUntil)),
            "guided scenario disables enemy attacks and requires initial manual input");
    }
}
