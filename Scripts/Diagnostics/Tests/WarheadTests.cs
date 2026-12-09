// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// WarheadTests.cs — 跟踪弹头从充能、拦截与命中到辐射消散。
// 学习顺序：MissileDefense → Siege → Warhead。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

public static class WarheadTests
{
    public static void Run(Action<bool, string> check)
    {
        var world = PowerTestWorld.Create();
        var silo = PowerTestWorld.CheckCharge(check, world, Kind.MissileSilo, Simulation.NukeChargeSeconds,
            world.TickNukeChargeForTest, world.NukeCharge, world.NukeReady);
        check(Simulation.NukeChargeSeconds > Simulation.StormChargeSeconds, "a silo has a longer charge cycle than the conduit");
        var site = new Vector2(10, 10);
        var center = PowerTestWorld.Add(world, 1, Kind.Infantry, site);
        var overhead = PowerTestWorld.Add(world, 1, Kind.Wisp, site);
        var scout = PowerTestWorld.Add(world, 0, Kind.Wisp, site + Vector2.Up);
        var friendly = PowerTestWorld.Add(world, 0, Kind.Tank, site + Vector2.Down);
        var ground = PowerTestWorld.Add(world, 1, Kind.Tank, site + Vector2.Right * 6);
        var aircraft = PowerTestWorld.Add(world, 1, Kind.Kestrel, ground.Position);
        var beyond = PowerTestWorld.Add(world, 0, Kind.Harvester, site + Vector2.Right * 8);
        var replay = PowerTestWorld.Copy(world);
        world.Recording = true;
        check(!world.CastWarhead(0, new(-1, -1), out _) && world.NukeReady(0), "silo rejects an invalid site without expending its charge");
        check(world.CastWarhead(0, site, out _) && !world.NukeReady(0), "launch consumes a ready charge");
        var missile = world.Shells.Single();
        check(missile.Warhead && missile.CruiseMissile && missile.From == silo.Position && missile.To == site,
            "launch creates an interceptable shell on the route from silo to marked cell");
        check(missile.Impact - missile.Fired == 8 && world.Radiation.Count == 0, "an eight-second flight precedes any fallout");
        ReplayRunner.ApplyEntry(replay, world.Replay.Single());
        check(replay.Shells.Single() == missile && replay.NukeCharge(0) == 0, "replay input launches the same timed shell");
        var defense = PowerTestWorld.Copy(world);
        check(defense.Shells.Single() == missile && defense.NukeCharge(0) == world.NukeCharge(0), "disk state preserves the in-flight missile and spent charge");
        var shield = PowerTestWorld.Add(defense, 1, Kind.Aegis, missile.From + Vector2.Down);
        shield.Cooldown = 0;
        defense.Tick(1f / 30);
        check(defense.Interceptions.Any(hit => hit.Missile == missile) && !defense.Shells.Contains(missile),
            "powered missile defense removes the live shell with an interception event");
        defense.Time = missile.Impact;
        defense.Tick(1f / 30);
        check(defense.Radiation.Count == 0 && defense.Blasts.Count == 0 && defense.Get(center.Id)!.Hp == center.Hp,
            "an intercepted missile cannot detonate at its former impact time");

        world.Time = missile.Impact - .1f;
        world.Tick(1f / 30);
        check(world.Shells.Contains(missile) && center.Alive && world.Blasts.Count == 0, "ground zero survives until impact");
        world.Time = missile.Impact;
        world.Tick(1f / 30);
        check(!world.Shells.Contains(missile) && world.Blasts.Any(b => b.Nuclear && b.Center == site), "impact removes the shell and publishes a nuclear blast");
        check(!center.Alive && !overhead.Alive && !friendly.Alive, "ground zero destroys both layers and nearby friendly armor");
        float groundLoss = ground.MaxHp - ground.Hp;
        check(ground.Alive && groundLoss > 0 && beyond.Hp == beyond.MaxHp, "edge damage falls below center damage and stops outside the radius");
        check(Math.Abs((aircraft.MaxHp - aircraft.Hp) - groundLoss * Simulation.NukeAirFactor) < .05f,
            "air damage scales against a ground unit at the same blast distance");
        var fallout = world.Radiation.Single();
        var lateArrival = PowerTestWorld.Add(world, 1, Kind.Tank, site);
        world.Time = fallout.NextTick;
        world.Tick(1f / 30);
        check(lateArrival.Hp < lateArrival.MaxHp && fallout.Center == site, "survivors entering the fallout zone after impact take radiation damage");
        world.Time = fallout.Until + 1;
        world.Tick(1f / 30);
        check(world.Radiation.Count == 0, "expired radiation leaves the map");

        var ai = PowerTestWorld.Create(Faction.Veil);
        PowerTestWorld.Add(ai, 1, Kind.MissileSilo, new(14, 10));
        ai.TickNukeChargeForTest(Simulation.NukeChargeSeconds);
        PowerTestWorld.Add(ai, 0, Kind.Barracks, new(13, 12));
        PowerTestWorld.Add(ai, 0, Kind.Tank, new(13, 13));
        PowerTestWorld.Add(ai, 0, Kind.Tank, new(14, 12));
        ai.TickComputerWarheadForTest();
        check(ai.Shells.Count == 0, "computer holds the missile immediately after charging");
        ai.Time += 6;
        var chosen = ai.ComputerWarheadTarget(1);
        var unrestricted = PowerTestWorld.Copy(ai);
        unrestricted.Teams[1].Faction = Faction.Legacy;
        unrestricted.TickComputerWarheadForTest();
        check(unrestricted.ComputerWarheadTarget(1).HasValue && unrestricted.Shells.Count == 0,
            "legacy target scoring does not authorize the director to launch a Veil warhead");
        ai.TickComputerWarheadForTest();
        check(chosen.HasValue && ai.Shells.Any(shell => shell.Warhead && shell.To == chosen), "the computer launches against its identified visible cluster");
    }
}
