// BuildingApproachTests.cs — 回归验证建筑接近点的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
/// <summary>回归验证建筑接近点的正常路径与边界条件。</summary>
public static class BuildingApproachTests
{
    /// <summary>回归验证建筑接近点的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var cover=new Simulation(expandedMap:false){ComputerEnabled=false};cover.Rocks.Clear();cover.MutableUnits.RemoveAll(u=>!u.Building);
        var damaged=cover.Spawn(0,Kind.Factory,new(10,10));damaged.Hp=300;
        var medic=cover.Spawn(0,Kind.Medic,new(8,10));cover.Rocks.Add(new(9,10));
        cover.Order(medic,"repair",damaged.Id,damaged.Position,"Manual repair behind cover",true);
        float funds=cover.Teams[0].Credits;cover.Tick(.1f);
        check(damaged.Hp==300&&cover.Teams[0].Credits==funds,"repair cannot cross rock cover or charge for blocked work");
        for(int i=0;i<300;i++)cover.Tick(1f/30);
        check(damaged.Hp>300&&cover.ClearShot(medic.Position,damaged.Position),"manual repair follows route around cover before restoring health");
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        var target=sim.Spawn(0,Kind.Factory,new(10,10));target.Hp=300;
        foreach(var rock in new[]{new Vector2I(8,10),new Vector2I(9,9),new Vector2I(9,11)})sim.Rocks.Add(rock);
        var rover=sim.Spawn(0,Kind.Medic,new(7,10));
        check(sim.Walkable(new(9,10))&&sim.FindPath(rover.Position,new(9,10)).Count==0,"nearest free building approach is isolated by rocks");
        var approach=sim.Approach(target.Position,rover.Position);
        check(approach!=new Vector2(9,10)&&sim.FindPath(rover.Position,approach).Count>0,"building approach chooses reachable alternative around obstruction");
        sim.TickHybridAi();
        check(rover.Action=="repair"&&rover.Target==target.Id&&rover.Path.Count>0,"repair AI assigns reachable building repair instead of discarding target");
        float hp=target.Hp;for(int i=0;i<450;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(target.Hp>hp,"repair rover follows detour and actually restores building health");
        foreach(var d in new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right})sim.Rocks.Add(Simulation.Cell(target.Position)+d);
        check(sim.Approach(target.Position,rover.Position)==rover.Position,"fully enclosed building has no fabricated approach route");
    }
}
