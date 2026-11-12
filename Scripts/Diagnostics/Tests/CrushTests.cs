// CrushTests.cs — 回归验证 revision 35 的碾压规则：谁能碾压、何时碾压、旧规则不变、存档与哈希。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → Scripts/Simulation/Crush.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using System.Collections.Generic;
using Godot;
namespace SignalFront;
// A driving heavy vehicle kills hostile infantry under its hull (Simulation/Crush.cs). The fixtures disarm nobody:
// the soldier is placed directly on the vehicle's route and the checks look at who is alive after the pass.
public static class CrushTests
{
    /// <summary>回归验证碾压规则；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation World(bool combinedArms)
        {
            var world=new Simulation(expandedMap:false){ComputerEnabled=false,ModernControls=true,CombinedArms=combinedArms};
            world.Rocks.Clear();world.Water.Clear();world.MutableUnits.RemoveAll(u=>!u.Building);
            return world;
        }
        // Drives the vehicle along a row through a soldier standing on it; returns whether the soldier survived.
        bool Survives(Simulation world,Kind driver,int driverTeam,int soldierTeam,Kind soldierKind=Kind.Infantry)
        {
            var vehicle=world.Spawn(driverTeam,driver,new(6,12));
            var soldier=world.Spawn(soldierTeam,soldierKind,new(10,12));
            // The soldier holds still and the vehicle is told to move, not attack, so only the hull can kill.
            soldier.Hp=soldier.MaxHp;
            world.Order(vehicle,"move",-1,new(16,12),"Drive through",true);
            for(int i=0;i<360&&soldier.Alive&&vehicle.Alive&&vehicle.Position.X<13;i++)
            {
                // Keep the pair from shooting each other to death before contact.
                vehicle.Cooldown=5;soldier.Cooldown=5;soldier.Hp=soldier.MaxHp;
                world.Tick(1f/30);
            }
            bool alive=soldier.Alive;
            world.MutableUnits.Remove(vehicle);world.MutableUnits.Remove(soldier);
            return alive;
        }
        var sim=World(true);
        check(sim.Rules.InfantryCrush&&!World(false).Rules.InfantryCrush,"crush: the rule follows the combined-arms opt-in");
        check(!Survives(sim,Kind.Tank,0,1),"crush: a driving tank kills hostile infantry on its route");
        check(!Survives(sim,Kind.Harvester,0,1,Kind.Rocket),"crush: a harvester crushes rocket infantry too");
        check(Survives(sim,Kind.Tank,0,0),"crush: a tank never crushes its own infantry");
        check(Survives(sim,Kind.Artillery,0,1),"crush: light vehicles drive through without crushing");
        check(Simulation.CanCrush(Kind.PrismTank)&&!Simulation.CanCrush(Kind.Medic)&&!Simulation.CanCrush(Kind.Atlas),"crush: only heavy tracked hulls crush");
        check(Survives(World(false),Kind.Tank,0,1),"crush: worlds without the opt-in keep infantry alive under tanks");
        // A parked tank next to infantry is harmless.
        var parked=World(true);
        var hull=parked.Spawn(0,Kind.Tank,new(8,12));var beside=parked.Spawn(1,Kind.Infantry,new(8.4f,12));
        for(int i=0;i<30;i++){hull.Cooldown=5;beside.Cooldown=5;beside.Hp=beside.MaxHp;parked.Tick(1f/30);}
        check(beside.Alive,"crush: a parked tank does not crush");
        // The kill is a normal loss: recorded for feedback and credited to the crusher's side.
        var credit=World(true);
        var crusher=credit.Spawn(0,Kind.Tank,new(6,12));var victim=credit.Spawn(1,Kind.Infantry,new(10,12));
        credit.Order(crusher,"move",-1,new(16,12),"Drive through",true);
        for(int i=0;i<300&&victim.Alive;i++){crusher.Cooldown=5;victim.Cooldown=5;victim.Hp=victim.MaxHp;credit.Tick(1f/30);}
        check(!victim.Alive&&credit.Destructions.Any(d=>d.Id==victim.Id)&&credit.CombatDamage.GetValueOrDefault((0,1))>0,"crush: the loss is recorded and credited like any other kill");
        // After-action counters follow the same kill and survive a save.
        var counted=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(credit.Snapshot())));
        check(credit.Teams[1].Lost==1&&credit.Teams[0].Destroyed==1&&credit.Teams[0].Lost==0&&counted.Teams[1].Lost==1&&counted.Teams[0].Destroyed==1,
            "after action: losses and kills are counted per side and saved");
        // Persistence and hash.
        var plain=World(false);var flagged=World(true);
        check(plain.WorldHash()!=flagged.WorldHash(),"crush: the opt-in is part of the world hash");
        check(Simulation.Restore(SaveGame.Decode(SaveGame.Encode(flagged.Snapshot()))).CombinedArms&&!Simulation.Restore(SaveGame.Decode(SaveGame.Encode(plain.Snapshot()))).CombinedArms,
            "crush: the opt-in is saved and absent from older saves");
        check(!SaveGame.Encode(plain.Snapshot()).Contains("CombinedArms"),"crush: a world without the opt-in writes no new field");
        // Revision 35 harvester right of way: a tank parked in a two-cell lane no longer stops a harvester for good.
        bool Passes(bool rightOfWay)
        {
            var lane=new Simulation(expandedMap:false){ComputerEnabled=false,ModernControls=true,SoftBodySpacing=true,CombinedArms=rightOfWay};
            lane.Rocks.Clear();lane.Water.Clear();lane.MutableUnits.RemoveAll(u=>!u.Building);
            // Rows 11 and 12 are open between two rock walls from column 8 to 16.
            for(int x=8;x<=16;x++){lane.Rocks.Add(new Vector2I(x,10));lane.Rocks.Add(new Vector2I(x,13));}
            var parked=lane.Spawn(0,Kind.Tank,new(12,12));
            var harvester=lane.Spawn(0,Kind.Harvester,new(5,12));
            lane.Order(harvester,"move",-1,new(20,12),"Through the lane",true);
            for(int i=0;i<1200&&harvester.Position.X<17;i++)lane.Tick(1f/30);
            return harvester.Position.X>=17&&parked.Alive;
        }
        check(Passes(true),"right of way: a driving harvester squeezes past a tank parked in a two-cell lane");
        check(!Passes(false),"right of way: worlds before revision 35 keep the soft spacing that holds the harvester");
        // Revision 35 balance era: units carry the era of their world, restored worlds restamp it, old worlds keep 90%.
        var era35=World(true);var era0=World(false);
        var tuned=era35.Spawn(0,Kind.Tank,new(6,6));var legacyTank=era0.Spawn(0,Kind.Tank,new(6,6));
        check(tuned.BalanceEra==FactionRoster.Era35&&legacyTank.BalanceEra==0&&era35.Base(0).BalanceEra==FactionRoster.Era35&&era0.Base(0).BalanceEra==0,
            "balance era: units, including those spawned by the constructor, carry their world's era");
        float early=FactionRoster.Get(Faction.Resonance,Kind.Tank).Weapon.VehicleDamage,later=FactionRoster.Get(Faction.Resonance,Kind.Tank,FactionRoster.Era35).Weapon.VehicleDamage;
        float reference=FactionRoster.Get(Faction.Bastion,Kind.Tank).Weapon.VehicleDamage;
        check(MathF.Abs(early-reference*.9f)<.001f&&MathF.Abs(later-reference*.95f)<.001f&&FactionRoster.Get(Faction.Bastion,Kind.Tank,FactionRoster.Era35).Weapon.VehicleDamage==reference,
            "balance era: Resonance weapons deal 95% under revision 35 and 90% before; other factions are unchanged");
        check(Simulation.Restore(SaveGame.Decode(SaveGame.Encode(era35.Snapshot()))).Units.All(u=>u.BalanceEra==FactionRoster.Era35)&&
            Simulation.Restore(SaveGame.Decode(SaveGame.Encode(era0.Snapshot()))).Units.All(u=>u.BalanceEra==0),"balance era: restored worlds restamp every unit");
        // Revision 35 army limit: larger with fewer sides, 64 under earlier rules, and the computer's target follows it.
        check(plain.ArmyCap==Simulation.UnitCap&&flagged.ArmyCap==96,"army cap: 64 without the opt-in and 96 for two sides with it");
        int[] expected={96,80,72,64,64};
        for(int count=2;count<=6;count++)
        {
            var many=new Simulation(participants:MatchParticipants.FreeForAll(count,false),adaptiveParticipantLayout:true){ComputerEnabled=false};
            check(many.ParticipantRulesRevision==35&&many.ArmyCap==expected[count-2],$"army cap: {count} sides field {expected[count-2]} units each under revision 35");
            var earlier=new Simulation(participants:MatchParticipants.FreeForAll(count,false),adaptiveParticipantLayout:true){ComputerEnabled=false,ParticipantRulesRevision=34,CombinedArms=false};
            check(earlier.ArmyCap==Simulation.UnitCap&&!earlier.Rules.InfantryCrush,$"army cap: {count} sides under revision 34 keep 64 and no crush");
        }
        check(flagged.PressureFor(OpponentDifficulty.Brutal).ArmyTarget==96&&flagged.PressureFor(OpponentDifficulty.Relaxed).ArmyTarget==12&&plain.PressureFor(OpponentDifficulty.Brutal).ArmyTarget==64,
            "army cap: full-strength computer profiles follow the limit and Relaxed keeps its small army");
    }
}
