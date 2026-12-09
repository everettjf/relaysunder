// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// StrikeAircraftTests.cs — 检验突击机任务、攻击航线、反制和运输机乘员生命周期。
// 学习顺序：AirWarfare → Simulation.TickUnitMovement → Transport。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

public static class StrikeAircraftTests
{
    public static void Run(Action<bool, string> check)
    {
        var world = PowerTestWorld.Create();
        var bay = world.Spawn(0, Kind.DroneBay, new(5, 5));
        foreach (var (kind, gate) in new[] { (Kind.Skyhammer, Kind.Factory), (Kind.Marauder, Kind.Barracks) })
        {
            var definition = Content.Get(kind);
            check(definition.Producer == Kind.DroneBay && definition.Prereq == gate && Content.Troops.Contains(kind),
                $"{kind} is a drone-bay recruit with its own technology requirement");
            check(world.RecruitmentRequirement(0, kind, bay.Id).Length > 0, $"a bay without {gate} cannot build {kind}");
            world.Spawn(0, gate, new(3, kind == Kind.Skyhammer ? 7 : 13));
            check(world.Enqueue(0, kind, bay.Id, out _) && bay.Queue.Last().Kind == kind, $"{kind} enters the queue when both structures are ready");
            VerifyMission(kind, check);
        }

        var fighter = world.Spawn(0, Kind.Skyhammer, new(9, 6));
        var gunship = world.Spawn(0, Kind.Marauder, new(9, 11));
        var raider = world.Spawn(0, Kind.Hornet, new(7, 14));
        var interceptor = world.Spawn(1, Kind.Kestrel, new(9, 12));
        var sentinel = world.Spawn(1, Kind.Sentinel, new(12, 13));
        var target = world.Spawn(1, Kind.Refinery, new(11, 11));
        world.Rocks.Add(new(10, 11));
        check(!world.ClearShot(gunship.Position, target.Position) && world.ClearWeaponLine(gunship, target)
            && world.ClearWeaponLine(fighter, target), "air-to-ground weapons ignore obstructing surface rock");
        check(fighter.Airborne && gunship.Airborne && fighter.Speed > raider.Speed && gunship.Speed < raider.Speed
            && gunship.MaxHp > raider.MaxHp, "fighter speed and gunship endurance distinguish their flight roles");
        check(fighter.MinRange > 0 && gunship.MinRange == 0 && Combat.Reload(fighter) > 10 && Combat.Reload(gunship) < 1,
            "minimum range and reload enforce a single bomb pass versus close-range bursts");
        foreach (var aircraft in new[] { fighter, gunship })
        {
            check(Combat.CanTarget(interceptor, aircraft) && Combat.CanTarget(sentinel, aircraft)
                && !Combat.CanTarget(aircraft, interceptor) && Combat.CanTarget(aircraft, target),
                $"{aircraft.Kind} is vulnerable to air defense and can return fire only against surface targets");
        }
        world.RefreshVision();
        world.Order(gunship, "attack", target.Id, target.Position, "rock line", true);
        world.Tick(1f / 30);
        check(target.Hp < target.MaxHp && gunship.Cooldown > 0, "gunship burst crosses the blocked ground line and damages its target");
        foreach (string action in new[] { "move", "advance" }) VerifyPass(action, check);
        VerifyCargo(check);
        VerifyProcurement(check);
    }

    private static void VerifyMission(Kind kind, Action<bool, string> check)
    {
        var sim = PowerTestWorld.Create();
        sim.Time = 210;
        sim.ComputerEnabled = true;
        var pilot = sim.Spawn(1, kind, new(17, 14));
        pilot.Action = "move";
        pilot.Source = "Rally";
        pilot.Goal = pilot.Position;
        sim.TickHybridAi();
        check(pilot.Action == "advance" && pilot.Goal == sim.Base(0).Position, $"{kind} takes an offline mission after its rally ends");
        sim.Order(pilot, "hold", -1, pilot.Position, "retain wing", true);
        sim.TickHybridAi();
        check(pilot.Action == "hold" && pilot.Source == "Player", $"{kind} preserves an explicit hold");
        pilot.Source = "Pending";
        pilot.Hp = pilot.MaxHp * .1f;
        sim.TickHybridAi();
        check(pilot.Action != "advance", $"{kind} avoids a fresh raid while critically damaged");
    }

    private static void VerifyPass(string action, Action<bool, string> check)
    {
        var sim = PowerTestWorld.Create();
        var jet = sim.Spawn(0, Kind.Skyhammer, new(7, 11));
        var building = PowerTestWorld.Add(sim, 1, Kind.Refinery, new(10, 11));
        // A single bomb clears the encounter, leaving the route open after the breakaway.
        building.Hp = 20;
        var goal = new Vector2(16, 16);
        sim.Order(jet, action, -1, goal, "air corridor", true);
        sim.Tick(1f / 30);
        check(building.Hp < building.MaxHp && jet.Cooldown > 10 && jet.PassUntil > sim.Time + 1, $"{action} releases a bomb and commits to an exit pass");
        var direction = jet.PassHeading;
        check(Math.Abs(direction.Length() - 1) < .001 && jet.Goal == goal, "exit steering stores a unit heading and retains the ordered destination");
        var resumed = PowerTestWorld.Copy(sim);
        var saved = resumed.Get(jet.Id)!;
        check(saved.PassUntil == jet.PassUntil && saved.PassHeading == direction && saved.Goal == goal, "a saved in-progress flight restores heading, timer and mission");
        while (sim.Time < 1.55f) sim.Tick(1f / 30);
        check((jet.Position - building.Position).Dot(direction) > 0, "the committed pass crosses to the far side of the target");
        for (int n = 0; n < 300; n++) resumed.Tick(1f / 30);
        check(saved.Position.DistanceTo(goal) < 1, $"{action} resumes its original route after a loaded attack pass");
        var close = PowerTestWorld.Create();
        var hovering = close.Spawn(0, Kind.Skyhammer, new(8, 12));
        PowerTestWorld.Add(close, 1, Kind.Harvester, hovering.Position + Vector2.Down * .4f);
        close.Tick(1f / 30);
        check(hovering.PassUntil == 0 && hovering.Cooldown <= 0, "a point-blank contact cannot start a bombing pass");
    }

    private static void VerifyCargo(Action<bool, string> check)
    {
        var sim = PowerTestWorld.Create();
        var site = new Vector2(11, 10);
        var carrier = sim.Spawn(0, Kind.Lifter, site);
        var armored = sim.Spawn(0, Kind.Tank, site + Vector2.Right);
        var riders = Enumerable.Range(0, 4).Select(i => sim.Spawn(0, i % 2 == 0 ? Kind.Rocket : Kind.Infantry,
            site + new Vector2(.25f * i, .1f))).ToArray();
        check(!sim.LoadTransport(0, carrier, [armored], out _), "tank is refused by infantry transport");
        sim.RefreshVision();
        check(sim.LoadTransport(0, carrier, riders.Concat(riders), out _) && carrier.Passengers.Count == 4
            && carrier.Passengers.Select(u => u.Id).Distinct().Count() == 4, "duplicate selection boards exactly four distinct infantry");
        sim.RefreshVision();
        check(riders.All(u => sim.Get(u.Id) == null) && sim.IsVisible(0, site), "embarked troops disappear from the battlefield and the carrier retains vision");
        sim.DetonateWarhead(new(1, site, site + Vector2.Right * 6.9f, 0, 8, true, true));
        check(riders.All(u => u.Hp == u.MaxHp) && carrier.Hp < carrier.MaxHp && carrier.Alive, "cargo avoids surface damage while its carrier remains exposed");

        for (int x = 0; x < sim.Width; x++)
            for (int y = 0; y < sim.Height; y++) sim.Rocks.Add(new(x, y));
        int revision = carrier.Revision;
        check(!sim.UnloadTransport(carrier, out _) && carrier.Passengers.Count == 4 && carrier.Revision == revision,
            "an entirely blocked drop keeps cargo and revision");
        var landing = Simulation.Cell(site + Vector2.Left);
        sim.Rocks.Remove(landing);
        check(sim.UnloadTransport(carrier, out _) && carrier.Passengers.Count == 3, "one available landing cell releases just one passenger");
        check(!sim.UnloadTransport(carrier, out _) && carrier.Passengers.Count == 3, "a returned passenger prevents a second landing in its occupied cell");
        sim.Rocks.Clear();
        check(sim.UnloadTransport(carrier, out _) && carrier.Passengers.Count == 0 && riders.All(u => sim.Get(u.Id) == u)
            && riders.Select(u => u.Position).Distinct().Count() == 4, "retry returns every original passenger to a distinct landing position");
        check(sim.LoadTransport(0, carrier, riders, out _) && carrier.Passengers.Count == 4, "the same troops can reboard");
        sim.ApplyDamage(carrier, carrier.MaxHp + 1, 1);
        check(!carrier.Alive && carrier.Passengers.Count == 0 && riders.All(u => sim.Get(u.Id) == null), "destroying a loaded carrier removes its passengers with it");
    }

    private static void VerifyProcurement(Action<bool, string> check)
    {
        var sim = PowerTestWorld.Create();
        sim.Time = 301;
        sim.ComputerEnabled = true;
        foreach (Kind kind in new[] { Kind.Refinery, Kind.Factory, Kind.Barracks, Kind.DroneBay, Kind.Harvester, Kind.Harvester })
            sim.Spawn(1, kind, new(17, 10));
        sim.Spawn(0, Kind.Refinery, new(15, 11));
        sim.Spawn(0, Kind.Tank, new(14, 12));
        // Give the bay its scout complement so the first production slot is free for a strike role.
        sim.Spawn(1, Kind.Wisp, new(18, 9));
        sim.Spawn(1, Kind.Wisp, new(18, 10));
        sim.RefreshVision();
        for (int turn = 0; turn < 4 && sim.CountWithQueues(1, Kind.Skyhammer) + sim.CountWithQueues(1, Kind.Marauder) == 0; turn++)
        {
            sim.RunComputerDirectorForTest();
            sim.Time += 10;
        }
        check(sim.CountWithQueues(1, Kind.Skyhammer) + sim.CountWithQueues(1, Kind.Marauder) > 0,
            "the computer procures strike aircraft when industry, harvesters, credits and visible targets support them");
        check(sim.Base(0).Alive && sim.Base(1).Alive && !sim.Finished, "procurement keeps both command cores active");
    }
}
