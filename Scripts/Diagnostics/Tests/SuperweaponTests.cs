// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SuperweaponTests.cs — 通过实际施放、反制与回放检查风暴，提供独立的充能夹具。
// 学习顺序：Content → Simulation 的超武入口 → ReplayRunner。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

// Keep a core for both owners so a fixed-step update cannot accidentally finish the match.
internal static class PowerTestWorld
{
    public static Simulation Create(Faction opponent = Faction.Legacy)
    {
        var sim = new Simulation(enemyFaction: opponent, expandedMap: false) { ComputerEnabled = false };
        sim.Rocks.Clear();
        sim.MutableUnits.RemoveAll(u => u.Kind != Kind.Base);
        foreach (int team in new[] { 0, 1 })
        {
            sim.Teams[team].Credits = 9000;
            for (int n = 0; n < 6; n++) sim.Spawn(team, Kind.PowerPlant, new(1 + team * 20, 1 + n));
            sim.Base(team).Cooldown = 999;
        }
        return sim;
    }

    public static Unit Add(Simulation sim, int owner, Kind kind, Vector2 position)
    {
        var unit = sim.Spawn(owner, kind, position);
        unit.Cooldown = 999;
        sim.RefreshVision();
        return unit;
    }

    // Each weapon supplies its own timer and lookup. Replace the physical structure between
    // readings so charge cannot accidentally follow the owning team to a new building.
    public static Unit CheckCharge(Action<bool, string> check, Simulation sim, Kind kind, float duration,
        Action<float> advance, Func<int, float> charge, Func<int, bool> ready)
    {
        var definition = Content.Get(kind);
        check(definition.Prereq == Kind.Factory && Content.Buildings.Contains(kind) && definition.Power < 0,
            $"{kind} is a factory-gated power consumer in the build catalog");
        var site = new Vector2(5, 8);
        var first = Add(sim, 0, kind, site);
        advance(10);
        check(charge(0) == 10 && !ready(0), $"{kind} accumulates elapsed powered seconds before becoming available");
        var generators = sim.Units.Where(u => u.Team == 0 && Content.Get(u.Kind).Power > 0).ToArray();
        foreach (var generator in generators) generator.DisabledUntil = sim.Time + 30;
        advance(7);
        check(charge(0) == 10 && !ready(0), $"{kind} retains charge during a blackout");
        foreach (var generator in generators) generator.DisabledUntil = 0;
        first.Hp = 0;
        advance(1);
        check(charge(0) == 0 && !ready(0), $"{kind} loses stored charge when its owner building dies");
        var replacement = Add(sim, 0, kind, site);
        advance(duration - 1);
        check(!ready(0) && charge(0) == duration - 1, $"{kind} replacement starts its own timer");
        advance(3);
        check(ready(0) && charge(0) == duration, $"{kind} saturates at its charge duration");
        foreach (var generator in generators) generator.DisabledUntil = sim.Time + 30;
        advance(1);
        check(!ready(0) && charge(0) == duration, $"{kind} cannot discharge a full battery during a power outage");
        foreach (var generator in generators) generator.DisabledUntil = 0;
        return replacement;
    }

    public static Simulation Copy(Simulation world) => Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
}

public static class SuperweaponTests
{
    public static void Run(Action<bool, string> check)
    {
        var sim = PowerTestWorld.Create();
        check(sim.BuildRequirement(0, Kind.StormConduit).Contains("factory"), "storm factory prerequisite blocks construction");
        var factory = PowerTestWorld.Add(sim, 0, Kind.Factory, new(2, 13));
        factory.Construction = 3;
        check(sim.BuildRequirement(0, Kind.StormConduit).Length > 0, "unfinished factory cannot unlock a conduit");
        factory.Construction = 0;
        check(sim.BuildRequirement(0, Kind.StormConduit) == "", "completed factory unlocks the charged structure");
        var conduit = PowerTestWorld.CheckCharge(check, sim, Kind.StormConduit, Simulation.StormChargeSeconds,
            sim.TickStormChargeForTest, sim.StormCharge, sim.StormReady);
        var mark = new Vector2(10, 10);
        var unit = PowerTestWorld.Add(sim, 1, Kind.Infantry, mark);
        var tank = PowerTestWorld.Add(sim, 1, Kind.Tank, mark + Vector2.Down);
        var building = PowerTestWorld.Add(sim, 1, Kind.Factory, mark + Vector2.Right);
        var generator = PowerTestWorld.Add(sim, 1, Kind.PowerPlant, mark + Vector2.Right * 2);
        var air = PowerTestWorld.Add(sim, 1, Kind.Hornet, mark + Vector2.Left);
        var ally = PowerTestWorld.Add(sim, 0, Kind.Harvester, mark + Vector2.Up);
        var outside = PowerTestWorld.Add(sim, 1, Kind.Tank, mark + Vector2.Right * 8);
        check(!sim.CastStorm(0, new(-1, 2), out _) && sim.StormReady(0), "off-map storm request preserves charge");
        var playback = PowerTestWorld.Copy(sim);
        sim.Recording = true;
        check(sim.CastStorm(0, mark, out _) && !sim.StormReady(0) && !sim.CastStorm(0, mark, out _),
            "a single valid storm spends the charge exactly once");
        var warning = sim.Storms.Single();
        check(warning.Target == mark && warning.Activates > sim.Time && warning.Caster == conduit.Id, "storm warning identifies its live caster, site and future activation");
        ReplayRunner.ApplyEntry(playback, sim.Replay.Single());
        check(playback.Storms.Single() == warning && playback.StormCharge(0) == sim.StormCharge(0), "the recorded storm reproduces the warning and charge state");
        var copy = PowerTestWorld.Copy(sim);
        check(copy.Storms.Single() == warning && copy.StormCharge(0) == sim.StormCharge(0), "the pending strike and its charge survive disk encoding");
        copy.Get(conduit.Id)!.Hp = 0;
        copy.Time = warning.Activates;
        copy.Tick(1f / 30);
        check(copy.Storms.Count == 0 && copy.Get(building.Id)!.Hp == building.Hp, "loss of the caster cancels the pending damage");
        sim.Tick(1f / 30);
        check(building.Hp == building.MaxHp && unit.Hp == unit.MaxHp, "the warning interval leaves targets unharmed");
        sim.Time = warning.Activates;
        sim.Tick(1f / 30);
        check(generator.Hp < generator.MaxHp && generator.DisabledUntil > sim.Time, "storm pulse damages and disables an enemy generator");
        check(building.Hp < building.MaxHp && building.DisabledUntil <= sim.Time && tank.DisabledUntil <= sim.Time,
            "industrial buildings and vehicles receive storm damage without a generator blackout");
        check(unit.Hp < unit.MaxHp && tank.Hp < tank.MaxHp, "the first pulse hits infantry and armor");
        check(air.Hp == air.MaxHp && ally.Hp == ally.MaxHp && outside.Hp == outside.MaxHp, "the same pulse spares aircraft, friendlies and distant units");
        for (int i = 0; i < 240; i++) sim.Tick(1f / 30);
        check(sim.Storms.Count == 0, "a storm clears after its final pulse");

        var ai = PowerTestWorld.Create(Faction.Bastion);
        PowerTestWorld.Add(ai, 1, Kind.StormConduit, new(16, 8));
        ai.TickStormChargeForTest(Simulation.StormChargeSeconds);
        PowerTestWorld.Add(ai, 0, Kind.Barracks, new(14, 9));
        PowerTestWorld.Add(ai, 0, Kind.Tank, new(13, 9));
        PowerTestWorld.Add(ai, 0, Kind.Tank, new(13, 10));
        // A visible isolated unit must not divert the strike from the stronger cluster.
        PowerTestWorld.Add(ai, 1, Kind.Wisp, new(5, 18));
        PowerTestWorld.Add(ai, 0, Kind.Tank, new(4, 18));
        ai.TickComputerStormForTest();
        check(ai.Storms.Count == 0, "the director observes the delay after charging");
        ai.Time += 6;
        var selected = ai.ComputerStormTarget(1);
        check(selected.HasValue && selected.Value.DistanceTo(new(14, 9)) < 4, "the director marks the visible surface cluster");
        var unrestricted = PowerTestWorld.Copy(ai);
        unrestricted.Teams[1].Faction = Faction.Legacy;
        unrestricted.TickComputerStormForTest();
        check(unrestricted.ComputerStormTarget(1).HasValue && unrestricted.Storms.Count == 0,
            "a legacy commander can evaluate the cluster but does not automate a Bastion power");
        ai.TickComputerStormForTest();
        check(ai.Storms.Count == 1 && ai.Storms[0].Target == selected, "the director casts at its selected cluster");
    }
}
