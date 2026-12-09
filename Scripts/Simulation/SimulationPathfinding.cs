// SimulationPathfinding.cs — 分配寻路预算、排队规划并维护移动路径。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Octile、RecordPathWait、PathWaitQuantile、ResetPathPlanning、RepathAroundStructures。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// 本分文件负责：分配寻路预算、排队规划并维护移动路径；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public static Vector2I Cell(Vector2 p)=>new((int)MathF.Round(p.X),(int)MathF.Round(p.Y));
    private static readonly Vector2I[] PathDirections={new(1,0),new(-1,0),new(0,1),new(0,-1)};
    // Units roll diagonally. The routes used to be four-way - the only moves were the four axis steps - so every
    // plan came out as a staircase of right angles even across open ground. Orthogonal steps stay first in this
    // table so that a route which a diagonal cannot improve is still the one the search used to choose.
    // Eight-way movement with straightened routes is opt-in. Following a straightened line would hand every unit
    // free distance - a staircase is longer than the straight line between its ends - so the movement step scales
    // by the segment's Euclidean-over-Manhattan ratio, which makes the travel time of each segment equal to the
    // grid route it replaced. That equalises time, not ground: a straight line still crosses different cells than
    // the staircase did, so vision, blocking and interception all change with it. Measured on, the 39-match suite
    // fails two of its own thresholds (scripted-player Standard median 1242s against a 420-780 band, spawn-slot
    // share 75% against 35-65%), so the shipped default stays four-way.
    public static bool EightWayMovement;
    // The movement mode of this world. A new world takes the player's preference (the static above) once, at
    // construction; saves and replays carry it, so a recording plays back with the routes it was made with
    // whatever the viewer's current setting is. Archived records without the field keep reading the static.
    public bool EightWayRoutes { get; set; }=EightWayMovement;
    // Units whose periodic refresh is queued while they keep walking their current route (revision 24).
    private readonly HashSet<int> retainedRouteRefresh=new();
    private const float DiagonalCost=1.41421356f;
    private static readonly (Vector2I Delta,float Cost)[] PathSteps=
    {
        (new Vector2I(1,0),1f),(new Vector2I(-1,0),1f),(new Vector2I(0,1),1f),(new Vector2I(0,-1),1f),
        (new Vector2I(1,1),DiagonalCost),(new Vector2I(1,-1),DiagonalCost),
        (new Vector2I(-1,1),DiagonalCost),(new Vector2I(-1,-1),DiagonalCost)
    };
    // Octile distance is the admissible heuristic once a diagonal step costs sqrt(2). Manhattan would
    // overestimate the remaining cost and stop the search from returning shortest routes.
    private static float Octile(Vector2I from,Vector2I to)
    {
        int dx=Math.Abs(from.X-to.X),dy=Math.Abs(from.Y-to.Y);
        return dx+dy+(DiagonalCost-2f)*Math.Min(dx,dy);
    }
    // Building cells for the straightening pass: the tick's shared snapshot while a tick runs, otherwise this
    // scratch set rebuilt once per path rather than probed per sample. pathCells is whichever is in use.
    private readonly System.Collections.Generic.HashSet<Vector2I> pathBuildingCells=new();
    private System.Collections.Generic.IReadOnlySet<Vector2I> pathCells=new System.Collections.Generic.HashSet<Vector2I>();
    // Reused A* scratch, indexed by y*Width+x. One FindPath call owns these for its whole
    // duration: nothing reachable from the search calls FindPath again, so no dictionary or
    // hash-set needs to be allocated per path. A whole-army order previously allocated about
    // 131 KB per path, which drove generation-0 collections.
    private float[] pathCost=System.Array.Empty<float>();
    private int[] pathPrevious=System.Array.Empty<int>();
    private int[] pathVisitedStamp=System.Array.Empty<int>();
    private int[] pathEnterStamp=System.Array.Empty<int>();
    private int[] pathBlockedStamp=System.Array.Empty<int>();
    private int pathVisit,pathBlockedVisit;
    // Diagnostics for the routing benchmark: how many cells a search expanded and how many searches it
    // ran, so a pathfinding change is judged on expansions and search count as well as on wall time.
    public int LastPathExpansions;
    private readonly PriorityQueue<int,float> pathQueue=new();
    // Burst smoothing. A whole-army order used to compute sixty-four long paths inside one tick, which
    // measured 33.7 ms at the unit cap on the largest map — a whole 30 Hz step. Requests are now served
    // from a per-tick budget and the rest wait for the following ticks, each revalidated against the
    // unit's current goal before it is applied. A single order is unaffected: while nothing is queued and
    // the budget is free it is still resolved immediately, which is what every existing caller expects.
    public const int MaxRepathsPerTick=8;
    // Revision 32 (ScaledRepathBudget): the fixed eight was measured too small for a six-way match - at 384 units
    // the queue stayed saturated and a deferred request waited 1.5 s at the 95th percentile - so the budget grows
    // by one path for every sixteen requests waiting, up to MaxScaledRepaths. A small order is unchanged (fewer than
    // sixteen waiting still gets eight); a whole-army order drains in a quarter of the ticks. The count of waiting
    // requests is world state (saved, restored and reproduced by replays), so the budget is deterministic.
    public const int MaxScaledRepaths=24,ScaledRepathStep=16;
    private int TickRepathBudget()=>Rules.ScaledRepathBudget
        ?Math.Min(MaxScaledRepaths,MaxRepathsPerTick+pendingRepathOrder.Count/ScaledRepathStep)
        :MaxRepathsPerTick;
    // One queue of waiting units plus the latest goal for each of them: a unit that is re-ordered while
    // waiting keeps its place in the queue but the goal is overwritten, so the drain always serves the
    // newest plan and a superseded request can never leave a unit marked as waiting.
    private readonly Queue<int> pendingRepathOrder=new();
    // The wait clock is the time the newest goal was queued, so a unit re-ordered while waiting is
    // measured from the order it will actually be served, not from a request that was replaced.
    private readonly Dictionary<int,(int X,int Y,float At)> pendingRepathGoals=new();
    private int repathBudget=MaxRepathsPerTick;
#if DIAGNOSTICS
    // Paired audit only. Count the actual search work and stop at the next request boundary,
    // without splitting a path or changing FIFO precedence.
    internal int RepathExpansionLimit;
#endif
    public int PendingRepaths=>pendingRepathOrder.Count;
    public long RepathTicks;public long RepathComputations;
    public long DrainSuperseded,DrainGone,DrainAlready,DrainGoalChanged;
    // Wait time of a deferred request, in simulated seconds: from being queued to its path being
    // computed. Constant memory — one tick-wide histogram plus an overflow bucket — so a twenty-minute
    // six-way fixture reports a real distribution instead of the sampled snapshots the older runs had.
    // Only requests that actually waited and were then computed are sampled: an immediate request never
    // waited, and a request dropped because a newer order replaced it is counted by the drain counters
    // instead, so neither can be mistaken for queue latency.
    public const int PathWaitBuckets=64;
    private readonly long[] pathWaitHistogram=new long[PathWaitBuckets+1];
    public long PathWaitSamples;
    public double PathWaitMaxSeconds;
    private void RecordPathWait(float seconds)
    {
        PathWaitSamples++;
        if(seconds>PathWaitMaxSeconds)PathWaitMaxSeconds=seconds;
        int bucket=(int)(seconds*30f);
        if(bucket<0)bucket=0;
        if(bucket>=PathWaitBuckets)bucket=PathWaitBuckets;
        pathWaitHistogram[bucket]++;
    }
    // Upper bound of the bucket holding the requested quantile, in simulated seconds. The overflow
    // bucket reports the observed maximum, which is the honest answer for the tail it represents.
    public double PathWaitQuantile(double q)
    {
        if(PathWaitSamples==0)return 0;
        long target=Math.Max(1,(long)Math.Ceiling(PathWaitSamples*q));
        long seen=0;
        for(int i=0;i<=PathWaitBuckets;i++)
        {
            seen+=pathWaitHistogram[i];
            if(seen>=target)return i>=PathWaitBuckets?PathWaitMaxSeconds:(i+1)/30.0;
        }
        return PathWaitMaxSeconds;
    }
    public void ResetPathPlanning()
    {
        pendingRepathOrder.Clear();pendingRepathGoals.Clear();retainedRouteRefresh.Clear();repathBudget=MaxRepathsPerTick;
        System.Array.Clear(pathWaitHistogram);PathWaitSamples=0;PathWaitMaxSeconds=0;
    }
    public long PathSearches,PathExpansions;
    // Per-search index of the hulls a traffic-aware route avoids (see FindPath). Game thread only; rebuilt by
    // each search that needs it, never read across searches.
    private const int TrafficIndexMinimum=24;
    private readonly System.Collections.Generic.Dictionary<Vector2I,System.Collections.Generic.List<Unit>> trafficIndex=new();
    private readonly System.Collections.Generic.Stack<System.Collections.Generic.List<Unit>> trafficIndexPool=new();
    private static Vector2I TrafficBucket(Vector2 point)=>new((int)MathF.Floor(point.X/2),(int)MathF.Floor(point.Y/2));
    public List<Vector2> FindPath(Vector2 from,Vector2 to,bool sea=false,Vector2I? excluded=null,bool partial=false,Unit? traffic=null,bool throughIdleFriends=false)
    {
        var start=Cell(from);var end=Cell(to);var result=new List<Vector2>();
        if(start.X<0||start.Y<0||start.X>=Width||start.Y>=Height)return result;
        int cells=Width*Height;
        if(pathCost.Length<cells){pathCost=new float[cells];pathPrevious=new int[cells];pathVisitedStamp=new int[cells];pathEnterStamp=new int[cells];pathBlockedStamp=new int[cells];}
        // Stamps avoid clearing the scratch arrays between searches; reset them on the
        // practically unreachable wrap so a long session can never read a stale stamp.
        if(pathVisit==int.MaxValue){System.Array.Clear(pathVisitedStamp);System.Array.Clear(pathEnterStamp);System.Array.Clear(pathBlockedStamp);pathVisit=0;pathBlockedVisit=0;}
        int visit=++pathVisit;
        PathSearches++;LastPathExpansions=0;
        var parked=traffic==null?System.Array.Empty<Unit>():Units.Where(other=>other!=traffic&&other.Ready&&!other.Building&&!other.Airborne&&!other.Seaborne&&SolidVehicle(other)&&
            (!Rules.BattleUsability||traffic.Source!="Player"||other.Team==traffic.Team||CanSee(traffic.Team,other))&&
            // Revision 24: a friendly vehicle that is itself under way will not be there when this one arrives;
            // planning around it sent whole groups on detours around their own moving column. Local steering
            // and crowd separation still keep moving hulls apart.
            // Idle friendly hulls are planned around when there is a way around; only when there is none (an inner
            // formation slot) does the route pass through them, and they make way on contact (Crowding.YieldTo).
            !(Rules.ResponsiveMovement&&other.Team==traffic.Team&&(throughIdleFriends||other.Path.Count>0||PathPending(other)))).ToArray();
        // A large order plans around every idle friendly hull (up to a few hundred) and TrafficClear ran over all
        // of them for every cell the search touched: most of a 256-tank order's first, synchronous routes. They
        // are indexed by two-cell bucket for this search instead. Any hull that can block a cell lies within
        // TrafficReach of it, and TrafficClear only answers yes or no, so the answer is the same.
        bool indexed=parked.Length>=TrafficIndexMinimum;
        if(indexed)
        {
            foreach(var list in trafficIndex.Values){list.Clear();trafficIndexPool.Push(list);}
            trafficIndex.Clear();
            foreach(var other in parked)
            {
                var key=TrafficBucket(other.Position);
                if(!trafficIndex.TryGetValue(key,out var list))trafficIndex[key]=list=trafficIndexPool.Count>0?trafficIndexPool.Pop():new();
                list.Add(other);
            }
        }
        float trafficReach=traffic==null?0:BaseBodyRadius(traffic)+.85f+.15f;
        bool blockedBuilt=false;
        bool Occupied(Vector2I p)
        {
            if(!blockedBuilt)
            {
                blockedBuilt=true;int stamp=++pathBlockedVisit;
                if(CurrentStructureCells() is { } shared)
                {
                    foreach(var c in shared)
                        if(c.X>=0&&c.Y>=0&&c.X<Width&&c.Y<Height)pathBlockedStamp[c.Y*Width+c.X]=stamp;
                }
                else
                    foreach(var u in Units)if(u.Alive&&u.Building)
                        foreach(var c in StructureCells(u.Kind,u.Position))
                            if(c.X>=0&&c.Y>=0&&c.X<Width&&c.Y<Height)pathBlockedStamp[c.Y*Width+c.X]=stamp;
            }
            return pathBlockedStamp[p.Y*Width+p.X]==pathBlockedVisit;
        }
        bool TrafficClear(Vector2I p)
        {
            if(indexed)
            {
                var low=TrafficBucket((Vector2)p-new Vector2(trafficReach,trafficReach));
                var high=TrafficBucket((Vector2)p+new Vector2(trafficReach,trafficReach));
                for(int y=low.Y;y<=high.Y;y++)for(int x=low.X;x<=high.X;x++)
                    if(trafficIndex.TryGetValue(new(x,y),out var bucket))
                        foreach(var other in bucket)
                            if(((Vector2)p).DistanceTo(other.Position)<BaseBodyRadius(traffic!)+BaseBodyRadius(other)+.15f)return false;
                return true;
            }
            foreach(var other in parked)
                if(((Vector2)p).DistanceTo(other.Position)<BaseBodyRadius(traffic!)+BaseBodyRadius(other)+.15f)return false;
            return true;
        }
        // Each diagonal tests two side cells, often again from several neighbours. Terrain,
        // structures and parked hulls stay fixed during this synchronous request. The stamp
        // is valid for this request only, including its excluded cell and traffic policy.
        bool CanEnter(Vector2I p)
        {
            ref int stamp=ref pathEnterStamp[p.Y*Width+p.X];
            if(stamp==visit)return true;
            if(stamp==-visit)return false;
            bool passable=p!=excluded && (sea?SeaWalkable(p):Terrain(p)&&!Occupied(p)) && TrafficClear(p);
            stamp=passable?visit:-visit;
            return passable;
        }
        if(end.X<0||end.Y<0||end.X>=Width||end.Y>=Height)return result;
        bool endOpen=CanEnter(end);
        if(!endOpen&&!partial)return result;
        int startIndex=start.Y*Width+start.X,endIndex=end.Y*Width+end.X;
        int closest=startIndex;float closestDistance=start.DistanceSquaredTo(end);
        // One queue reused for every search: an identical heap with identical insertion order, so routes
        // are unchanged, but a whole-army burst no longer allocates a fresh queue per path.
        var queue=pathQueue;queue.Clear();
        pathVisitedStamp[startIndex]=visit;pathCost[startIndex]=0;queue.Enqueue(startIndex,0);
        while(queue.TryDequeue(out var index,out _))
        {
            var p=new Vector2I(index%Width,index/Width);
            float distance=p.DistanceSquaredTo(end);
            if(distance<closestDistance){closest=index;closestDistance=distance;}
            if(index==endIndex||partial&&!endOpen&&distance==1)
            {
                while(index!=startIndex){result.Add(new Vector2I(index%Width,index/Width));index=pathPrevious[index];}
                result.Reverse();if(EightWayRoutes&&(traffic==null||Rules.StraightRoutes))SmoothPath(result,sea,traffic==null?null:TrafficClear);return result;
            }
            LastPathExpansions++;PathExpansions++;
            float baseCost=pathCost[index];
            if(!EightWayRoutes)
            {
                // The route the four-way search has always returned: axis steps, unit cost, Manhattan estimate.
                float next=baseCost+1;
                foreach(var d in PathDirections)
                {
                    var n=p+d;
                    if(n.X<0||n.Y<0||n.X>=Width||n.Y>=Height)continue;
                    if(!sea&&!HeightStep(p,n))continue;
                    int nIndex=n.Y*Width+n.X;
                    if(pathVisitedStamp[nIndex]==visit){if(pathCost[nIndex]<=next)continue;}
                    else if(!CanEnter(n))continue;
                    pathVisitedStamp[nIndex]=visit;pathCost[nIndex]=next;pathPrevious[nIndex]=index;
                    queue.Enqueue(nIndex,next+Math.Abs(n.X-end.X)+Math.Abs(n.Y-end.Y));
                }
                continue;
            }
            // A tile already reached passed CanEnter when it was added, and terrain cannot change
            // during one request, so the terrain and building tests are only needed for tiles not
            // yet reached. The shared step table removes one allocation per expansion.
            foreach(var step in PathSteps)
            {
                var d=step.Delta;var n=p+d;
                if(n.X<0||n.Y<0||n.X>=Width||n.Y>=Height)continue;
                if(d.X!=0&&d.Y!=0)
                {
                    // No corner cutting: a diagonal is only offered when both orthogonal neighbours can be
                    // entered, so a unit cannot slip between two blocked tiles or across a cliff corner.
                    var sideA=new Vector2I(n.X,p.Y);var sideB=new Vector2I(p.X,n.Y);
                    if(!CanEnter(sideA)||!CanEnter(sideB))continue;
                    if(!sea&&(!HeightStep(p,sideA)||!HeightStep(sideA,n)||!HeightStep(p,sideB)||!HeightStep(sideB,n)))continue;
                }
                if(!sea&&!HeightStep(p,n))continue;
                int nIndex=n.Y*Width+n.X;
                float cost=baseCost+step.Cost;
                if(pathVisitedStamp[nIndex]==visit){if(pathCost[nIndex]<=cost)continue;}
                else if(!CanEnter(n))continue;
                pathVisitedStamp[nIndex]=visit;pathCost[nIndex]=cost;pathPrevious[nIndex]=index;
                queue.Enqueue(nIndex,cost+Octile(n,end));
            }
        }
        // Attack-move can reach a defensive perimeter even when the destination is
        // enclosed. Keep the original mission; ordinary combat still requires vision.
        if(partial)
        {
            while(closest!=startIndex){result.Add(new Vector2I(closest%Width,closest/Width));closest=pathPrevious[closest];}
            result.Reverse();
        }
        if(EightWayRoutes&&(traffic==null||Rules.StraightRoutes))SmoothPath(result,sea,traffic==null?null:TrafficClear);
        return result;
    }
    // A grid search answers with a staircase, and a staircase is both slower to walk and ugly to watch. Every
    // waypoint that the furthest reachable one can see in a straight line is dropped, which leaves a few long
    // segments - usually diagonal - that cross exactly the same safe cells. Nothing about which cells are legal
    // changes; the route is only described more directly. A headless check asserts the straightened route stays
    // enterable and never cuts a corner. From revision 31 a route planned around parked hulls (a player's
    // vehicles) is straightened too; `clear` then rejects any cell those hulls occupy, so the straight line
    // respects exactly the bodies the search did.
    private void SmoothPath(System.Collections.Generic.List<Vector2> points,bool sea,System.Func<Vector2I,bool>? clear=null)
    {
        if(points.Count<3)return;
        pathCells=StructureCellsOrCollect(pathBuildingCells);
        int anchor=0,write=1;
        while(anchor<points.Count-1)
        {
            int next=points.Count-1;
            while(next>anchor+1&&!PathLineClear(points[anchor],points[next],sea,clear))next--;
            points[write++]=points[next];
            anchor=next;
        }
        points.RemoveRange(write,points.Count-write);
    }
    // Travelled distance of a route, counting the leg from the unit's own position to the first waypoint. Route
    // distance is measured with this rather than with waypoint counts: a straightened route describes the same
    // corridor with far fewer points, so a count is a description length, not a distance.
    public static float PathLength(Vector2 from,System.Collections.Generic.List<Vector2> path)
    {
        float total=0;var cursor=from;
        foreach(var waypoint in path){total+=cursor.DistanceTo(waypoint);cursor=waypoint;}
        return total;
    }
    // Exposed so the rule suite can assert the contract a straightened route makes: every consecutive pair of
    // waypoints is joined by a straight line that stays clear, rather than by a chain of single-tile hops.
    public bool PathStepClear(Vector2 from,Vector2 to,bool sea=false)
    {
        pathCells=StructureCellsOrCollect(pathBuildingCells);
        return PathLineClear(from,to,sea);
    }
    private bool PathPassable(Vector2I cell,bool sea,System.Func<Vector2I,bool>? clear=null)
    {
        if(cell.X<0||cell.Y<0||cell.X>=Width||cell.Y>=Height)return false;
        if(clear!=null&&!clear(cell))return false;
        if(sea)return SeaWalkable(cell);
        return Terrain(cell)&&!pathCells.Contains(cell);
    }
    // Half-cell sampling: fine enough that a segment cannot step over a blocked tile it clips.
    private bool PathLineClear(Vector2 from,Vector2 to,bool sea,System.Func<Vector2I,bool>? clear=null)
    {
        if(from.DistanceSquaredTo(to)<.0001f)return true;
        int steps=(int)MathF.Ceiling(from.DistanceTo(to)*2f);
        var previous=Cell(from);
        for(int i=1;i<=steps;i++)
        {
            var cell=Cell(from.Lerp(to,i/(float)steps));
            if(cell==previous)continue;
            if(!PathPassable(cell,sea,clear))return false;
            if(!sea&&!HeightStep(previous,cell))return false;
            if(cell.X!=previous.X&&cell.Y!=previous.Y)
            {
                var sideA=new Vector2I(cell.X,previous.Y);var sideB=new Vector2I(previous.X,cell.Y);
                if(!PathPassable(sideA,sea,clear)||!PathPassable(sideB,sea,clear))return false;
                if(!sea&&(!HeightStep(previous,sideA)||!HeightStep(sideA,cell)||!HeightStep(previous,sideB)||!HeightStep(sideB,cell)))return false;
            }
            previous=cell;
        }
        return true;
    }
    // Ground/sea routes end at cell centers; blocked ground goals use Approach's adjacent
    // cell. Empty failed routes elsewhere must not be mistaken for arrival. Air goals are exact.
    private bool ReachedMovementDestination(Unit unit)
    {
        if(unit.Airborne)return unit.Position.DistanceTo(unit.Goal)<=.6f;
        var here=Cell(unit.Position);var goal=Cell(unit.Goal);
        return here==goal||!unit.Seaborne&&!Walkable(goal)&&(here-goal).LengthSquared()==1;
    }
    public Vector2 Approach(Vector2 goal,Vector2 from)
    {
        if(Walkable(Cell(goal)))return Cell(goal);
        // A free adjacent tile can still be sealed off by terrain. Try reachable
        // approaches in distance order instead of stranding the unit at the closest one.
        // Revision 31: a goal inside a structure's footprint is up to two cells from open ground, so the
        // search widens to that ring, nearest the goal first and then nearest the unit.
        if(Rules.StructureFootprints)
        {
            var centre=Cell(goal);
            return Enumerable.Range(-2,5).SelectMany(x=>Enumerable.Range(-2,5).Select(y=>new Vector2I(x,y)))
                .Where(o=>o!=Vector2I.Zero).Select(o=>(Vector2)(centre+o))
                .Where(p=>Walkable(Cell(p))).OrderBy(p=>p.DistanceSquaredTo(goal)).ThenBy(p=>p.DistanceSquaredTo(from)).ThenBy(p=>p.X).ThenBy(p=>p.Y)
                .FirstOrDefault(p=>Cell(p)==Cell(from)||FindPath(from,p).Count>0,from);
        }
        return new[]{Vector2.Right,Vector2.Left,Vector2.Up,Vector2.Down}.Select(d=>(Vector2)Cell(goal+d))
            .Where(p=>Walkable(Cell(p))).OrderBy(p=>p.DistanceSquaredTo(from))
            .FirstOrDefault(p=>Cell(p)==Cell(from)||FindPath(from,p).Count>0,from);
    }
    private void Destination(Unit u,Vector2 goal)
    {
        if(u.Seaborne)goal=SeaApproach(goal,u.Position);
        u.Goal=goal;u.RepathAt=Time+RefreshInterval(u);
        retainedRouteRefresh.Remove(u.Id);
        RequestPath(u);
    }
    // Resolve a path now when the tick still has budget and nothing is waiting; otherwise queue it. The
    // request records the goal cell so a newer order can supersede it instead of being overwritten.
    // 1.2 s between route refreshes; from revision 24 each unit adds up to five ticks by id, so a group that was
    // ordered together does not ask for new routes, and wait for budget, on the same tick forever after.
    private const float SettleDistance=2.5f;
    private float RefreshInterval(Unit u)=>1.2f+(Rules.ResponsiveMovement?(u.Id%6)/30f:0);
    private void RequestPath(Unit u,bool refresh=false)
    {
        if(u.Building)return;
        // Holding units have no movement request. Construction may refresh every unit,
        // and a stop order can supersede a deferred move before its budget slot arrives.
        if(u.CurrentAction==UnitAction.Hold)
        {u.Path.Clear();pendingRepathGoals.Remove(u.Id);return;}
        if(StationaryArmorEnabled)u.BraceTimer=0;
        // Air movement is a single destination point, so there is nothing to compute or defer: keeping it
        // immediate preserves the behaviour aircraft had before burst smoothing existed.
        if(u.Airborne){u.Path=InAirBounds(u.Goal)?new(){u.Goal}:new();return;}
        if(repathBudget>0&&pendingRepathOrder.Count==0)
        {
            repathBudget--;pendingRepathGoals.Remove(u.Id);retainedRouteRefresh.Remove(u.Id);ComputePath(u);return;
        }
        // A refresh of the same goal keeps walking the route it has (revision 24): clearing it stopped every
        // unit that missed this tick's budget, which in a large group is most of them, every 1.2 seconds.
        if(refresh&&Rules.ResponsiveMovement&&u.Path.Count>0)retainedRouteRefresh.Add(u.Id);
        else
        {
            // The old route belongs to the superseded goal. Keeping it would make the
            // unit move the wrong way and DrainRepaths skip the new request as already routed.
            retainedRouteRefresh.Remove(u.Id);
            u.Path.Clear();
        }
        var cell=Cell(u.Goal);
        if(!pendingRepathGoals.ContainsKey(u.Id))pendingRepathOrder.Enqueue(u.Id);
        pendingRepathGoals[u.Id]=(cell.X,cell.Y,Time);
    }
    // Exposed so the rule suite can tell "still waiting for its turn" apart from "has no route".
    public bool PathPending(Unit u)=>pendingRepathGoals.ContainsKey(u.Id);
    // A structure that has just been placed blocks its cells. Until revision 30 every mobile unit re-requested its
    // route, and with eight searches per tick most of a large army lost its path and stood still for several ticks
    // waiting for budget each time anyone built anything. Now only a route that runs through the new cells (or ends
    // on one) is planned again; everyone else keeps walking. A unit whose next step turns out to be blocked anyway
    // still re-plans on contact (TickUnitMovement's CanMoveTo check), so the narrow test is safe.
    internal void RepathAroundStructures(System.Collections.Generic.IEnumerable<Vector2> cells)
    {
        if(!Rules.LocalPlacementRepath)
        {
            foreach(var u in Units.Where(u=>u.Alive&&!u.Building))Destination(u,u.Goal);
            return;
        }
        var occupied=new HashSet<Vector2I>(cells.Select(Cell));
        foreach(var u in Units.Where(u=>u.Alive&&!u.Building&&!u.Airborne).ToArray())
            if(RouteCrosses(u,occupied))Destination(u,u.Goal);
    }
    private bool RouteCrosses(Unit u,HashSet<Vector2I> occupied)
    {
        if(u.Path.Count==0)return false;
        if(occupied.Contains(Cell(u.Goal)))return true;
        var previous=u.Position;
        foreach(var node in u.Path)
        {
            // Sample each segment at half-cell steps: grid routes step one cell at a time, straightened routes
            // may cross several cells between two nodes.
            float length=previous.DistanceTo(node);int steps=Math.Max(1,(int)MathF.Ceiling(length*2));
            for(int i=0;i<=steps;i++)if(occupied.Contains(Cell(previous.Lerp(node,(float)i/steps))))return true;
            previous=node;
        }
        return false;
    }
    private void ComputePath(Unit u)
    {
        // Modern factory traffic plans around vehicle bodies, not only terrain.
        // Keep these waypoints unsmoothed so shortcutting cannot cross a parked tank.
        if(Rules.LocalCounterattack&&u.Source=="Alert")
            u.Path=LocalAlertPath(u,u.Goal)??new();
        else if(BodyAwareRoute(u)&&!u.Airborne&&!u.Seaborne&&SolidVehicle(u))
        {
            u.Path=FindPath(u.Position,u.Goal,partial:u.Action=="advance",traffic:u);
            if(Rules.ResponsiveMovement&&u.Path.Count==0&&u.Position.DistanceTo(u.Goal)>.6f)
                u.Path=FindPath(u.Position,u.Goal,partial:u.Action=="advance",traffic:u,throughIdleFriends:true);
            // Revision 24: a slot that parked hulls have closed off is not worth circling for. Within a couple of
            // tiles the unit settles as close as it can get, as the classic games do, instead of re-planning an
            // empty route every refresh while the rest of its group waits in formation.
            if(Rules.ResponsiveMovement&&u.Path.Count==0&&u.Position.DistanceTo(u.Goal)>.6f&&u.Position.DistanceTo(u.Goal)<=SettleDistance+2&&
                (!Rules.GroundTraffic||u.Source!="Player"||u.FormationAnchor.HasValue||ParkedFriendBesideGoal(u)))
            {
                var near=FindPath(u.Position,u.Goal,partial:true,traffic:u);
                var end=near.Count>0?near[^1]:u.Position;
                if(end.DistanceTo(u.Goal)<=SettleDistance&&(!Rules.SurfaceRecovery||PathStepClear(end,u.Goal,u.Seaborne)))
                {
                    u.Path=near;u.Goal=end;
                }
            }
        }
        else u.Path=u.Seaborne?FindPath(u.Position,u.Goal,true):u.Airborne?(InAirBounds(u.Goal)?new(){u.Goal}:new()):
            u.Action=="advance"?FindPath(u.Position,u.Goal,partial:true):PlanPath(u.Position,Approach(u.Goal,u.Position));
        // Ordinary routes are straightened; occupied-vehicle routes retain their safe grid waypoints.
        // Airborne routes are a single waypoint.
        // Failed/partial routes must not retry every simulation tick once the
        // original order's deadline has passed.
        u.RepathAt=Time+RefreshInterval(u);
        RepathComputations++;
    }
    // Serve the deferred requests from this tick's budget, dropping anything a newer order replaced.
    private void DrainRepaths()
    {
        RepathTicks++;
        repathBudget=TickRepathBudget();
#if DIAGNOSTICS
        long expansionsAtStart=PathExpansions+HpaAbstractExpansions;
#endif
        while(pendingRepathOrder.Count>0&&repathBudget>0)
        {
            repathBudget--;
            int id=pendingRepathOrder.Dequeue();
            if(!pendingRepathGoals.Remove(id,out var goal)){retainedRouteRefresh.Remove(id);DrainSuperseded++;continue;}
            var unit=Get(id);
            if(unit==null||!unit.Alive||unit.Building){retainedRouteRefresh.Remove(id);DrainGone++;continue;}
            if(unit.CurrentAction==UnitAction.Hold){unit.Path.Clear();retainedRouteRefresh.Remove(id);DrainSuperseded++;continue;}
            if(unit.Path.Count>0&&!retainedRouteRefresh.Remove(id)){DrainAlready++;continue;}
            retainedRouteRefresh.Remove(id);
            var cell=Cell(unit.Goal);
            if(cell.X!=goal.X||cell.Y!=goal.Y){DrainGoalChanged++;continue;}
            ComputePath(unit);
            RecordPathWait(Time-goal.At);
#if DIAGNOSTICS
            if(RepathExpansionLimit>0&&PathExpansions+HpaAbstractExpansions-expansionsAtStart>=RepathExpansionLimit)
                repathBudget=0;
#endif
        }
    }
}
