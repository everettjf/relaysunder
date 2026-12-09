// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// PlateauAuthoringTests.cs — 从两方出生点独立遍历每幅高地地图的坡道与资源。
// 学习顺序：Maps.Mesa Shelf → Simulation.ApplyMapElevation。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public static class PlateauAuthoringTests
{
    public static void Run(Action<bool, string> check)
    {
        int count = 0;
        for (int i = 0; i < Maps.All.Length; i++)
        {
            if (Maps.All[i].Plateaus is not { Length: > 0 }) continue;
            count++;
            VerifyMap(i, (ok, detail) => check(ok, $"{Maps.All[i].Name}: {detail}"));
        }
        check(count > 0, "shipped maps include elevated terrain");
    }

    private static void VerifyMap(int index, Action<bool, string> check)
    {
        var map = Maps.All[index];
        var sim = new Simulation(mapIndex: index);
        var steps = new[] { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down };
        var raised = new List<Vector2I>();
        for (int x = 0; x < sim.Width; x++)
            for (int y = 0; y < sim.Height; y++)
                if (sim.ElevationAt(new(x, y)) > 0) raised.Add(new(x, y));
        check(sim.Width == map.Width && sim.Height == map.Height, "battlefield dimensions match the authored layout");
        check(raised.Count > 0 && raised.All(sim.Terrain), "every raised tile belongs to traversable land");
        if (map.Name == "Mesa Shelf")
        {
            check(raised.Any(cell => sim.ElevationAt(cell) == 2), "the mesa has a distinct upper level");
            check(raised.All(cell => sim.ElevationAt(cell) == sim.ElevationAt(new(sim.Width - 1 - cell.X, cell.Y))),
                "shelf heights mirror across the battlefield");
        }
        check(map.Ramps is { Length: > 0 } && map.Ramps.All(cell => sim.IsRamp(cell) && sim.ElevationAt(cell) > 0
            && steps.Any(step => sim.ElevationAt(cell + step) != sim.ElevationAt(cell))), "authored ramps sit on raised height boundaries");
        check(sim.Ores.Select(o => o.Position).SequenceEqual(map.Ore), "all authored deposits become active ore fields in map order");

        if (map.Name == "Mire Delta")
        {
            var tiles = (map.Wetlands ?? Array.Empty<Vector2I>()).ToHashSet();
            check(tiles.Count > 0 && tiles.All(cell => sim.Terrain(cell) && !sim.SeaWalkable(cell)), "shallow pools remain walkable land");
            check(tiles.All(cell => tiles.Contains(new(sim.Width - 1 - cell.X, cell.Y))), "both starts receive mirrored wetland tiles");
        }

        HashSet<Vector2I> Flood(Vector2 start)
        {
            var seen = new HashSet<Vector2I> { Simulation.Cell(start) };
            var queue = new Queue<Vector2I>(seen);
            while (queue.TryDequeue(out var cell))
            {
                foreach (var step in steps)
                {
                    var next = cell + step;
                    if (sim.Terrain(next) && sim.HeightStep(cell, next) && seen.Add(next)) queue.Enqueue(next);
                }
            }
            return seen;
        }
        foreach (int team in new[] { 0, 1 })
        {
            var seen = Flood(sim.Base(team).Position);
            check(seen.Contains(Simulation.Cell(sim.Base(1 - team).Position)), $"team {team} can traverse the authored terrain to the opposing start");
            check(seen.Contains(Simulation.Cell(sim.RelayPosition)), $"team {team} can reach the central relay");
            check(map.Ore.All(position => seen.Contains(Simulation.Cell(position))), $"team {team} has a terrain route to every deposit");
            check(raised.All(seen.Contains), $"team {team} can reach every high cell via a legal staircase");
        }
        var saved = Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(sim.Elevation.SequenceEqual(saved.Elevation) && sim.RampCell.SequenceEqual(saved.RampCell),
            "restoring a battlefield recreates its complete height and ramp layers");
    }
}
