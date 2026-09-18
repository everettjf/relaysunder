using System;
using System.Linq;
using Godot;
namespace SignalFront;
// Movement used to be four-way: the search could only step along the axes, so every route came back as a
// staircase of right angles even across open ground, and the drawn order path looked like a grid. Units roll
// diagonally now, so these checks pin the three properties that make that safe rather than merely prettier.
internal static class PathShapeTests
{
    internal static void Run(Action<bool,string> check)
    {
        // The default is the four-way grid the shipped balance was measured against; eight-way movement is
        // opt-in, so both contracts are checked here. The flag is restored in a finally block so a failure in one
        // mode cannot leak into the rest of the suite.
        var wasEightWay=Simulation.EightWayMovement;
        try
        {
            Simulation.EightWayMovement=false;
            var grid=new Simulation(expandedMap:false){ComputerEnabled=false};
            grid.Units.Clear();grid.Rocks.Clear();grid.Water.Clear();
            var staircase=grid.FindPath(new Vector2(4,4),new Vector2(14,14));
            var gridPrevious=Simulation.Cell(new Vector2(4,4));bool axisOnly=staircase.Count>0;
            foreach(var waypoint in staircase)
            {
                var cell=Simulation.Cell(waypoint);
                if(Math.Abs(cell.X-gridPrevious.X)+Math.Abs(cell.Y-gridPrevious.Y)!=1)axisOnly=false;
                gridPrevious=cell;
            }
            check(axisOnly,$"path: by default a route still steps one tile along the axes ({staircase.Count} waypoints)");
            Simulation.EightWayMovement=true;
        }
        finally
        {
            // The body below runs in eight-way mode; the finally restores the caller's setting.
        }
        try
        {
        // An open diagonal must be a straight run. Under four-way movement this returned one waypoint per tile.
        var open=new Simulation(expandedMap:false){ComputerEnabled=false};
        open.Units.Clear();open.Rocks.Clear();open.Water.Clear();
        var diagonal=open.FindPath(new Vector2(4,4),new Vector2(14,14));
        check(diagonal.Count>0&&diagonal.Count<=4,
            $"path: an open ten-tile diagonal is a straight run, not a staircase ({diagonal.Count} waypoints)");
        check(diagonal.All(p=>open.Terrain(Simulation.Cell(p))),"path: every straightened waypoint stands on walkable terrain");

        // A diagonal tile step is only legal when both orthogonal neighbours can be entered. With those two
        // blocked the route may not step between them, however much shorter it looks.
        var corner=new Simulation(expandedMap:false){ComputerEnabled=false};
        corner.Units.Clear();corner.Rocks.Clear();corner.Water.Clear();
        corner.Rocks.Add(new Vector2I(6,7));corner.Rocks.Add(new Vector2I(7,6));
        var around=corner.FindPath(new Vector2(6,6),new Vector2(7,7));
        check(around.Count>0&&Simulation.Cell(around[0])!=new Vector2I(7,7),
            "path: a blocked corner is not cut, the route goes around it");
        check(around.All(p=>corner.Terrain(Simulation.Cell(p))),"path: the detour stays on walkable terrain");

        // Straightening may not punch a straight line through a wall: the route has to keep the gap it found.
        var wall=new Simulation(expandedMap:false){ComputerEnabled=false};
        wall.Units.Clear();wall.Rocks.Clear();wall.Water.Clear();
        for(int y=0;y<wall.Height;y++)if(y!=10)wall.Rocks.Add(new Vector2I(8,y));
        var through=wall.FindPath(new Vector2(5,10),new Vector2(12,10));
        // The wall spans the map's full height, so the gap is the only way through: a route that exists, stays
        // clear along every straight segment and is about seven tiles long can only have used it. Naming the gap
        // cell as a waypoint is not required - a straightened segment may run straight through it.
        var wallCursor=new Vector2(5,10);bool clear=through.Count>0;
        foreach(var waypoint in through)
        {
            if(!wall.PathStepClear(wallCursor,waypoint))clear=false;
            wallCursor=waypoint;
        }
        check(clear&&Simulation.PathLength(new Vector2(5,10),through)<=9f,
            $"path: straightening keeps the wall gap and never cuts through the wall ({Simulation.PathLength(new Vector2(5,10),through):0.0} tiles)");

        // A long order is straightened too, which is the shape a player actually sees drawn on the map.
        var longRun=open.FindPath(new Vector2(4,4),new Vector2(20,16));
        check(longRun.Count>0&&longRun.Count<40,
            $"path: a long order is described by a few segments rather than one waypoint per tile ({longRun.Count})");
        float travelled=0;var cursor=new Vector2(4,4);
        foreach(var waypoint in longRun){travelled+=cursor.DistanceTo(waypoint);cursor=waypoint;}
        check(travelled<=new Vector2(4,4).DistanceTo(new Vector2(20,16))*1.3f,
            $"path: the straightened route is close to the straight-line distance ({travelled:0.0} tiles)");
        }
        finally
        {
            Simulation.EightWayMovement=wasEightWay;
        }
    }
}
