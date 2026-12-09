// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// PathBurstTests.cs — 验证成组寻路的每步预算、排队延迟、确定性与存档恢复。
// 学习顺序：SimulationPathfinding → SnapshotMapping。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

public static class PathBurstTests
{
    private static (Simulation World, Unit[] Column) Issue(int revision)
    {
        var world = new Simulation(mapIndex: Array.FindIndex(Maps.All, map => map.Name == "Mesa Shelf")) { ComputerEnabled = false, ParticipantRulesRevision = revision };
        world.MutableUnits.RemoveAll(u => !u.Building);
        world.Rocks.Clear();
        var units = Enumerable.Range(0, 52).Select(i => world.Spawn(0, Kind.Infantry, new(4 + i / 13, 5 + i % 13))).ToArray();
        world.ResetPathPlanning();
        foreach (var unit in units)
            world.Order(unit, "move", -1, new Vector2(38, unit.Position.Y), "column exercise", true);
        return (world, units);
    }

    public static void Run(Action<bool, string> check)
    {
        VerifyReplacementAndStop(check);
        var (old, column) = Issue(31);
        var (modern, _) = Issue(32);
        var (again, _) = Issue(32);
        check(!old.Rules.ScaledRepathBudget && modern.Rules.ScaledRepathBudget, "scaled path service starts at revision 32");
        int backlog = old.PendingRepaths;
        check(backlog == column.Length - Simulation.MaxRepathsPerTick && backlog == modern.PendingRepaths,
            "initial burst fills the immediate search budget equally in both revisions");
        check(column[0].Path.Count > 0 && !old.PathPending(column[0]) && old.PathPending(column[^1]),
            "queue membership distinguishes the served and deferred ends of the column");
        check(old.PathWaitSamples == 0 && old.PathWaitQuantile(1) == 0, "immediate path service records no wait");

        var state = old.Snapshot();
        var resumed = Simulation.Restore(state);
        check(resumed.PendingRepaths == backlog && resumed.PathPending(resumed.Get(column[^1].Id)!),
            "restoring pending requests retains order ownership");
        state.PathRequests = null;
        check(Simulation.Restore(state).PendingRepaths == 0, "an archived snapshot without path requests starts with an empty queue");
        var waiting = resumed.Get(column[^1].Id)!;
        Vector2 origin = waiting.Position;
        for (int i = 0; i < 30; i++) resumed.Tick(1f / 30);
        check(waiting.Position.DistanceTo(origin) > .1f, "a saved pending unit receives service and moves");

        int Drain(Simulation sim)
        {
            int ticks = 0;
            while (sim.PendingRepaths > 0 && ticks < 20)
            {
                int previous = sim.PendingRepaths;
                sim.Tick(1f / 30);
                if (ticks == 0) check(previous - sim.PendingRepaths == (sim.Rules.ScaledRepathBudget
                    ? Math.Min(Simulation.MaxScaledRepaths, Simulation.MaxRepathsPerTick + previous / Simulation.ScaledRepathStep)
                    : Simulation.MaxRepathsPerTick), "a full queue drains the revision-specific first-tick allowance");
                ticks++;
            }
            return ticks;
        }
        int oldTime = Drain(old);
        int newTime = Drain(modern);
        check(old.PendingRepaths == 0 && modern.PendingRepaths == 0 && newTime < oldTime, "scaling clears the same outstanding work in fewer steps");
        check(old.PathWaitSamples > 0 && old.PathWaitSamples <= old.RepathComputations && old.PathWaitMaxSeconds > 0,
            "only completed deferred paths contribute positive latency samples");
        check(Math.Abs(old.PathWaitQuantile(1) - old.PathWaitMaxSeconds) <= 1.0 / 30 + 1e-5,
            "upper latency quantile lies within one histogram bucket of observed maximum");
        check(column.All(u => u.Path.Count > 0 || u.Position.DistanceTo(u.Goal) < 1), "after draining, every unit has a route or has arrived");
        check(Drain(again) == newTime && again.WorldHash() == modern.WorldHash(), "repeating the scaled burst reproduces its drain schedule and world");
    }

    private static void VerifyReplacementAndStop(Action<bool, string> check)
    {
        var (world, column) = Issue(31);
        var lead = column[0];
        var tail = column[^1];
        var redirected = new Vector2(22, 10);
        check(lead.Path.Count > 0 && world.PathPending(tail), "lead unit has an active route while the last unit awaits service");
        world.Order(lead, "move", -1, redirected, "change route", true);
        check(world.PathPending(lead) && lead.Path.Count == 0, "a queued redirection discards the active path to the superseded destination");
        world.Order(tail, "hold", -1, tail.Position, "stop column", true);
        check(!world.PathPending(tail) && tail.Path.Count == 0, "a stop cancels the pending route immediately");
        var saved = Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
        foreach (var copy in new[] { world, saved })
        {
            for (int step = 0; step < 12; step++) copy.Tick(1f / 30);
            var mover = copy.Get(lead.Id)!;
            var sentry = copy.Get(tail.Id)!;
            check(!copy.PathPending(mover) && mover.Goal == redirected && mover.Path.Count > 0 && mover.Path[^1] == redirected,
                "live and restored queues both install the replacement route");
            check(!copy.PathPending(sentry) && sentry.Action == "hold" && sentry.Path.Count == 0,
                "draining a live or restored queue cannot resurrect a stopped route");
        }

        var site = new Simulation(expandedMap: false) { ComputerEnabled = false };
        var guard = site.Spawn(0, Kind.Infantry, new(4, 11));
        site.Order(guard, "hold", -1, guard.Position, "keep position", true);
        guard.Position += Vector2.Down * 1.5f;
        var footprint = Enumerable.Range(0, site.Width)
            .SelectMany(x => Enumerable.Range(0, site.Height).Select(y => new Vector2(x, y)))
            .First(p => site.CanBuild(0, Kind.PowerPlant, p) == "");
        check(site.Build(0, Kind.PowerPlant, footprint, out _), "starting a real building refreshes paths after a sentry has been displaced");
        check(guard.Action == "hold" && guard.Path.Count == 0 && !site.PathPending(guard),
            "construction preserves an empty route on a displaced sentry");
    }
}
