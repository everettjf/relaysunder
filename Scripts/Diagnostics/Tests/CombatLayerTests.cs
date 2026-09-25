// CombatLayerTests.cs — 回归验证空地目标层的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证空地目标层的正常路径与边界条件。</summary>
public static class CombatLayerTests
{
    /// <summary>回归验证空地目标层的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        check(Combat.Supports(CombatLayer.Ground|CombatLayer.Air,CombatLayer.Air)&&
            !Combat.Supports(CombatLayer.Air,CombatLayer.Missile)&&!Combat.Supports(CombatLayer.Ground,CombatLayer.None),
            "air targeting does not implicitly grant missile interception");
        var original=Content.Get(Kind.Harvester);var tankDefinition=Content.Get(Kind.Tank);
        try
        {
            // Test-only air profile exercises actual combat without shipping an incomplete unit.
            Content.SetDefinitionForTest(Kind.Harvester,original with{Layer=CombatLayer.Air});
            var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};
            foreach(var unit in sim.Units.Where(u=>!u.Building))unit.Hp=0;
            var tank=sim.Spawn(0,Kind.Tank,new(16,10));
            var aircraft=sim.Spawn(1,Kind.Harvester,new(19,10));
            var infantry=sim.Spawn(1,Kind.Infantry,new(19,11));
            sim.RefreshVision();
            check(!sim.Apply(tank.Id,tank.Revision,"attack",aircraft.Id,"test",true,out var reason)&&reason=="Weapon cannot target this layer",
                "model attack rejects visible incompatible air target");
            check(Combat.Damage(tank,aircraft)==0,"incompatible direct damage is zero");
            check(BattleObservation.IncomingThreats(sim,aircraft)==0,"ground weapons do not inflate aircraft threat facts");
            sim.Order(tank,"attack",aircraft.Id,aircraft.Position,"test manual",true);
            float health=aircraft.Hp,groundHealth=infantry.Hp;
            sim.Tick(.1f);
            check(aircraft.Hp==health&&infantry.Hp<groundHealth,"automatic fire skips incompatible manual target and hits eligible ground enemy");
            sim.Shells.Add(new(0,tank.Position,aircraft.Position,sim.Time,sim.Time));sim.Tick(.1f);
            check(aircraft.Hp==health,"ground shell splash excludes airborne target");
            Content.SetDefinitionForTest(Kind.Tank,tankDefinition with{Targets=CombatLayer.Ground|CombatLayer.Air});
            tank.Cooldown=0;sim.RefreshVision();
            check(BattleObservation.IncomingThreats(sim,aircraft)==1,"explicit air capability participates in threat evaluation");
            sim.Tick(.1f);
            check(aircraft.Hp<health,"explicit air capability permits actual weapon fire");
        }
        finally
        {
            Content.SetDefinitionForTest(Kind.Harvester,original);Content.SetDefinitionForTest(Kind.Tank,tankDefinition);
        }
    }
}
