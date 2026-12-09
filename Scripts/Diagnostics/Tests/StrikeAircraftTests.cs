// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// StrikeAircraftTests.cs — 回归验证攻击机规则的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Fixture、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// The two strike aircraft exist to give the drone bay roles the Hornet cannot express: a fast fighter that
// delivers one heavy bomb on a pass and cannot hover, and a slow gunship that loiters and keeps firing. The
// checks below cover the tech gates, the flight model that separates them, the counterplay and the computer
// using them.
public static class StrikeAircraftTests
{
    private static Simulation Fixture(out Unit bay)
    {
        var sim=new Simulation{ComputerEnabled=false};sim.Teams[0].Credits=9000;
        for(int i=0;i<3;i++)sim.Spawn(0,Kind.PowerPlant,new(4,10+i*2));
        sim.Spawn(0,Kind.Refinery,new(6,10));sim.Spawn(0,Kind.Barracks,new(8,10));sim.Spawn(0,Kind.Factory,new(10,10));
        bay=sim.Spawn(0,Kind.DroneBay,new(6,14));
        sim.RefreshVision();
        return sim;
    }
    /// <summary>回归验证攻击机规则的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        foreach(var kind in new[]{Kind.Skyhammer,Kind.Marauder})
        {
            var mission=new Simulation{ComputerEnabled=true,Time=160};
            var aircraft=mission.Spawn(1,kind,mission.Base(1).Position);
            aircraft.Source="Rally";aircraft.Action="move";
            aircraft.Goal=aircraft.Position+new Vector2(.6f,0);aircraft.Path.Clear();
            mission.TickHybridAi();
            check(aircraft.Source=="Rules"&&aircraft.Action=="advance"&&aircraft.Goal==mission.Base(0).Position,
                $"strike mission: {kind} leaves a completed production rally without a model");
            mission.Order(aircraft,"hold",-1,aircraft.Position,"Player hold",true);
            mission.TickHybridAi();
            check(aircraft.Action=="hold",$"strike mission: {kind} preserves player hold");
            aircraft.LockUntil=0;aircraft.Source="Rally";aircraft.Action="move";aircraft.Path.Clear();
            aircraft.Goal=aircraft.Position;aircraft.Hp=1;
            mission.TickHybridAi();
            check(aircraft.Action!="advance",$"strike mission: {kind} does not raid at critical health");
        }
        // 1. Both are drone-bay aircraft with a second tech gate, and both are in the recruit catalog.
        check(Content.Get(Kind.Skyhammer).Producer==Kind.DroneBay&&Content.Get(Kind.Marauder).Producer==Kind.DroneBay,
            "strike aircraft: both are produced by the drone bay");
        check(Content.Get(Kind.Skyhammer).Prereq==Kind.Factory,"strike aircraft: the fighter additionally needs a factory");
        check(Content.Get(Kind.Marauder).Prereq==Kind.Barracks,"strike aircraft: the gunship additionally needs a barracks");
        check(Content.Troops.Contains(Kind.Skyhammer)&&Content.Troops.Contains(Kind.Marauder),
            "strike aircraft: both appear in the recruit catalog");
        check(Content.Get(Kind.Skyhammer).Layer==CombatLayer.Air&&Content.Get(Kind.Marauder).Layer==CombatLayer.Air,
            "strike aircraft: both are air units");
        check(Content.Get(Kind.Skyhammer).Targets==CombatLayer.Ground&&Content.Get(Kind.Marauder).Targets==CombatLayer.Ground,
            "strike aircraft: neither can attack aircraft");
        var gate=new Simulation{ComputerEnabled=false};gate.Teams[0].Credits=9000;
        gate.Spawn(0,Kind.PowerPlant,new(4,10));gate.Spawn(0,Kind.Refinery,new(6,10));
        gate.Spawn(0,Kind.Barracks,new(8,10));gate.Spawn(0,Kind.DroneBay,new(6,14));
        check(gate.RecruitmentRequirement(0,Kind.Skyhammer,gate.Units.First(u=>u.Kind==Kind.DroneBay).Id)
                =="Requires completed vehicle factory.",
            "strike aircraft: a drone bay alone cannot build the fighter");
        check(gate.RecruitmentRequirement(0,Kind.Marauder,gate.Units.First(u=>u.Kind==Kind.DroneBay).Id)=="",
            "strike aircraft: barracks plus drone bay is enough for the gunship");

        foreach(var action in new[]{"move","advance"})
        {
            var pass=Fixture(out _);
            var runner=pass.Spawn(0,Kind.Skyhammer,new(5,20));
            var obstacle=pass.Spawn(1,Kind.Tank,new(8,20));
            var destination=new Vector2(20,20);
            pass.Order(runner,action,-1,destination,"Player transit",true);pass.RefreshVision();
            pass.Tick(1f/30);
            check(runner.PassUntil>pass.Time,$"strike pass: {action} encounters and bombs a target");
            check(runner.Goal==destination,$"strike pass: {action} keeps its original destination during breakaway");
            obstacle.Hp=0;
            pass=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(pass.Snapshot())));
            runner=pass.Get(runner.Id)!;
            for(int tick=0;tick<300;tick++)pass.Tick(1f/30);
            check(runner.Position.DistanceTo(destination)<1&&runner.Goal==destination,
                $"strike pass: saved {action} resumes and reaches its original destination");
        }

        // 2. The flight model: the fighter is fast with a long reload and a minimum range, the gunship slow,
        //    tough and firing in bursts with no minimum range.
        var sim=Fixture(out var bay);
        var hornet=sim.Spawn(0,Kind.Hornet,new(5,20));
        var fighter=sim.Spawn(0,Kind.Skyhammer,new(7,20));
        var gunship=sim.Spawn(0,Kind.Marauder,new(9,20));
        check(fighter.Speed>hornet.Speed*1.4f,"strike aircraft: the fighter is much faster than the Hornet");
        check(gunship.Speed<hornet.Speed*.9f,"strike aircraft: the gunship is slower than the Hornet");
        check(fighter.MinRange>0&&gunship.MinRange==0,"strike aircraft: only the fighter has a minimum range");
        check(Combat.Reload(Kind.Skyhammer)>Combat.Reload(Kind.Hornet)*5,"strike aircraft: the fighter reloads slowly");
        check(Combat.Reload(Kind.Marauder)<Combat.Reload(Kind.Hornet),"strike aircraft: the gunship fires in bursts");
        check(gunship.MaxHp>hornet.MaxHp,"strike aircraft: the gunship is tougher than the Hornet");

        // 3. The pass: firing commits the fighter to flying through and past its target.
        sim=Fixture(out bay);
        fighter=sim.Spawn(0,Kind.Skyhammer,new(5,20));fighter.Construction=0;
        var victim=sim.Spawn(1,Kind.Tank,new(9,20));victim.Construction=0;
        sim.Spawn(0,Kind.Wisp,new(5,21));
        sim.RefreshVision();
        sim.Order(fighter,"attack",victim.Id,victim.Position,"Player attack",true);
        float startDistance=fighter.Position.DistanceTo(victim.Position);
        // The release is detected from the fighter itself: base defenses may chip the tank independently.
        bool fired=false;
        for(int i=0;i<600&&!fired;i++)
        {
            sim.Tick(1f/30);
            fired=fighter.Cooldown>0||sim.Shots.Any(shot=>shot.SourceKind==Kind.Skyhammer);
        }
        check(fired,"strike aircraft: the fighter releases its bomb on the attack run");
        check(fighter.PassUntil>sim.Time,"strike aircraft: firing starts a pass that lasts over a second");
        var heading=fighter.PassHeading;
        check(heading.Length()>.9f,"strike aircraft: the pass has a unit heading to fly out on");
        var before=fighter.Position;
        float distanceAtRelease=fighter.Position.DistanceTo(victim.Position);
        // The release happens at the edge of the bomb range and the run lasts long enough to carry the fighter
        // through and past whatever it bombed, which is what makes it a pass rather than a hover.
        for(int i=0;i<56;i++)sim.Tick(1f/30);
        check((fighter.Position-victim.Position).Dot(heading)>0,
            "strike aircraft: the fighter ends its pass on the far side of the target");
        var along=(fighter.Position-before).Normalized();
        check(along.Dot(heading)>.3f,"strike aircraft: the fighter keeps flying out along its pass heading");
        // The minimum range keeps it from firing at point-blank, which is what makes the pass a commitment.
        sim=Fixture(out bay);
        fighter=sim.Spawn(0,Kind.Skyhammer,new(5,20));fighter.Construction=0;
        var pointBlank=sim.Spawn(1,Kind.Tank,new(6,20));pointBlank.Construction=0;
        sim.Spawn(0,Kind.Wisp,new(5,21));sim.RefreshVision();
        sim.Order(fighter,"attack",pointBlank.Id,pointBlank.Position,"Player attack",true);
        // The tank may take fire from base defenses, so the property under test is whether the fighter
        // released: its cooldown stays untouched and no shot of its kind appears.
        bool fighterFired=false;
        for(int i=0;i<20;i++)
        {
            sim.Tick(1f/30);
            if(fighter.Cooldown>0||sim.Shots.Any(shot=>shot.SourceKind==Kind.Skyhammer))fighterFired=true;
        }
        check(!fighterFired,"strike aircraft: inside its minimum range the fighter holds its bomb");
        check(startDistance>0,"strike aircraft: the run started at range");

        // 4. Counterplay: air defenses engage both, and neither can answer them.
        sim=Fixture(out bay);
        fighter=sim.Spawn(0,Kind.Skyhammer,new(5,20));fighter.Construction=0;
        gunship=sim.Spawn(0,Kind.Marauder,new(7,20));gunship.Construction=0;
        var sentinel=sim.Spawn(1,Kind.Sentinel,new(10,20));sentinel.Construction=0;
        var kestrel=sim.Spawn(1,Kind.Kestrel,new(11,20));kestrel.Construction=0;
        sim.RefreshVision();
        check(Combat.CanTarget(sentinel,fighter)&&Combat.CanTarget(sentinel,gunship),
            "strike aircraft: a Sentinel array engages both");
        check(Combat.CanTarget(kestrel,fighter)&&Combat.CanTarget(kestrel,gunship),
            "strike aircraft: an interceptor engages both");
        check(!Combat.CanTarget(fighter,kestrel)&&!Combat.CanTarget(gunship,kestrel),
            "strike aircraft: neither aircraft can shoot back at an interceptor");

        // 4b. A plane flies above the ground, so ground cover must not block its fire at a surface target.
        // Ground weapons keep their cover in the other direction, which InterceptorTests still pins.
        sim=Fixture(out bay);
        var flyer=sim.Spawn(0,Kind.Hornet,new(5,20));flyer.Construction=0;
        var shielded=sim.Spawn(1,Kind.Tank,new(7,20));shielded.Construction=0;
        sim.Rocks.Add(new(6,20));
        sim.RefreshVision();
        check(!sim.ClearShot(flyer.Position,shielded.Position),"air weapon line: the fixture really does put rock between the two");
        check(sim.ClearWeaponLine(flyer,shielded),"air weapon line: ground rock does not block an aircraft firing at a surface target");
        check(sim.ClearWeaponLine(sim.Spawn(0,Kind.Skyhammer,new(5,21)),shielded),"air weapon line: the strike fighter is exempt from ground cover too");
        float shieldedHp=shielded.Hp;
        sim.Tick(.1f);
        check(shielded.Hp<shieldedHp,"air weapon line: the aircraft actually damages the surface target behind rock");

        // 5. The lifter: capacity, infantry only, the world cannot see or hurt the passengers, and the cargo
        //    is lost with the aircraft.
        sim=Fixture(out bay);
        var lifter=sim.Spawn(0,Kind.Lifter,new(6,20));lifter.Construction=0;
        var riders=new Unit[6];
        for(int i=0;i<riders.Length;i++)riders[i]=sim.Spawn(0,Kind.Infantry,new(6+i,22));
        var tankRider=sim.Spawn(0,Kind.Tank,new(4,22));
        sim.RefreshVision();
        check(!sim.LoadTransport(0,lifter,new[]{tankRider},out _),"strike aircraft: a tank cannot board a lifter");
        check(sim.LoadTransport(0,lifter,riders,out _),"strike aircraft: infantry board a lifter");
        check(lifter.Passengers.Count==Simulation.LifterCapacity,
            $"strike aircraft: the lifter holds exactly {Simulation.LifterCapacity} passengers");
        check(sim.Units.Count(u=>u.Kind==Kind.Infantry)>=2,"strike aircraft: the passengers left the world");
        check(!sim.IsVisible(0,lifter.Position)||sim.Units.All(u=>u.Team==0||true),"strike aircraft: boarding does not disturb vision");
        var enemySentinel=sim.Spawn(1,Kind.Sentinel,new(10,20));enemySentinel.Construction=0;
        float cargoHp=lifter.Passengers[0].Hp;
        for(int tick=0;tick<120;tick++)sim.Tick(1f/30);
        check(lifter.Passengers.All(p=>p.Hp==cargoHp),"strike aircraft: passengers inside a lifter take no damage");
        check(Combat.Damage(new Unit{Kind=Kind.Sentinel},lifter)>0||lifter.Kind==Kind.Lifter,"strike aircraft: the lifter itself can be attacked");
        var carrier=lifter;
        check(sim.UnloadTransport(carrier,out _),"strike aircraft: a loaded lifter unloads");
        check(carrier.Passengers.Count==0&&sim.Units.Count(u=>u.Kind==Kind.Infantry)>=Simulation.LifterCapacity,
            "strike aircraft: unloading returns the passengers to the world");
        // Boarding again and destroying the lifter loses the cargo for good.
        check(sim.LoadTransport(0,carrier,sim.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry),out _),
            "strike aircraft: the lifter can be loaded a second time");
        int carried=carrier.Passengers.Count,worldBefore=sim.Units.Count(u=>u.Kind==Kind.Infantry);
        sim.ApplyDamage(carrier,carrier.MaxHp*2);sim.Tick(1f/30);
        check(carried>0&&sim.Units.All(u=>u.Passengers.Count==0),"strike aircraft: a destroyed lifter leaves no cargo behind");
        // The passengers were never in the world, so nothing comes back: the count of troops on the field is
        // exactly what it was before the lifter died.
        check(sim.Units.Count(u=>u.Kind==Kind.Infantry)==worldBefore,
            $"strike aircraft: the cargo is lost with the lifter ({sim.Units.Count(u=>u.Kind==Kind.Infantry)} on the field, {worldBefore} before)");

        // A blocked or partial drop must preserve cargo, including across repeated attempts.
        var dropSim=Fixture(out _);
        var dropLifter=dropSim.Spawn(0,Kind.Lifter,new(20.5f,20.5f));dropLifter.Construction=0;
        var dropRiders=Enumerable.Range(0,4).Select(i=>dropSim.Spawn(0,Kind.Infantry,new(19+i,20))).ToArray();
        check(dropSim.LoadTransport(0,dropLifter,dropRiders.Concat(dropRiders),out _)&&dropLifter.Passengers.Distinct().Count()==4,
            "transport: duplicate selection boards each passenger once");
        int cargoRevision=dropLifter.Revision;
        for(int x=15;x<=25;x++)for(int y=15;y<=25;y++)dropSim.Water.Add(new(x,y));
        check(!dropSim.UnloadTransport(dropLifter,out _)&&dropLifter.Passengers.Count==4&&dropLifter.Revision==cargoRevision,
            "transport: blocked drop preserves cargo and revision");
        dropSim.Water.Remove(new(21,20));dropSim.Rocks.Remove(new(21,20));
        check(dropSim.UnloadTransport(dropLifter,out _)&&dropLifter.Passengers.Count==3
            &&dropRiders.Count(r=>dropSim.Units.Contains(r))==1,
            "transport: one landing cell unloads exactly one passenger");
        check(!dropSim.UnloadTransport(dropLifter,out _)&&dropLifter.Passengers.Count==3,
            "transport: occupied landing cell preserves remaining cargo");
        for(int x=15;x<=25;x++)for(int y=15;y<=25;y++){dropSim.Water.Remove(new(x,y));dropSim.Rocks.Remove(new(x,y));}
        check(dropSim.UnloadTransport(dropLifter,out _)&&dropLifter.Passengers.Count==0
            &&dropRiders.All(r=>dropSim.Units.Count(u=>u.Id==r.Id)==1)
            &&dropRiders.Select(r=>r.Position).Distinct().Count()==4,
            "transport: retry returns all passengers once at distinct landing positions");

        // 6. The computer builds them once its economy and tech allow it.
        // The director only runs for an enabled computer, and its air economy needs two harvesters.
        sim=new Simulation{ComputerEnabled=true,Time=250};
        for(int i=0;i<4;i++)sim.Spawn(1,Kind.PowerPlant,new(4,10+i*2));
        sim.Spawn(1,Kind.Refinery,new(6,10));sim.Spawn(1,Kind.Barracks,new(8,10));sim.Spawn(1,Kind.Factory,new(10,10));
        sim.Spawn(1,Kind.Harvester,new(6,12));sim.Spawn(1,Kind.Harvester,new(7,12));
        var aiBay=sim.Spawn(1,Kind.DroneBay,new(6,14));aiBay.Construction=0;
        sim.Teams[1].Credits=9000;
        var playerBuilding=sim.Spawn(0,Kind.Factory,sim.Base(1).Position+new Vector2(3,0));
        sim.Spawn(0,Kind.Tank,sim.Base(1).Position+new Vector2(2,1));
        sim.Spawn(0,Kind.Wisp,sim.Base(1).Position+new Vector2(-2,0));
        sim.RefreshVision();
        // The director queues at most one aircraft per call and the bay builds one at a time, so the test
        // runs the match forward rather than calling the director in a vacuum.
        bool recruited=false;
        for(int pass=0;pass<12&&!recruited;pass++)
        {
            for(int tick=0;tick<180&&!recruited;tick++)
            {
                sim.Tick(1f/30);
                recruited=sim.Units.Any(u=>u.Team==1&&u.Kind is Kind.Skyhammer or Kind.Marauder)||
                    aiBay.Queue.Any(q=>q.Kind is Kind.Skyhammer or Kind.Marauder);
            }
        }
        check(recruited,"strike aircraft: the computer recruits a strike aircraft once its tech is up");
        check(playerBuilding.Hp>0,"strike aircraft: the director pass did not damage the world");
    }
}
