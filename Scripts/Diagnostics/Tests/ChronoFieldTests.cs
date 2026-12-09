// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ChronoFieldTests.cs — 检验位移选择、到达预警、防护范围与双方电脑的施放条件。
// 学习顺序：FactionTechnology → SuperweaponPowers → ApplyDamage。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

public static class ChronoFieldTests
{
    public static void Run(Action<bool, string> check)
    {
        var factions = new Simulation(playerFaction: Faction.Bastion, enemyFaction: Faction.Veil);
        foreach (var (side, allowed) in new[] { (0, new[] { Kind.StormConduit, Kind.FieldEmitter }), (1, new[] { Kind.MissileSilo, Kind.ChronoChamber }) })
        {
            factions.Teams[side].Credits = 8000;
            factions.Spawn(side, Kind.Factory, new(4 + side * 12, 4));
            foreach (Kind kind in allowed)
            {
                check(factions.BuildRequirement(side, kind) == "", $"{kind} is available to its faction after the factory");
                check(factions.BuildRequirement(1 - side, kind).Contains("technology only"), $"{kind} rejects the opposing faction before prerequisite checks");
            }
        }

        var sim = PowerTestWorld.Create();
        var chamber = PowerTestWorld.CheckCharge(check, sim, Kind.ChronoChamber, Simulation.ChronoChargeSeconds,
            sim.TickChronoFieldForTest, sim.ChronoCharge, sim.ChronoReady);
        var emitter = PowerTestWorld.CheckCharge(check, sim, Kind.FieldEmitter, Simulation.FieldChargeSeconds,
            sim.TickChronoFieldForTest, sim.FieldCharge, sim.FieldReady);
        check(Simulation.FieldChargeSeconds < Simulation.ChronoChargeSeconds && Simulation.ChronoChargeSeconds < Simulation.StormChargeSeconds,
            "dome, shift and storm have progressively longer charge times");
        var site = new Vector2(9, 13);
        var ground = Enumerable.Range(0, 8).Select(i => PowerTestWorld.Add(sim, 0, Kind.Infantry, new(8 + i, 6))).ToArray();
        var drone = PowerTestWorld.Add(sim, 0, Kind.Wisp, site);
        var invader = PowerTestWorld.Add(sim, 1, Kind.Infantry, site + Vector2.Right);
        var chosen = sim.ChronoMovers(0, site);
        var expected = ground.OrderBy(u => u.Position.DistanceSquaredTo(site)).ThenBy(u => u.Id).Take(6);
        check(chosen.Select(u => u.Id).SequenceEqual(expected.Select(u => u.Id)), "shift picks the nearest six friendly ground units in deterministic order");
        check(!chosen.Contains(drone) && !chosen.Contains(chamber) && !chosen.Contains(invader), "aircraft, structures and enemies stay behind");
        var arrivals = chosen.Select(u => u.Position).ToArray();
        var playback = PowerTestWorld.Copy(sim);
        sim.Recording = true;
        check(sim.CastChrono(0, site, out _) && !sim.ChronoReady(0), "chrono activation spends the chamber charge");
        check(sim.CastField(0, emitter.Position, out _) && !sim.FieldReady(0), "dome activation spends the emitter charge");
        var shift = sim.ChronoShifts.Single();
        var dome = sim.Fields.Single();
        check(shift.Target == site && shift.Activates > sim.Time && chosen.Select(u => u.Position).SequenceEqual(arrivals),
            "telegraph names the destination while travellers remain at their starting positions");
        check(dome.Center == emitter.Position && sim.Fielded(emitter), "a dome protects its emitter as soon as it is raised");
        foreach (var input in sim.Replay) ReplayRunner.ApplyEntry(playback, input);
        check(sim.Replay.Count == 2 && playback.ChronoShifts.SequenceEqual(sim.ChronoShifts) && playback.Fields.SequenceEqual(sim.Fields),
            "recorded shift and dome inputs reproduce both active effects");
        var copy = PowerTestWorld.Copy(sim);
        check(copy.ChronoShifts.Single() == shift && copy.Fields.Single() == dome, "both effects survive disk encoding while the shift is pending");
        copy.Get(chamber.Id)!.Hp = 0;
        copy.Time = shift.Activates;
        copy.Tick(1f / 30);
        check(copy.ChronoShifts.Count == 0 && copy.Get(chosen[0].Id)!.Position.DistanceTo(site) > 4,
            "losing the chamber cancels an announced shift");

        var originalAir = drone.Position;
        sim.Time = shift.Activates;
        sim.Tick(1f / 30);
        check(chosen.All(u => u.Position.DistanceTo(site) < 4) && chosen.Select(u => u.Position).Distinct().Count() == chosen.Length,
            "travellers land on distinct cells close to the mark");
        check(chosen.All(u => Math.Abs(u.LockUntil - sim.Time - 1.5f) < .01f) && drone.Position.DistanceTo(originalAir) < .1f,
            "travellers receive a 1.5 second arrival lock while aircraft remain in place");
        var covered = PowerTestWorld.Add(sim, 0, Kind.Tank, emitter.Position + Vector2.Right);
        var exposed = PowerTestWorld.Add(sim, 0, Kind.Tank, emitter.Position + Vector2.Right * 6);
        invader.Position = covered.Position;
        foreach (var unit in new[] { covered, emitter, invader, exposed }) sim.ApplyDamage(unit, 25);
        check(covered.Hp == covered.MaxHp && emitter.Hp == emitter.MaxHp, "friendly hulls and buildings in the dome absorb damage");
        check(invader.Hp < invader.MaxHp && exposed.Hp < exposed.MaxHp, "range and ownership both limit protection");
        sim.DetonateWarhead(new(1, site, covered.Position, sim.Time - 8, sim.Time, true, true));
        check(covered.Hp == covered.MaxHp && emitter.Alive, "a warhead cannot penetrate an active friendly dome");
        sim.Time = dome.Until + .1f;
        sim.Tick(1f / 30);
        sim.ApplyDamage(covered, 20);
        check(sim.Fields.Count == 0 && covered.Hp < covered.MaxHp, "expiry restores normal damage");

        var remote = PowerTestWorld.Create();
        var source = PowerTestWorld.Add(remote, 0, Kind.FieldEmitter, new(3, 6));
        var guard = PowerTestWorld.Add(remote, 0, Kind.Tank, new(11, 8));
        remote.TickChronoFieldForTest(Simulation.FieldChargeSeconds);
        check(remote.CastField(0, guard.Position, out _) && !remote.Fielded(source), "a distant dome leaves its own emitter exposed");
        remote.ApplyDamage(source, source.MaxHp + 1);
        remote.Tick(1f / 30);
        check(!source.Alive && !remote.Fielded(guard) && remote.Fields.Count == 0, "destroying an exposed emitter collapses its dome");

        var ai = PowerTestWorld.Create(Faction.Bastion);
        PowerTestWorld.Add(ai, 1, Kind.FieldEmitter, new(15, 6));
        PowerTestWorld.Add(ai, 1, Kind.ChronoChamber, new(16, 9));
        ai.TickChronoFieldForTest(Simulation.ChronoChargeSeconds);
        ai.Time += 7;
        check(ai.ComputerFieldTarget(1) == null && ai.ComputerChronoTarget(1) == null, "the computer preserves both powers without a threat or casualties");
        for (int n = 0; n < 3; n++)
        {
            var defender = PowerTestWorld.Add(ai, 1, Kind.Tank, new(15 + n, 12));
            defender.Hp = defender.MaxHp / 3;
            PowerTestWorld.Add(ai, 0, Kind.Tank, new(15 + n, 13));
            if (n == 1) check(ai.ComputerChronoTarget(1) == null, "two wounded units do not justify a retreat shift");
        }
        check(ai.ComputerChronoTarget(1).HasValue && ai.ComputerFieldTarget(1).HasValue, "a threatened and wounded cluster qualifies for both computer powers");
        ai.ComputerEnabled = true;
        ai.RunComputerDirectorForTest();
        check(ai.Fields.Any(f => f.Team == 1), "the computer raises a dome over its defenders");
    }
}
