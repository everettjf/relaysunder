// PathShapeTests.cs — 回归验证寻路形状的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// Movement used to be four-way: the search could only step along the axes, so every route came back as a
// staircase of right angles even across open ground, and the drawn order path looked like a grid. Units roll
// diagonally now, so these checks pin the three properties that make that safe rather than merely prettier.
internal static class PathShapeTests
{
    /// <summary>回归验证寻路形状的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        // Eight-way movement is the default and the grid is the opt-out, so both contracts are checked here. The
        // flag is restored in a finally block so a failure in one mode cannot leak into the rest of the suite.
        var wasEightWay=Simulation.EightWayMovement;
        try
        {
            Simulation.EightWayMovement=false;
            var grid=new Simulation(expandedMap:false){ComputerEnabled=false};
            grid.MutableUnits.Clear();grid.Rocks.Clear();grid.Water.Clear();
            var staircase=grid.FindPath(new Vector2(4,4),new Vector2(14,14));
            var gridPrevious=Simulation.Cell(new Vector2(4,4));bool axisOnly=staircase.Count>0;
            foreach(var waypoint in staircase)
            {
                var cell=Simulation.Cell(waypoint);
                if(Math.Abs(cell.X-gridPrevious.X)+Math.Abs(cell.Y-gridPrevious.Y)!=1)axisOnly=false;
                gridPrevious=cell;
            }
            check(axisOnly,$"path: with grid movement selected a route steps one tile along the axes ({staircase.Count} waypoints)");
            var changed=new Simulation(expandedMap:false){ComputerEnabled=false};
            changed.MutableUnits.RemoveAll(u=>!u.Building);changed.Rocks.Clear();changed.Water.Clear();
            var runner=changed.Spawn(0,Kind.Infantry,new(8,5));var destination=new Vector2(16,5);
            changed.Order(runner,"move",-1,destination,"Cross the street",true);
            check(runner.Path.Count>2,"path: dynamic building fixture starts with a real multi-node route");
            // Construction completes after planning, exactly as the walker reaches the preceding node.
            runner.Position=runner.Path[0];var obstruction=changed.Spawn(0,Kind.PowerPlant,runner.Path[1]);
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(changed.Snapshot())));
            for(int tick=0;tick<450;tick++){changed.Tick(1f/30);restored.Tick(1f/30);}
            check(runner.Position.DistanceTo(destination)<.2f,
                "path: a building on the next node triggers a detour instead of retaining the reached waypoint forever");
            check(changed.WorldHash()==restored.WorldHash(),"path: dynamic next-node obstruction detour survives save/load");
            check(obstruction.Hp==obstruction.MaxHp,"path: detouring around friendly construction never damages it");
            changed.Order(runner,"move",-1,obstruction.Position,"Approach the building",true);
            for(int tick=0;tick<450;tick++)changed.Tick(1f/30);
            check(runner.Action=="hold"&&runner.Position.DistanceTo(obstruction.Position)<1.3f,
                "path: a reached adjacent approach to an occupied goal still completes movement");
            var sealedRoute=new Simulation(expandedMap:false){ComputerEnabled=false};
            sealedRoute.MutableUnits.RemoveAll(u=>!u.Building);sealedRoute.Rocks.Clear();sealedRoute.Water.Clear();
            var waiting=sealedRoute.Spawn(0,Kind.Infantry,new(8,5));
            sealedRoute.Order(waiting,"move",-1,destination,"Wait for a route",true);
            waiting.Position=waiting.Path[0];int barrierX=Simulation.Cell(waiting.Path[1]).X;
            for(int y=0;y<sealedRoute.Height;y++)sealedRoute.Rocks.Add(new(barrierX,y));
            for(int tick=0;tick<90;tick++)sealedRoute.Tick(1f/30);
            check(waiting.Action=="move"&&waiting.Source=="Player"&&waiting.Goal==destination,
                "path: no available detour retains the player's movement intent instead of reporting arrival");
            for(int y=0;y<sealedRoute.Height;y++)sealedRoute.Rocks.Remove(new(barrierX,y));
            for(int tick=0;tick<450;tick++)sealedRoute.Tick(1f/30);
            check(waiting.Position.DistanceTo(destination)<.2f,"path: a retained movement order resumes when its temporary barrier disappears");
            sealedRoute.Order(waiting,"move",-1,destination+new Vector2(.49f,.49f),"Same destination cell",true);
            sealedRoute.Tick(1f/30);
            check(waiting.Action=="hold","path: reaching a rounded destination cell completes a fractional ground order");
            var captureRoute=new Simulation(expandedMap:false){ComputerEnabled=false};
            captureRoute.MutableUnits.RemoveAll(u=>!u.Building);captureRoute.Rocks.Clear();captureRoute.Water.Clear();
            var capturer=captureRoute.Spawn(0,Kind.Infantry,new(8,5));
            captureRoute.Order(capturer,"capture",20000,captureRoute.RelayPosition,"Reach the relay",true);
            capturer.Position=capturer.Path[0];int captureBarrierX=Simulation.Cell(capturer.Path[1]).X;
            for(int y=0;y<captureRoute.Height;y++)captureRoute.Rocks.Add(new(captureBarrierX,y));
            for(int tick=0;tick<90;tick++)captureRoute.Tick(1f/30);
            check(capturer.Action=="capture"&&capturer.Path.Count==0,"path: blocked relay mission keeps its capture intent while waiting for a route");
            for(int y=0;y<captureRoute.Height;y++)captureRoute.Rocks.Remove(new(captureBarrierX,y));
            for(int tick=0;tick<600;tick++)captureRoute.Tick(1f/30);
            check(capturer.Position.DistanceTo(captureRoute.RelayPosition)<.2f&&captureRoute.RelayOwner==0,
                "path: relay mission replans after blockage clears and actually captures the objective");
            var displaced=new Simulation(expandedMap:false){ComputerEnabled=false};
            displaced.MutableUnits.RemoveAll(u=>!u.Building);displaced.Rocks.Clear();displaced.Water.Clear();
            displaced.Spawn(0,Kind.PowerPlant,new(8,5));
            var cornerWalker=displaced.Spawn(0,Kind.Rocket,new(9,6));
            displaced.Order(cornerWalker,"move",-1,new Vector2(4,6),"Continue past the building",true);
            // Local crowd separation can move a walker away from the route's planned segment.
            // The first node remains walkable, but the fractional position cuts the wall corner.
            cornerWalker.Position=new(8.50723f,5.26382f);
            check(cornerWalker.Path.Count>0&&displaced.CanMoveTo(cornerWalker,cornerWalker.Path[0])&&
                !displaced.PathStepClear(cornerWalker.Position,cornerWalker.Path[0]),
                "path: displaced corner fixture has a legal endpoint but blocked approach");
            var displacedCopy=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(displaced.Snapshot())));
            for(int tick=0;tick<450;tick++){displaced.Tick(1f/30);displacedCopy.Tick(1f/30);}
            check(cornerWalker.Position.DistanceTo(new Vector2(4,6))<.2f,
                "path: displaced walker replans a blocked approach instead of pushing into the wall");
            check(displaced.WorldHash()==displacedCopy.WorldHash(),"path: displaced corner recovery agrees after save restore");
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
        open.MutableUnits.Clear();open.Rocks.Clear();open.Water.Clear();
        var diagonal=open.FindPath(new Vector2(4,4),new Vector2(14,14));
        check(diagonal.Count>0&&diagonal.Count<=4,
            $"path: an open ten-tile diagonal is a straight run, not a staircase ({diagonal.Count} waypoints)");
        check(diagonal.All(p=>open.Terrain(Simulation.Cell(p))),"path: every straightened waypoint stands on walkable terrain");

        // A diagonal tile step is only legal when both orthogonal neighbours can be entered. With those two
        // blocked the route may not step between them, however much shorter it looks.
        var corner=new Simulation(expandedMap:false){ComputerEnabled=false};
        corner.MutableUnits.Clear();corner.Rocks.Clear();corner.Water.Clear();
        corner.Rocks.Add(new Vector2I(6,7));corner.Rocks.Add(new Vector2I(7,6));
        var around=corner.FindPath(new Vector2(6,6),new Vector2(7,7));
        check(around.Count>0&&Simulation.Cell(around[0])!=new Vector2I(7,7),
            "path: a blocked corner is not cut, the route goes around it");
        check(around.All(p=>corner.Terrain(Simulation.Cell(p))),"path: the detour stays on walkable terrain");

        // Straightening may not punch a straight line through a wall: the route has to keep the gap it found.
        var wall=new Simulation(expandedMap:false){ComputerEnabled=false};
        wall.MutableUnits.Clear();wall.Rocks.Clear();wall.Water.Clear();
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
