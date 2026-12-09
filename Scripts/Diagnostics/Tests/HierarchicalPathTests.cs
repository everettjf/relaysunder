// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// HierarchicalPathTests.cs — 用独立的邻格检查验证分层路线、阻挡失效和回退。
// 学习顺序：SimulationPathfinding → HierarchicalPath。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public static class HierarchicalPathTests
{
    public static void Run(Action<bool, string> check)
    {
        var map = new Simulation(mapIndex: Array.FindIndex(Maps.All, m => m.Name == "Mesa Shelf")) { EightWayRoutes = false };
        map.MutableUnits.Clear();
        map.Rocks.Clear();
        Array.Clear(map.Elevation);
        Array.Clear(map.RampCell);
        var start = new Vector2(3, 9);
        var finish = new Vector2(63, 9);
        bool Legal(List<Vector2> points)
        {
            var previous = Simulation.Cell(start);
            foreach (var point in points)
            {
                var cell = Simulation.Cell(point);
                if ((cell - previous).LengthSquared() != 1 || !map.Walkable(cell) || !map.HeightStep(previous, cell)) return false;
                previous = cell;
            }
            return points.Count > 0 && points[^1] == finish;
        }
        // Use the flat route only as a length oracle. Cell adjacency and legal height transitions
        // above are checked independently of either search algorithm's path validator.
        var reference = map.FindPath(start, finish);
        var route = map.FindPathHierarchical(start, finish, out bool used);
        check(used && map.HpaSearches > 0 && map.HpaAbstractExpansions > 0, "long cross-cluster request uses the abstract graph");
        check(Legal(route), "stitched route is contiguous from the source through its last destination");
        check(route.Count >= reference.Count && route.Count <= reference.Count * 1.5, "hierarchy stays within the route quality bound");
        check(map.FindPathHierarchical(start, finish, out bool repeated).SequenceEqual(route) && repeated,
            "warm graph produces the same route as a cold graph");
        var barrier = new List<Unit>();
        for (int y = 0; y <= 15; y++)
            barrier.Add(map.Spawn(1, Kind.Wall, new(32, y)));
        var around = map.FindPathHierarchical(start, finish, out _);
        check(Legal(around) && around.Any(p => p.Y > 15), "building changes invalidate cached crossings and force a detour");
        foreach (var unit in barrier) unit.Hp = 0;
        for (int y = 0; y < map.Height; y++) map.SetElevation(new(32, y), 1, y == 25);
        var climb = map.FindPathHierarchical(start, finish, out _);
        check(Legal(climb) && climb.Contains(new Vector2(32, 25)), "height changes permit a crossing only on the configured ramp");

        bool before = Simulation.HierarchicalPaths;
        try
        {
            Simulation.HierarchicalPaths = true;
            long searches = map.HpaSearches;
            var shortHop = map.FindPathSmart(start, start + Vector2.Right * 2);
            check(shortHop.SequenceEqual(map.FindPath(start, start + Vector2.Right * 2)) && map.HpaSearches == searches,
                "short destinations keep the flat search");
            var forbidden = new Vector2I(17, 9);
            var excluded = map.FindPathSmart(start, finish, excluded: forbidden);
            check(map.HpaSearches == searches && Legal(excluded) && !excluded.Contains((Vector2)forbidden), "explicit exclusion keeps the flat search and avoids the forbidden cell");
        }
        finally { Simulation.HierarchicalPaths = before; }
    }
}
