// GunboatTests.cs — 回归验证 revision 35 的 Corsair 炮艇：规则门槛、船坞生产、只走水面、对地与对空、数值定位与电脑护航。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/NavalTests.cs → Scripts/Core/Content.cs（Corsair、IsShip）→ 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// The gunboat is the second ship class. The fixture is the coastal map the frigate suite uses, built through the
// ordinary build and recruit calls, so the checks cover the same path a player takes.
public static class GunboatTests
{
    /// <summary>回归验证炮艇；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Coast(bool gunboats)
        {
            var world=new Simulation(2,expandedMap:false){ComputerEnabled=false,ModernControls=true,CombinedArms=gunboats};
            world.Teams[0].Credits=10000;
            world.Spawn(0,Kind.Factory,new(4,10));world.Spawn(0,Kind.PowerPlant,new(4,13));
            return world;
        }
        check(Content.IsShip(Kind.Corsair)&&Content.IsShip(Kind.Tidebreaker)&&!Content.IsShip(Kind.Tank)&&(int)Kind.Corsair==Enum.GetValues<Kind>().Length-1,
            "gunboat: a ship kind appended after every stored kind value");
        var corsair=FactionRoster.Get(Faction.Bastion,Kind.Corsair);var frigate=FactionRoster.Get(Faction.Bastion,Kind.Tidebreaker);
        check(corsair.Movement==MovementClass.Sea&&corsair.Speed>frigate.Speed*1.5f&&corsair.Range<frigate.Range&&corsair.Economy.Cost<frigate.Economy.Cost&&corsair.Health<frigate.Health,
            "gunboat: faster, cheaper, shorter-ranged and lighter than the frigate");
        check(Combat.Supports(corsair.Economy.Targets,CombatLayer.Air)&&Combat.Supports(corsair.Economy.Targets,CombatLayer.Ground)&&!Combat.Supports(frigate.Economy.Targets,CombatLayer.Air),
            "gunboat: reaches aircraft and surface targets; the frigate still cannot shoot aircraft");
        check(Factions.Playable.All(f=>FactionRoster.Get(f,Kind.Corsair).Available),"gunboat: every faction can build it");

        var sim=Coast(true);
        check(sim.Build(0,Kind.Shipyard,new(1,5),out _),"gunboat: the fixture shipyard is placed on the coast");
        var yard=sim.Units.Single(u=>u.Kind==Kind.Shipyard);
        for(int i=0;i<630;i++)sim.Tick(1f/30);
        check(yard.Ready&&sim.RecruitmentRequirement(0,Kind.Corsair,yard.Id)==""&&sim.Enqueue(0,Kind.Corsair,yard.Id,out _),"gunboat: a completed shipyard accepts gunboat production");
        for(int i=0;i<600;i++)sim.Tick(1f/30);
        var boat=sim.Units.SingleOrDefault(u=>u.Kind==Kind.Corsair);
        check(boat is {Seaborne:true}&&sim.SeaWalkable(Simulation.Cell(boat.Position)),"gunboat: launches into the sea");
        if(boat==null)return;
        sim.Order(boat,"move",-1,new(18,12),"Coastal transit",true);
        bool atSea=boat.Path.Count>0;for(int i=0;i<400;i++){sim.Tick(1f/30);atSea&=sim.SeaWalkable(Simulation.Cell(boat.Position));}
        check(atSea&&boat.Position.DistanceTo(boat.Goal)<.6f,"gunboat: completes a transit without crossing land");
        // Anti-air: a hostile raider inside its range is shot down; a frigate in the same place cannot touch one.
        var raider=sim.Spawn(1,Kind.Hornet,boat.Position+new Vector2(2,0));raider.Cooldown=600;
        float before=raider.Hp;for(int i=0;i<240&&raider.Alive;i++){raider.Cooldown=600;sim.Tick(1f/30);}
        check(raider.Hp<before,"gunboat: engages a hostile aircraft in range");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.Get(boat.Id) is {Seaborne:true,Kind:Kind.Corsair},"gunboat: survives a save round trip as a ship");
        // Rules before revision 35 have no gunboats.
        var old=Coast(false);
        old.Build(0,Kind.Shipyard,new(1,5),out _);var oldYard=old.Units.Single(u=>u.Kind==Kind.Shipyard);
        for(int i=0;i<630;i++)old.Tick(1f/30);
        check(oldYard.Ready&&!old.Enqueue(0,Kind.Corsair,oldYard.Id,out var refusal)&&refusal.Contains("Gunboats")&&old.Enqueue(0,Kind.Tidebreaker,oldYard.Id,out _),
            "gunboat: earlier rules refuse the gunboat and still build frigates");
        // The computer escorts its frigates on a coastal map under revision 35 and never did before.
        int Escorts(int revision)
        {
            var players=MatchParticipants.FreeForAll(2,false).Players.Select(p=>p with{Controller=ParticipantController.Computer,Difficulty=OpponentDifficulty.Veteran}).ToArray();
            var world=new Simulation(participants:new MatchParticipants(players,battlefield:ParticipantMap.TidalRing),adaptiveParticipantLayout:true,startingCredits:10000);
            if(revision<35){world.ParticipantRulesRevision=revision;world.CombinedArms=false;}
            int peak=0;
            for(int tick=0;tick<30*420&&!world.Finished;tick++)
            {
                world.TickHybridAi();world.Tick(1f/30);
                if(tick%30!=0)continue;
                foreach(var core in world.Units.Where(u=>u.Alive&&u.Kind==Kind.Base))core.Hp=core.MaxHp;
                peak=Math.Max(peak,world.Units.Count(u=>u.Alive&&u.Kind==Kind.Corsair));
            }
            return peak;
        }
        int now=Escorts(35),earlier=Escorts(34);
        check(now>=1&&earlier==0,$"gunboat: the computer builds escorts under revision 35 ({now}) and none under 34 ({earlier})");
    }
}
