// CombatLayerTests.cs — 回归验证空地目标层与自动选敌的距离、遮挡和同距取舍。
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
            check(BattleObservation.IncomingThreats(sim,aircraft)==0&&!BattleObservation.HasIncomingThreat(sim,aircraft),"ground weapons do not inflate aircraft threat facts");
            sim.Order(tank,"attack",aircraft.Id,aircraft.Position,"test manual",true);
            float health=aircraft.Hp,groundHealth=infantry.Hp;
            sim.Tick(.1f);
            check(aircraft.Hp==health&&infantry.Hp<groundHealth,"automatic fire skips incompatible manual target and hits eligible ground enemy");
            sim.Shells.Add(new(0,tank.Position,aircraft.Position,sim.Time,sim.Time));sim.Tick(.1f);
            check(aircraft.Hp==health,"ground shell splash excludes airborne target");
            Content.SetDefinitionForTest(Kind.Tank,tankDefinition with{Targets=CombatLayer.Ground|CombatLayer.Air});
            tank.Cooldown=0;sim.RefreshVision();
            check(BattleObservation.IncomingThreats(sim,aircraft)==1&&BattleObservation.HasIncomingThreat(sim,aircraft),"explicit air capability participates in threat evaluation");
            sim.Tick(.1f);
            check(aircraft.Hp<health,"explicit air capability permits actual weapon fire");
        }
        finally
        {
            Content.SetDefinitionForTest(Kind.Harvester,original);Content.SetDefinitionForTest(Kind.Tank,tankDefinition);
        }
        // Actual volleys protect ranking against pruning optimizations: the first
        // candidate can win a tie, lose to a nearer unit, or survive its occlusion.
        foreach(int scenario in new[]{0,1,2})
        {
            var world=new Simulation(expandedMap:false){ComputerEnabled=false};
            world.Rocks.Clear();world.MutableUnits.RemoveAll(u=>!u.Building);
            var shooter=world.Spawn(0,Kind.Tank,new(10,10));
            var first=world.Spawn(1,Kind.Infantry,new(scenario==0?12:13,10));
            var second=world.Spawn(1,Kind.Infantry,new(10,12));
            first.Cooldown=second.Cooldown=100;
            if(scenario==2)world.Rocks.Add(new(10,11));
            world.RefreshVision();
            // A separate observer can reveal a target without clearing this gun's line.
            world.Visible[0,10,12]=world.Explored[0,10,12]=true;
            float firstHealth=first.Hp,secondHealth=second.Hp;
            world.Tick(1f/30);
            bool firstWins=scenario!=1;
            check(firstWins?first.Hp<firstHealth&&second.Hp==secondHealth:first.Hp==firstHealth&&second.Hp<secondHealth,
                $"automatic target ranking: {(scenario==0?"equal distance keeps lower ID":scenario==1?"nearer candidate replaces first":"blocked nearer candidate preserves clear target")}");
        }
        // A unit that acts before the shooter crosses x=8 into the shooter's
        // search rectangle this tick. A start-of-tick-only grid would miss it.
        {
            var world=new Simulation(expandedMap:false){ComputerEnabled=false};
            world.Rocks.Clear();world.Water.Clear();world.MutableUnits.RemoveAll(u=>!u.Building);
            var mover=world.Spawn(1,Kind.Harvester,new(8.01f,10));
            var gun=world.Spawn(0,Kind.Tank,new(3,10));
            gun.Position=new(8-.01f-gun.Range,10);
            world.Order(mover,"move",-1,new(6,10),"bucket crossing",true,record:false);
            mover.Path.Clear();mover.Path.Add(new(6,10));mover.RepathAt=100;
            world.RefreshVision();world.Visible[0,8,10]=world.Explored[0,8,10]=true;
            float health=mover.Hp;world.Tick(1f/30);
            check(mover.Position.X<8&&mover.Hp<health,"automatic fire sees an earlier unit crossing into range and a new spatial bucket in the same tick");
        }
        // Compare complete simulation states, not just the selected target. Move,
        // teleport, remove and re-add units between ticks to exercise index lifetime.
        Simulation CreateTargetWorld(bool linear)
        {
            var world=new Simulation(expandedMap:false){ComputerEnabled=false,LinearWeaponTargetsForAudit=linear};
            world.Rocks.Clear();world.Water.Clear();world.MutableUnits.RemoveAll(u=>!u.Building);
            Kind[] kinds={Kind.Infantry,Kind.Tank,Kind.Rocket,Kind.Artillery,Kind.Hornet};
            for(int i=0;i<48;i++)
            {
                int owner=i%2;
                var unit=world.Spawn(owner,kinds[i%kinds.Length],new(12+i%8*1.1f,8+i/8*1.1f));
                unit.Hp=100000;world.Order(unit,"advance",-1,new(owner==0?25:6,12),"target differential",true,record:false);
            }
            world.RefreshVision();return world;
        }
        var indexed=CreateTargetWorld(false);var reference=CreateTargetWorld(true);
        bool identical=true;
        for(int tick=0;tick<180;tick++)
        {
            foreach(var world in new[]{indexed,reference})
            {
                if(tick==60)
                {
                    var moved=world.Units.First(u=>!u.Building);moved.Position=new(24,12);
                    var removed=world.Units.Last(u=>!u.Building);world.MutableUnits.Remove(removed);
                }
                if(tick==90)world.Spawn(1,Kind.Tank,new(16,12));
                world.Tick(1f/30);
            }
            if(indexed.WorldHash()!=reference.WorldHash()){identical=false;break;}
        }
        check(identical&&indexed.CombatDamage.Values.Sum()>0,"spatial and full-scan targeting produce identical per-tick world hashes through mixed combat, movement and roster changes");
    }
}
