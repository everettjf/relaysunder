// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// PlateauTests.cs — 检查高度差在移动、寻路和视野边界上的作用。
// 学习顺序：Maps → Simulation.HeightStep → Vision。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

public static class PlateauTests
{
    public static void Run(Action<bool, string> check)
    {
        var world = new Simulation(expandedMap: false) { EightWayRoutes = false };
        world.MutableUnits.Clear();
        world.Rocks.Clear();
        world.Water.Clear();
        var foot = new Vector2I(11, 7);
        var top = foot + Vector2I.Right;
        var unit = world.Spawn(0, Kind.Infantry, foot);
        check(world.HeightStep(foot, top), "level ground permits the neighbouring step");
        for (int y = 0; y < world.Height; y++)
            for (int x = top.X; x < world.Width; x++)
                world.SetElevation(new(x, y), 2);
        check(!world.HeightStep(foot, top) && !world.HeightStep(top, foot), "a two-level cliff rejects ascent and descent");
        check(!world.CanMoveTo(unit, top), "direct displacement cannot push a soldier over a cliff");
        check(world.FindPath(foot, top).Count == 0, "a solid height barrier disconnects the route");
        var lower = new Vector2I(11, 12);
        var upper = lower + Vector2I.Right;
        world.SetElevation(lower, 1);
        check(!world.HeightStep(lower, upper), "one level of difference still requires a staircase");
        world.SetElevation(lower, 1, true);
        check(world.HeightStep(lower, upper) && world.HeightStep(upper, lower), "either endpoint can supply the ramp");
        var route = world.FindPath(foot, top);
        check(route.Contains((Vector2)lower) && route.Contains((Vector2)upper) && route[^1] == (Vector2)top,
            "the path climbs at the only staircase and reaches the requested top cell");
        world.SetElevation(lower, 3, true);
        check(!world.HeightStep(lower, lower + Vector2I.Left), "a ramp cannot span three levels");
        world.SetElevation(new(-1, -1), 2, true);
        check(world.ElevationAt(new(-1, -1)) == 0 && !world.IsRamp(new(-1, -1)), "off-map elevation edits leave the margin empty");

        var restored = Simulation.Restore(world.Snapshot());
        check(restored.ElevationAt(top) == 0 && !restored.IsRamp(lower),
            "test-only terrain edits are discarded when the map is rebuilt");
        var map = Maps.All[0] with { Plateaus = [new(1, 1, 3, 2, 2), new(1, 3, 1, 1, 1)], Ramps = [new(1, 3)] };
        restored.ApplyMapElevation(map);
        check(restored.ElevationAt(new(3, 2)) == 2 && !restored.HeightStep(new(3, 3), new(3, 2))
            && restored.HeightStep(new(1, 3), new(1, 2)), "authored rectangles and ramp cells install a usable stair and a cliff");

        unit.Position = new(4, 5);
        var rim = unit.Position + Vector2.Right * 6;
        world.RefreshVision();
        check(!world.IsVisible(0, rim), "plain infantry cannot see the sixth tile");
        world.SetElevation(Simulation.Cell(unit.Position), 2);
        world.RefreshVision();
        check(world.IsVisible(0, rim) && !world.IsVisible(0, rim + Vector2.Right), "the H2 ledge extends vision by exactly one tile");
        world.SetElevation(Simulation.Cell(unit.Position), 3);
        world.RefreshVision();
        check(world.IsVisible(0, rim + Vector2.Right), "the H3 ledge includes the outer seventh tile");
    }
}
