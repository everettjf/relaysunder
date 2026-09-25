// ComputerMiningTests.cs — 回归验证：按已知可达矿区和扩张状态确定电脑矿车需求。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：按已知可达矿区和扩张状态确定电脑矿车需求。</summary>
internal static class ComputerMiningTests
{
    /// <summary>回归验证：按已知可达矿区和扩张状态确定电脑矿车需求；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){Time=100};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
        sim.Ores.Clear();sim.Ores.Add(new(10000,new(19,15)));sim.Ores.Add(new(10001,new(12,15)));
        sim.Spawn(1,Kind.Refinery,new(19,13));var expansion=sim.Spawn(1,Kind.Refinery,new(12,13));
        sim.Spawn(1,Kind.PowerPlant,new(22,14));sim.RefreshVision();
        check(sim.ComputerHarvesterTarget(1)==4,"expansion mining: two reachable known fields support four harvesters");
        expansion.Construction=10;
        check(sim.ComputerHarvesterTarget(1)==2,"expansion mining: unfinished refinery cannot justify extra workers");expansion.Construction=0;
        sim.Ores[1].Amount=0;sim.RefreshVision();
        check(sim.ComputerHarvesterTarget(1)==2,"expansion mining: known depleted expansion does not trigger extra workers");
        sim.Ores[1].Amount=8000;sim.RefreshVision();
        foreach(var d in new[]{Vector2I.Right,Vector2I.Left,Vector2I.Up,Vector2I.Down})sim.Rocks.Add(Simulation.Cell(sim.Ores[1].Position)+d);
        check(sim.ComputerHarvesterTarget(1)==2,"expansion mining: isolated ore does not justify extra workers");sim.Rocks.Clear();
        sim.Teams[1].Credits=1000;sim.Difficulty=OpponentDifficulty.Relaxed;
        for(int i=0;i<2100;i++)sim.Tick(1f/30);
        check(sim.Units.Count(u=>u.Team==1&&u.Ready&&u.Kind==Kind.Harvester)==4&&sim.Teams[1].Earned>0,
            "expansion mining: normal paid queues complete four workers and deliver actual ore");
        check(sim.Teams[1].Credits>=0&&sim.ReservedMobileCount(1)<=Simulation.UnitCap,"expansion mining: funding and population remain bounded");
    }
}
