// RoutingBenchmark.cs — 测量寻路负载与等待情况。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run、Measure、IntArg。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
// Synthetic large-theater routing workload. The dense endurance fixture runs the compact
// coastal map at zoom 1.0, so it never exercises ground pathfinding across thousands of
// cells. This orders a real army to distant destinations on every large map, validates
// every returned route and reports cold path cost plus sustained tick cost. It is a
// reproducible pathfinding/simulation measurement: no rendering, no model, no opponent AI.
public static class RoutingBenchmark
{
    public static void Run(SceneTree tree)
    {
        try
        {
            var args=OS.GetCmdlineUserArgs();
            if(args.Contains("--alloc-probe"))
            {
                // Per-draw temporaries are the suspected source of the drawing phase's
                // allocation; measure the two candidates directly instead of guessing.
                const int iterations=200000;
                long before=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<iterations;i++){var c=new Color("172b33");if(c.R<0)throw new Exception("unreachable colour");}
                long colorBytes=GC.GetAllocatedBytesForCurrentThread()-before;
                before=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<iterations;i++){var a=new Vector2[6];if(a.Length<0)throw new Exception("unreachable array");}
                long arrayBytes=GC.GetAllocatedBytesForCurrentThread()-before;
                before=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<iterations;i++){var c=new Color(0.1f,0.2f,0.3f);if(c.R<0)throw new Exception("unreachable float colour");}
                long floatColorBytes=GC.GetAllocatedBytesForCurrentThread()-before;
                GD.Print($"ALLOC_PROBE iterations={iterations} hexColorStringBytesPerCall={colorBytes/(double)iterations:F3} floatColorBytesPerCall={floatColorBytes/(double)iterations:F3} vector2Array6BytesPerCall={arrayBytes/(double)iterations:F3}");
                tree.Quit();return;
            }
            // The per-team mobile cap is the real worst case: 64 units can be ordered at once in a match.
            int units=IntArg(args,"--routing-units=",48,1,Simulation.UnitCap);
        // Compare the two searches on the same fixture. The hierarchical search is off by default: on
        // these mostly-open maps it matches the flat search per order but pays an edge-cost build, so it
        // only wins on denser layouts or with a precomputed adjacency array (see docs/NEXT_STEP_PLAN.md).
        Simulation.HierarchicalPaths=args.Contains("--routing-hierarchical");
            int ticks=IntArg(args,"--routing-ticks=",1800,60,18000);
            int repathEvery=IntArg(args,"--routing-repath-every=",180,1,1800);
            int buildings=IntArg(args,"--routing-buildings=",0,0,48);
            bool idle=args.Contains("--routing-idle");
            Kind kind=args.FirstOrDefault(a=>a.StartsWith("--routing-kind=",StringComparison.Ordinal))?["--routing-kind=".Length..] switch
            {
                "harvester"=>Kind.Harvester,"medic"=>Kind.Medic,"rocket"=>Kind.Rocket,"infantry"=>Kind.Infantry,null or "tank"=>Kind.Tank,
                var other=>throw new Exception($"Unknown routing unit kind '{other}'")
            };
            bool hostileLayout=args.Contains("--routing-hostile-buildings");
            string filter=args.FirstOrDefault(a=>a.StartsWith("--routing-map=",StringComparison.Ordinal))?["--routing-map=".Length..]??"";
            bool any=false;
            for(int index=Maps.LegacyCount;index<Maps.All.Length;index++)
            {
                var map=Maps.All[index];
                if(filter.Length>0&&!map.Name.Contains(filter,StringComparison.OrdinalIgnoreCase)&&index.ToString()!=filter)continue;
                any=true;
                Measure(index,map,units,ticks,repathEvery,buildings,idle,kind,hostileLayout);
            }
            if(!any)throw new Exception($"No large map matched '{filter}'");
            GD.Print("ROUTING_BENCHMARK_OK: validated long-distance routes on every large theater, no rendering and no model");
            tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
    private static void Measure(int index,MapDefinition map,int count,int ticks,int repathEvery,int buildings,bool idle,Kind kind,bool hostileLayout)
    {
        var sim=new Simulation(index){ComputerEnabled=false};
        // Keep the bases and generated architecture as real obstacles, drop every unit.
        sim.MutableUnits.RemoveAll(u=>!u.Building);
        var startCells=(from x in Enumerable.Range(0,sim.Width)
                        from y in Enumerable.Range(0,sim.Height)
                        let cell=new Vector2I(x,y)
                        where sim.Terrain(cell)
                        orderby ((Vector2)cell).DistanceSquaredTo(sim.Base(0).Position)
                        select cell).Take(count).ToArray();
        if(startCells.Length<count)throw new Exception($"{map.Name}: only {startCells.Length} free start cells for {count} units");
        var units=startCells.Select(cell=>sim.Spawn(0,kind,cell)).ToArray();
        // Optional developed-base density. Realistic layout: each team's structures sit in
        // its own base sector. --routing-hostile-buildings instead stages hostile structures
        // in the player's sector, a deliberate worst case for armed-unit target evaluation.
        var occupied=new HashSet<Vector2I>(startCells);
        for(int team=0;team<2;team++)
        {
            var anchor=hostileLayout?sim.Base(0).Position:sim.Base(team).Position;
            var candidates=(from x in Enumerable.Range(0,sim.Width)
                            from y in Enumerable.Range(0,sim.Height)
                            let cell=new Vector2I(x,y)
                            where sim.Terrain(cell)&&!occupied.Contains(cell)
                            orderby ((Vector2)cell).DistanceTo(anchor),x,y
                            select cell).ToArray();
            int placed=0;
            foreach(var cell in candidates)
            {
                if(placed>=buildings)break;
                if(occupied.Any(t=>Math.Abs(t.X-cell.X)<=1&&Math.Abs(t.Y-cell.Y)<=1))continue;
                occupied.Add(cell);sim.Spawn(team,Kind.PowerPlant,cell);placed++;
            }
        }
        // Destinations sit in the far half of the theater so every route spans the map.
        // A destination must also be a free, actually reachable tile: the enemy base sector
        // can contain buildings, and a benchmark fixture must not depend on a blocked goal.
        float far=(new Vector2(sim.Width,sim.Height)).Length()*.55f;
        var farCells=(from x in Enumerable.Range(0,sim.Width)
                      from y in Enumerable.Range(0,sim.Height)
                      let cell=new Vector2I(x,y)
                      where sim.Walkable(cell)&&((Vector2)cell).DistanceTo(sim.Base(0).Position)>=far
                      orderby x,y
                      select cell).ToArray();
        var reachable=new List<Vector2I>();
        for(int tested=0;tested<farCells.Length&&reachable.Count<count*2&&tested<600;tested++)
            if(sim.FindPath(startCells[0],farCells[tested]).Count>0)reachable.Add(farCells[tested]);
        if(reachable.Count<count*2)throw new Exception($"{map.Name}: only {reachable.Count} reachable distant destination cells");
        var outbound=new Vector2[count];var inbound=new Vector2[count];
        for(int i=0;i<count;i++)
        {
            outbound[i]=reachable[(int)((long)i*reachable.Count/count)];
            inbound[i]=reachable[(int)(((long)i*reachable.Count/count+reachable.Count/2)%reachable.Count)];
        }
        // Warm up A* and the pathfinding collections so the cold sample is not inflated by
        // first-use JIT and tiered recompilation of the search code.
        for(int i=0;i<Math.Min(count,24);i++)sim.Order(units[i],"move",-1,outbound[i],"Routing warm-up",true);
        for(int settle=0;settle<40&&sim.PendingRepaths>0;settle++)sim.Tick(1f/30);
        var coldCosts=new double[count];
        long coldAllocated=GC.GetAllocatedBytesForCurrentThread();
        var coldExpansions=new int[count];long coldSearches=0;
        // The whole-army order and the ticks that drain the deferred planner. The number that matters
        // for a 30 Hz step is the worst single tick, not the sum: burst smoothing spreads the work.
        long orderStart=Stopwatch.GetTimestamp();
        for(int i=0;i<count;i++)
        {
            long searchesBefore=sim.PathSearches;
            long began=Stopwatch.GetTimestamp();
            sim.Order(units[i],"move",-1,outbound[i],"Routing benchmark",true);
            coldCosts[i]=Stopwatch.GetElapsedTime(began).TotalMilliseconds;
            coldExpansions[i]=sim.LastPathExpansions;coldSearches+=sim.PathSearches-searchesBefore;
        }
        double orderTotal=Stopwatch.GetElapsedTime(orderStart).TotalMilliseconds;
        int drainTicks=0;double worstDrainTick=0,drainTotal=0;
        for(int settle=0;settle<120&&units.Any(u=>u.Path.Count==0);settle++)
        {
            long began=Stopwatch.GetTimestamp();
            sim.Tick(1f/30);
            double tickMs=Stopwatch.GetElapsedTime(began).TotalMilliseconds;
            drainTicks++;drainTotal+=tickMs;worstDrainTick=Math.Max(worstDrainTick,tickMs);
        }
        double coldTotal=orderTotal+drainTotal;
        coldAllocated=GC.GetAllocatedBytesForCurrentThread()-coldAllocated;
        int minWaypoints=int.MaxValue,maxWaypoints=0;double longestRoute=0;
        for(int i=0;i<count;i++)
        {
            var route=units[i].Path;
            if(route.Count==0)throw new Exception($"{map.Name}: unit {i} has no route to {outbound[i]}");
            var previous=units[i].Position;
            int steps=0;float routeTravelled=0;
            foreach(var waypoint in route)
            {
                var cell=Simulation.Cell(waypoint);
                if(!sim.Terrain(cell))throw new Exception($"{map.Name}: route crosses impassable {cell}");
                // Routes are straightened, so consecutive waypoints are joined by a clear straight segment
                // rather than by single-tile hops: the segment is what has to be verified, not the step.
                if(!sim.PathStepClear(previous,waypoint))
                    throw new Exception($"{map.Name}: route segment {previous} -> {waypoint} is not clear");
                routeTravelled+=previous.DistanceTo(waypoint);
                previous=waypoint;steps++;
            }
            var endCell=Simulation.Cell(previous);
            if(((Vector2)endCell).DistanceTo((Vector2)Simulation.Cell(units[i].Goal))>1)
                throw new Exception($"{map.Name}: route stops {previous} away from goal {units[i].Goal}");
            // The route ends on a walkable approach cell, which can sit one tile short of a blocked goal, so
            // compare against the straight line between the route's own endpoints: a route cannot be shorter
            // than that. Distance, not waypoint count - straightening describes the same corridor with fewer
            // points, so a count would measure the description rather than the route.
            var origin=Simulation.Cell(units[i].Position);
            float straight=((Vector2)origin).DistanceTo((Vector2)endCell);
            if(routeTravelled<straight-.75f)
                throw new Exception($"{map.Name}: route of {routeTravelled:0.0} tiles is shorter than its {straight:0.0} tile separation");
            minWaypoints=Math.Min(minWaypoints,steps);maxWaypoints=Math.Max(maxWaypoints,steps);longestRoute=Math.Max(longestRoute,routeTravelled);
        }
        var tickCosts=new double[ticks];var combinedCosts=new double[ticks];var repathBursts=new List<double>();
        var starts=units.Select(u=>u.Position).ToArray();
        int repaths=0;
        // Control mode: hold every unit so the same map and building density is measured
        // without movement or crowd separation. Isolates steady-state simulation cost.
        if(idle)foreach(var unit in units)sim.Order(unit,"hold",-1,unit.Position,"Routing idle control",true);
        long sustainedAllocated=GC.GetAllocatedBytesForCurrentThread();
        // Per-burst allocation and collection counts, so a slow burst can be attributed to
        // garbage collection rather than to the search itself.
        var burstAllocated=new List<long>();var burstCollections=new List<(int G0,int G1,int G2)>();
        for(int tick=0;tick<ticks;tick++)
        {
            double repathMs=0;
            if(!idle&&tick>0&&tick%repathEvery==0)
            {
                bool even=(tick/repathEvery)%2==0;
                int beforeG0=GC.CollectionCount(0),beforeG1=GC.CollectionCount(1),beforeG2=GC.CollectionCount(2);
                long beforeAllocated=GC.GetAllocatedBytesForCurrentThread();
                long repathStart=Stopwatch.GetTimestamp();
                for(int i=0;i<count;i++){sim.Order(units[i],"move",-1,even?inbound[i]:outbound[i],"Routing benchmark",true);repaths++;}
                repathMs=Stopwatch.GetElapsedTime(repathStart).TotalMilliseconds;repathBursts.Add(repathMs);
                burstAllocated.Add(GC.GetAllocatedBytesForCurrentThread()-beforeAllocated);
                burstCollections.Add((GC.CollectionCount(0)-beforeG0,GC.CollectionCount(1)-beforeG1,GC.CollectionCount(2)-beforeG2));
            }
            long began=Stopwatch.GetTimestamp();
            sim.Tick(1f/30);
            tickCosts[tick]=Stopwatch.GetElapsedTime(began).TotalMilliseconds;
            combinedCosts[tick]=tickCosts[tick]+repathMs;
        }
        sustainedAllocated=GC.GetAllocatedBytesForCurrentThread()-sustainedAllocated;
        if(units.Any(u=>!u.Alive||!float.IsFinite(u.Position.X)||!float.IsFinite(u.Position.Y)))
            throw new Exception($"{map.Name}: army state became invalid during sustained routing");
        double travelled=units.Select((u,i)=>u.Position.DistanceTo(starts[i])).Max();
        if(!idle&&travelled<10)throw new Exception($"{map.Name}: army moved only {travelled:F2} tiles; long-distance workload did not run");
        int worstTickIndex=0;
        for(int i=1;i<tickCosts.Length;i++)if(tickCosts[i]>tickCosts[worstTickIndex])worstTickIndex=i;
        int worstBurst=0;
        for(int i=1;i<repathBursts.Count;i++)if(repathBursts[i]>repathBursts[worstBurst])worstBurst=i;
        double worstBurstMs=repathBursts.Count==0?0:repathBursts[worstBurst];
        long worstBurstAllocated=repathBursts.Count==0?0:burstAllocated[worstBurst];
        int worstBurstCollections=repathBursts.Count==0?0:burstCollections[worstBurst].G0+burstCollections[worstBurst].G1+burstCollections[worstBurst].G2;
        long burstAllocatedTotal=0;int burstG0=0,burstG1=0,burstG2=0;
        for(int i=0;i<burstAllocated.Count;i++){burstAllocatedTotal+=burstAllocated[i];burstG0+=burstCollections[i].G0;burstG1+=burstCollections[i].G1;burstG2+=burstCollections[i].G2;}
        Array.Sort(coldCosts);Array.Sort(tickCosts);Array.Sort(combinedCosts);repathBursts.Sort();
        int coldMedian=(count-1)/2,coldP95=(int)Math.Ceiling(count*.95)-1;
        int median=(ticks-1)/2,p95=(int)Math.Ceiling(ticks*.95)-1;
        GD.Print(JsonSerializer.Serialize(new{metric="ROUTING_COLD",map=map.Name,mapIndex=index,width=sim.Width,height=sim.Height,
            playableCells=Enumerable.Range(0,sim.Width).Sum(x=>Enumerable.Range(0,sim.Height).Count(y=>sim.Terrain(new Vector2I(x,y)))),
            buildings=sim.Units.Count(u=>u.Building),units=count,totalMs=Math.Round(coldTotal,3),orderMs=Math.Round(orderTotal,3),
            drainTicks,drainMs=Math.Round(drainTotal,3),worstDrainTickMs=Math.Round(worstDrainTick,3),
            // Only the orders served immediately cost anything inside the issuing call; the rest are
            // served from the per-tick budget, so the synchronous median is legitimately near zero and
            // worstDrainTickMs is the number that a 30 Hz step has to absorb.
            syncOrderMedianMs=Math.Round(coldCosts[coldMedian],3),syncOrderMaxMs=Math.Round(coldCosts[^1],3),
            minWaypoints=minWaypoints,maxWaypoints=maxWaypoints,
            medianExpansions=coldExpansions[(count-1)/2],maxExpansions=coldExpansions.Max(),searchesPerOrder=Math.Round((double)coldSearches/count,2),
            allocatedBytes=coldAllocated,renderingMeasured=false}));
        GD.Print(JsonSerializer.Serialize(new{metric="ROUTING_SUSTAINED",map=map.Name,mapIndex=index,units=count,ticks,simulationSeconds=Math.Round(ticks/30.0,2),
            repaths,worstTickAt=worstTickIndex,repathBursts=repathBursts.Count,repathMedianMs=repathBursts.Count==0?0:Math.Round(repathBursts[repathBursts.Count/2],3),repathMaxMs=repathBursts.Count==0?0:Math.Round(repathBursts[^1],3),
            tickMedianMs=Math.Round(tickCosts[median],3),tickP95Ms=Math.Round(tickCosts[p95],3),tickMaxMs=Math.Round(tickCosts[^1],3),
            combinedP95Ms=Math.Round(combinedCosts[p95],3),combinedMaxMs=Math.Round(combinedCosts[^1],3),
            allocatedBytesPerTick=(long)(sustainedAllocated/(double)ticks),longestRouteWaypoints=longestRoute,
            burstAllocatedKB=(long)(burstAllocatedTotal/1024),worstBurstMs=Math.Round(worstBurstMs,3),worstBurstAllocatedKB=worstBurstAllocated/1024,worstBurstCollections=worstBurstCollections,
            burstGen0=burstG0,burstGen1=burstG1,burstGen2=burstG2,
            furthestTravelledTiles=Math.Round(travelled,2),alive=units.Count(u=>u.Alive),renderingMeasured=false}));
    }
    private static int IntArg(string[] args,string prefix,int fallback,int minimum,int maximum)
        =>args.FirstOrDefault(a=>a.StartsWith(prefix,StringComparison.Ordinal)) is { } value&&int.TryParse(value[prefix.Length..],out var parsed)
            ?Math.Clamp(parsed,minimum,maximum):fallback;
}
