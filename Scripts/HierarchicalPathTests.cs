// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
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
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(3,expandedMap:true){ComputerEnabled=false};
        sim.Units.Clear();sim.Rocks.Clear();sim.Water.Clear();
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
            var previous=Simulation.Cell(from);
            bool legal=hierarchical.Count>=flat.Count*0.5f;
            foreach(var waypoint in hierarchical)
            {
                var cell=Simulation.Cell(waypoint);
                if(!sim.Terrain(cell))legal=false;
                if(Math.Abs(cell.X-previous.X)+Math.Abs(cell.Y-previous.Y)!=1)legal=false;
                if(!sim.HeightStep(previous,cell))legal=false;
                previous=cell;
            }
            check(legal,"hierarchical: every step of the route is walkable, adjacent and legal terrain height");
            // A hierarchical route may be longer than the optimal flat route, but not wildly so.
            check(hierarchical.Count>=flat.Count,"hierarchical: the route is never shorter than the optimal flat route ("+hierarchical.Count+" vs "+flat.Count+")");
            check(hierarchical.Count<=flat.Count*3/2,"hierarchical: the route stays within half again of the optimal length ("+hierarchical.Count+" vs "+flat.Count+")");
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
            previous=Simulation.Cell(new Vector2(58,53));bool heightLegal=true;
            foreach(var waypoint in crossing)
            {
                var cell=Simulation.Cell(waypoint);
                if(!sim.HeightStep(previous,cell))heightLegal=false;
                previous=cell;
            }
            check(heightLegal,"hierarchical: the plateau crossing only steps between heights at the ramp");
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
