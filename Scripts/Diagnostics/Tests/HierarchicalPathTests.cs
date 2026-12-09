// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// HierarchicalPathTests.cs — 回归验证：构建分层寻路图、簇入口与阻挡版本缓存。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// The hierarchical search is off by default because it measured slower on these open maps, but it stays in
// the build as a switchable alternative. These checks keep it honest: it has to return legal, sensible
// routes, respect buildings and terrain height, agree on reachability with the flat search, and be
// deterministic rather than rot silently until someone measures it again.
public static class HierarchicalPathTests
{
    /// <summary>回归验证：构建分层寻路图、簇入口与阻挡版本缓存；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(3,expandedMap:true){ComputerEnabled=false};
        sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();
        sim.Spawn(0,Kind.Base,new(4,4));sim.Spawn(1,Kind.Base,new(90,66));
        var walker=sim.Spawn(0,Kind.Tank,new(6,6));
        sim.RefreshVision();
        var from=walker.Position;var to=new Vector2(88,64);
        var flat=sim.FindPath(from,to);
        Simulation.HierarchicalPaths=true;
        try
        {
            var hierarchical=sim.FindPathHierarchical(from,to,out bool usedHierarchy);            check(usedHierarchy,"hierarchical: a long cross-map order is served hierarchically ("+hierarchical.Count+" waypoints)");
            check(hierarchical.Count>0&&hierarchical[^1].DistanceTo(to)<1.5f,
                "hierarchical: the route ends at the requested destination");
            // Quality is compared as travelled distance rather than as waypoint count. Straightening describes
            // the same corridor with fewer points - an open diagonal collapses to two - so counts would be
            // comparing two descriptions instead of two routes.
            float flatLength=Simulation.PathLength(from,flat),hierarchicalLength=Simulation.PathLength(from,hierarchical);
            var previous=from;
            bool legal=hierarchicalLength>=flatLength*0.5f;
            foreach(var waypoint in hierarchical)
            {
                if(!sim.Terrain(Simulation.Cell(waypoint)))legal=false;
                // The route is straightened, so consecutive waypoints are joined by a straight clear line rather
                // than by single-tile hops. That line still respects terrain, height and the corner rule, which
                // is what PathStepClear checks.
                if(!sim.PathStepClear(previous,waypoint))legal=false;
                previous=waypoint;
            }
            check(legal,"hierarchical: every segment of the route is walkable, corner-clear and legal terrain height");
            // A hierarchical route may be longer than the optimal flat route, but not wildly so.
            check(hierarchicalLength>=flatLength-1f,
                $"hierarchical: the route is never shorter than the optimal flat route ({hierarchicalLength:0.0} vs {flatLength:0.0} tiles)");
            check(hierarchicalLength<=flatLength*1.5f,
                $"hierarchical: the route stays within half again of the optimal length ({hierarchicalLength:0.0} vs {flatLength:0.0} tiles)");
            // Same query, same route.
            var again=sim.FindPathHierarchical(from,to,out _);
            check(again.Count==hierarchical.Count&&again.Zip(hierarchical,(a,b)=>a==b).All(same=>same),"hierarchical: the same query returns the same route");
            // Buildings are obstacles for the hierarchical search too: a wall of them changes the route.
            for(int x=40;x<=48;x++)sim.Spawn(1,Kind.Barracks,new Vector2(x,34));
            var blocked=sim.FindPathHierarchical(from,to,out _);
            check(blocked.Count>0,"hierarchical: a route still exists around a building wall");
            bool passesWall=blocked.Any(waypoint=>{var cell=Simulation.Cell(waypoint);return cell.Y==34&&cell.X>=40&&cell.X<=48;});
            check(!passesWall,"hierarchical: the route does not cross the building wall");
            // Height is enforced: a plateau blocks the direct line and the ramp is the way up.
            for(int x=60;x<=66;x++)for(int y=50;y<=56;y++)sim.SetElevation(new Vector2I(x,y),2);
            sim.SetElevation(new Vector2I(59,53),1,ramp:true);
            sim.SetElevation(new Vector2I(60,53),2,ramp:true);
            var crossing=sim.FindPathHierarchical(new Vector2(58,53),new Vector2(68,53),out _);
            check(crossing.Count>0,"hierarchical: a route across a plateau exists through its ramp");
            previous=new Vector2(58,53);bool heightLegal=true;
            foreach(var waypoint in crossing)
            {
                // Sampled along the whole segment: a straightened route may not step over the plateau edge
                // between two waypoints, and PathStepClear checks every cell the segment crosses.
                if(!sim.PathStepClear(previous,waypoint))heightLegal=false;
                previous=waypoint;
            }
            check(heightLegal,"hierarchical: the plateau crossing only changes height at the ramp");
            // Short hops stay with the flat search, and an exclusions caller keeps it too.
            var hop=sim.FindPathSmart(new Vector2(6,6),new Vector2(8,8));
            check(hop.Count>0&&hop.Count<=6,"hierarchical: a short hop is served by the flat search ("+hop.Count+" waypoints)");
            var excluded=sim.FindPathSmart(new Vector2(6,6),new Vector2(88,64),false,new Vector2I(6,6));
            check(sim.FindPath(new Vector2(6,6),new Vector2(88,64),false,new Vector2I(6,6)).Count==excluded.Count,
                "hierarchical: an explicit exclusion keeps using the flat search");
        }
        finally
        {
            Simulation.HierarchicalPaths=false;
        }
    }
}
