// ProductionRallyTests.cs — 回归验证生产集结的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证生产集结的正常路径与边界条件。</summary>
internal static class ProductionRallyTests
{
    /// <summary>回归验证生产集结的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var s=new Simulation(expandedMap:false){ComputerEnabled=false};s.Rocks.Clear();s.MutableUnits.RemoveAll(u=>!u.Building);
        s.Spawn(0,Kind.Barracks,new(3,13));s.Spawn(0,Kind.PowerPlant,new(4,14));
        var factory=s.Spawn(0,Kind.Factory,new(6,8));s.Teams[0].Credits=2000;
        var isolated=new Vector2(12,10);
        foreach(var d in new[]{Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up})s.Rocks.Add(Simulation.Cell(isolated)+d);
        check(!s.CanSetRally(factory,isolated),"production rally: a walkable but isolated destination is rejected");
        s.Rocks.Clear();foreach(var p in new[]{new Vector2I(8,8),new Vector2I(7,7),new Vector2I(7,9)})s.Rocks.Add(p);
        factory.Rally=new(3,8);
        check(s.CanSetRally(factory,factory.Rally),"production rally: destination reachable through another producer exit is valid");
        s.Enqueue(0,Kind.Tank,factory.Id,out _);
        for(int i=0;i<1800&&!s.Units.Any(u=>u.Kind==Kind.Tank&&u.Position.DistanceTo(factory.Rally)<.3f);i++)s.Tick(1f/30);
        check(s.Units.Any(u=>u.Kind==Kind.Tank&&u.Position.DistanceTo(factory.Rally)<.3f),"production rally: paid tank exits via connected side and reaches rally");
        var sea=new Simulation(expandedMap:false){ComputerEnabled=false};sea.Rocks.Clear();sea.Water.Clear();
        sea.Water.UnionWith(new[]{new Vector2I(6,7),new Vector2I(6,6),new Vector2I(6,5),new Vector2I(12,3)});
        var yard=sea.Spawn(0,Kind.Shipyard,new(6,8));
        check(sea.CanSetRally(yard,new(6,5))&&!sea.CanSetRally(yard,new(12,3)),"production rally: shipyard rejects disconnected water while accepting connected water");
    }
}
