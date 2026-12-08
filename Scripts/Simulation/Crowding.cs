// Crowding.cs — 构建空间邻域、编队槽位与局部避让，减少单位拥堵。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：BodyRadius（revision 34 车辆间距）、FormationSlots、RebuildCrowdBuckets、SortedNeighborhood、FindTrafficNeighbors、TrafficStep。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：构建空间邻域、编队槽位与局部避让，减少单位拥堵；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public bool VehicleFootprints=true;
    /// <summary>Opt-in persisted with the world (saves, replays, hash): stopped ground combat vehicles keep 2.1 cells
    /// between centres instead of 1.7. Set for matches started from 0.12.0 (rule revision 34); see BodyRadius.</summary>
    public bool WideVehicleSpacing { get; set; }
    private static bool SolidVehicle(Unit unit)=>!unit.Airborne&&!Content.IsInfantry(unit.Kind)&&unit.Kind is not (Kind.Harvester or Kind.Medic);
    /// <summary>The body radius of every world before revision 34, in cells. Presentation uses it for effects that
    /// only need a unit's rough size.</summary>
    public static float BaseBodyRadius(Unit unit)=>Content.IsInfantry(unit.Kind)?.35f:unit.Airborne?.35f:unit.Seaborne?.75f:.85f;
    // Revision 34: at 0.85 cells two tanks could stand 1.7 cells apart, while the rendered hull is about 52 by 35
    // logical pixels (2.2 by 1.5 cells on screen): armies read as one overlapping heap even though no bodies met.
    // Stopped ground combat vehicles now keep 2.1 cells; moving ones keep 1.7 (RestingBodyRadius), because spacing
    // convoys too slowed ramps and narrow passes enough to stall attacks (docs/playtests/vehicle-spacing-2026-11-07.md).
    // Harvesters and medics keep 0.85 so refinery docks and ore queues are unchanged; ships keep 0.75 for narrow water;
    // infantry and aircraft are unchanged.
    internal const float WideVehicleRadius=1.05f;
    /// <summary>The body radius in this world, in cells, for where units stop: formation and parking slots, production
    /// exits, arrival and the separation of stopped pairs. Moving traffic (TrafficStep, YieldTo, route clearance)
    /// keeps BaseBodyRadius, so wider spacing never narrows a ramp or lane for a driving vehicle.</summary>
    public float BodyRadius(Unit unit)=>Rules.WideVehicleSpacing&&SolidVehicle(unit)&&!unit.Seaborne?WideVehicleRadius:BaseBodyRadius(unit);
    private readonly HashSet<Vector2I> formationStructureCells=new();
    public Dictionary<int,Vector2> FormationSlots(Unit[] units,Vector2 center)
    {
        var remaining=units.Where(u=>u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne).DistinctBy(u=>u.Id).ToList();
        var slots=new Dictionary<int,Vector2>();
        var movingIds=units.Select(u=>u.Id).ToHashSet();
        // Stable command-local views: assigning slots never mutates world units.
        // Excluding the selected army once avoids scanning it for every candidate.
        var parked=Units.Where(u=>u.Ready&&!u.Building&&!movingIds.Contains(u.Id)&&u.Path.Count==0).ToArray();
        var producers=Units.Where(u=>u.Ready&&u.Kind is Kind.Factory or Kind.Barracks or Kind.Shipyard).ToArray();
        var reachability=new Dictionary<(Vector2I From,Vector2I To),bool>();
        // A command arrives between ticks, where PathStepClear has no shared structure snapshot and collected every
        // structure cell again on each call: thousands of times for a large order's candidate cells. Nothing moves
        // while the slots are assigned, so the cells are collected once here.
        var structures=StructureCellsOrCollect(formationStructureCells);
        bool StepClear(Vector2 from,Vector2 to){pathCells=structures;return PathLineClear(from,to,false);}
        bool Reachable(Unit unit,Vector2 point)
        {
            var key=(Cell(unit.Position),Cell(point));
            if(key.Item1==key.Item2)return true;
            if(reachability.TryGetValue(key,out bool found))return found;
            // A statically clear segment proves reachability without allocating
            // an A* route. Corner and height checks are shared with route smoothing.
            // Historical worlds retain their exact search/fallback policy.
            return reachability[key]=Rules.SurfaceRecovery&&StepClear(key.Item1,key.Item2)||FindPath(unit.Position,point).Count>0;
        }
        bool ParkingClear(Unit unit,Vector2 point)=>!Rules.BattleUsability||
            !parked.Any(other=>(other.Team==unit.Team||CanSee(unit.Team,other))&&other.Airborne==unit.Airborne&&
                other.Seaborne==unit.Seaborne&&point.DistanceTo(other.Position)<BodyRadius(unit)+BodyRadius(other)+.15f)&&
            !producers.Any(other=>other.Team==unit.Team&&
                point.DistanceTo(other.Position)<2.5f);
        var flyers=units.Where(u=>u.Ready&&u.Airborne).DistinctBy(u=>u.Id).ToList();
        if(flyers.Count>0&&InAirBounds(center))
        {
            int radius=(int)Math.Ceiling(Math.Sqrt(flyers.Count))*2;
            var airSlots=Enumerable.Range(-radius,radius*2+1)
                .SelectMany(x=>Enumerable.Range(-radius,radius*2+1).Select(y=>center+new Vector2(x,y)*1.25f))
                .Where(InAirBounds).OrderBy(p=>p.DistanceSquaredTo(center)).ThenBy(p=>p.X).ThenBy(p=>p.Y);
            var ordered=flyers.OrderBy(u=>u.Id).ToArray();
            var destinations=airSlots.Take(ordered.Length).ToArray();
            // Pairwise improvements remove crossing assignments before flight.
            // A bounded deterministic pass keeps large selection orders responsive.
            for(int pass=0;pass<ordered.Length;pass++)
            {
                bool changed=false;
                for(int i=0;i<ordered.Length;i++)for(int j=i+1;j<ordered.Length;j++)
                {
                    float current=ordered[i].Position.DistanceSquaredTo(destinations[i])+ordered[j].Position.DistanceSquaredTo(destinations[j]);
                    float swapped=ordered[i].Position.DistanceSquaredTo(destinations[j])+ordered[j].Position.DistanceSquaredTo(destinations[i]);
                    if(swapped+.0001f>=current)continue;
                    (destinations[i],destinations[j])=(destinations[j],destinations[i]);changed=true;
                }
                if(!changed)break;
            }
            for(int i=0;i<ordered.Length;i++)slots[ordered[i].Id]=destinations[i];
        }
        var ships=units.Where(u=>u.Ready&&u.Seaborne).DistinctBy(u=>u.Id).ToList();
        if(InAirBounds(center))
        foreach(var candidate in Water.Where(SeaWalkable).OrderBy(p=>((Vector2)p).DistanceSquaredTo(center)).ThenBy(p=>p.X).ThenBy(p=>p.Y))
        {
            var ship=ships.OrderBy(u=>u.Position.DistanceSquaredTo(candidate)).ThenBy(u=>u.Id)
                .FirstOrDefault(u=>(!Rules.BattleUsability||!slots.Any(slot=>Get(slot.Key) is {} other&&other.Seaborne&&slot.Value.DistanceTo(candidate)<BodyRadius(u)+BodyRadius(other)+.15f))&&ParkingClear(u,candidate)&&(Cell(u.Position)==candidate||FindPath(u.Position,candidate,true).Count>0));
            if(ship==null)continue;
            slots[ship.Id]=candidate;ships.Remove(ship);if(ships.Count==0)break;
        }
        if(remaining.Count==0)return slots;
        // The destination is an area on the clicked side of a wall or cliff.
        // A wide formation must not allocate its near rows back through a choke:
        // those units would legitimately park there and block the following column.
        var centreFrom=remaining.Aggregate(Vector2.Zero,(sum,u)=>sum+u.Position)/remaining.Count;
        var parkingOrigin=Rules.SurfaceRecovery&&!Walkable(Cell(center))?Approach(center,centreFrom):center;
        var forward=center-centreFrom;
        bool bendingApproach=Rules.SurfaceRecovery&&forward.LengthSquared()>1;
        if(forward.LengthSquared()>0)forward=forward.Normalized();
        float formationRadius=VehicleFootprints?Math.Max(6,MathF.Sqrt(remaining.Count)*remaining.Max(BodyRadius)*2):6;
        bendingApproach=bendingApproach&&(Rocks.Any(p=>((Vector2)p).DistanceSquaredTo(center)<formationRadius*formationRadius)||
            Water.Any(p=>((Vector2)p).DistanceSquaredTo(center)<formationRadius*formationRadius)||
            Units.Any(u=>u.Alive&&u.Building&&u.Position.DistanceSquaredTo(center)<formationRadius*formationRadius));
        int minX=Math.Max(0,(int)MathF.Ceiling(center.X-formationRadius)),maxX=Math.Min(Width-1,(int)MathF.Floor(center.X+formationRadius));
        int minY=Math.Max(0,(int)MathF.Ceiling(center.Y-formationRadius)),maxY=Math.Min(Height-1,(int)MathF.Floor(center.Y+formationRadius));
        // Only parked units within formationRadius+2 of the click can stand closer to a candidate than the
        // largest clearance ParkingClear tests (two 0.85 hulls plus 0.15), so the rest of the map is left out
        // of the per-candidate scans. The result is the same; a 256-tank order checked every parked unit on the
        // map for every pairing it tried.
        float parkedReach=formationRadius+2;
        parked=parked.Where(u=>u.Position.DistanceSquaredTo(center)<=parkedReach*parkedReach).ToArray();
        // Ground slots already given out, as (position, hull radius): the overlap test below read every slot
        // back through Get() for every candidate cell.
        var groundSlots=new List<(Vector2 Position,float Radius)>();
        foreach(var slot in slots)if(Get(slot.Key) is {} other&&!other.Airborne&&!other.Seaborne)groundSlots.Add((slot.Value,BodyRadius(other)));
        var order=new List<(float Distance,int Id,Unit Unit)>(remaining.Count);
        var candidates=Enumerable.Range(minX,Math.Max(0,maxX-minX+1)).SelectMany(x=>Enumerable.Range(minY,Math.Max(0,maxY-minY+1)).Select(y=>new Vector2(x,y)))
            .Where(p=>p.DistanceSquaredTo(center)<=formationRadius*formationRadius&&Walkable(Cell(p))&&
                (!bendingApproach||(p-parkingOrigin).Dot(forward)>=0))
            .OrderBy(p=>p.DistanceSquaredTo(center)).ThenBy(p=>p.X).ThenBy(p=>p.Y)
            // The line test is the costly filter, so it runs after the sort and only on cells the loop reaches:
            // the sort is stable and its keys are distinct per cell, so the cells yielded are the same, in the
            // same order, as filtering every cell first (a 256-tank order stops well before its 2,300 cells).
            .Where(p=>!Rules.SurfaceRecovery||StepClear(parkingOrigin,p));
        foreach(var candidate in candidates)
        {
            // Slot overlap depends on the candidate and hull radius, not its id.
            // Compute clearance once before sorting the remaining army.
            bool infantryClear=true,vehicleClear=true;
            if(VehicleFootprints)
                foreach(var (position,radius) in groundSlots)
                {
                    float distance=position.DistanceTo(candidate);
                    if(distance<.35f+radius+.05f)infantryClear=false;
                    if(distance<.85f+radius+.05f)vehicleClear=false;
                }
            bool Fits(Unit u)=>!VehicleFootprints||(Content.IsInfantry(u.Kind)?infantryClear:vehicleClear);
            bool anyFits=false;
            foreach(var u in remaining)if(Fits(u)){anyFits=true;break;}
            if(!anyFits)continue;
            // The first unit, by distance to the candidate then id, that fits, has room and can get there. This
            // tests units in exactly that order, as sorting the army and taking the first match did, but takes
            // each next-nearest unit by selection: almost always the first or second one tested succeeds, so the
            // full sort per candidate cell was most of a large order's cost.
            order.Clear();
            foreach(var u in remaining)order.Add((u.Position.DistanceSquaredTo(candidate),u.Id,u));
            Unit? unit=null;
            for(int tested=0;tested<order.Count&&unit==null;tested++)
            {
                int best=tested;
                for(int i=tested+1;i<order.Count;i++)
                    if(order[i].Distance<order[best].Distance||order[i].Distance==order[best].Distance&&order[i].Id<order[best].Id)best=i;
                (order[tested],order[best])=(order[best],order[tested]);
                var next=order[tested].Unit;
                if(Fits(next)&&ParkingClear(next,candidate)&&Reachable(next,candidate))unit=next;
            }
            if(unit==null)continue;
            slots[unit.Id]=candidate;remaining.Remove(unit);
            if(!unit.Airborne&&!unit.Seaborne)groundSlots.Add((candidate,BodyRadius(unit)));
            if(remaining.Count==0)break;
        }
        if(Rules.ResponsiveMovement)FillFormationFromFarSide(units,center,slots,Reachable);
        return slots;
    }
    // Revision 24. The nearest unit used to take the slot nearest the click, so the front of the column parked in
    // the middle and everyone behind it had to find a way around parked hulls - which the body-aware planner treats
    // as 1.85-tile discs, sealing the inner slots once the outer ring filled. Twenty tanks crossing open ground
    // left fourteen circling after fifty seconds. The same set of slots is now handed out so that the first to
    // arrive take the far rows and later arrivals fill in behind, matched left-to-right within each row so paths
    // do not cross. Any pairing the terrain cannot route falls back to the original assignment.
    private void FillFormationFromFarSide(Unit[] units,Vector2 center,Dictionary<int,Vector2> slots,Func<Unit,Vector2,bool> reachable)
    {
        var ground=units.Where(u=>slots.ContainsKey(u.Id)&&!u.Airborne&&!u.Seaborne).DistinctBy(u=>u.Id).ToArray();
        if(ground.Length<2)return;
        var centroid=Vector2.Zero;foreach(var unit in ground)centroid+=unit.Position;centroid/=ground.Length;
        var travel=center-centroid;
        if(travel.LengthSquared()<1)return;
        travel=travel.Normalized();var across=new Vector2(-travel.Y,travel.X);
        var arrival=ground.OrderBy(u=>u.Position.DistanceSquaredTo(center)).ThenBy(u=>u.Id).ToArray();
        var places=ground.Select(u=>slots[u.Id]).OrderByDescending(p=>(p-center).Dot(travel)).ThenBy(p=>(p-center).Dot(across)).ThenBy(p=>p.X).ThenBy(p=>p.Y).ToArray();
        int row=Math.Max(1,(int)MathF.Ceiling(MathF.Sqrt(ground.Length)));
        var proposal=new Dictionary<int,Vector2>();
        for(int start=0;start<ground.Length;start+=row)
        {
            int count=Math.Min(row,ground.Length-start);
            var rowUnits=arrival.Skip(start).Take(count).OrderBy(u=>(u.Position-center).Dot(across)).ThenBy(u=>u.Id).ToArray();
            var rowPlaces=places.Skip(start).Take(count).OrderBy(p=>(p-center).Dot(across)).ThenBy(p=>p.X).ThenBy(p=>p.Y).ToArray();
            for(int i=0;i<count;i++)proposal[rowUnits[i].Id]=rowPlaces[i];
        }
        foreach(var unit in ground)
            if(!reachable(unit,proposal[unit.Id]))return;
        foreach(var (id,place) in proposal)slots[id]=place;
    }
    internal bool BodyAwareRoute(Unit unit)=>Rules.ProductionSpacing&&unit.Source=="Rally"||
        Rules.BattleUsability&&unit.Source=="Player"&&unit.Action is "move" or "advance";
    private readonly Dictionary<Vector2I,List<Unit>> crowdBuckets=new();
    private readonly List<Unit> nearbyTraffic=new();
    private static Vector2I CrowdBucket(Vector2 point)=>new((int)MathF.Floor(point.X/2),(int)MathF.Floor(point.Y/2));
    // solidOnly builds the buckets for a separation pass after the first, which only ever moves pairs of solid
    // vehicles: leaving out everything else drops only pairs the pass would skip, so the result is unchanged.
    private void RebuildCrowdBuckets(bool solidOnly=false)
    {
        foreach(var bucket in crowdBuckets.Values)bucket.Clear();
        foreach(var neighborhood in crowdNeighborhoods.Values){neighborhood.Clear();crowdNeighborhoodPool.Push(neighborhood);}
        crowdNeighborhoods.Clear();
        foreach(var unit in Units)
        {
            if(!unit.Ready||unit.Building||solidOnly&&!SolidVehicle(unit))continue;
            var key=CrowdBucket(unit.Position);
            if(!crowdBuckets.TryGetValue(key,out var bucket))crowdBuckets[key]=bucket=new();
            bucket.Add(unit);
        }
    }
    // The separation pass visits units in id order and, for each, the units within two buckets of its current
    // position in id order. Every unit standing in the same bucket sees the same twenty-five buckets, so the
    // gathered and sorted list is kept per bucket key until the buckets are rebuilt, instead of being gathered
    // and sorted again for every unit: at 384 units in a few dozen occupied buckets that was most of the pass.
    private readonly Dictionary<Vector2I,List<Unit>> crowdNeighborhoods=new();
    private readonly Stack<List<Unit>> crowdNeighborhoodPool=new();
    private List<Unit> SortedNeighborhood(Vector2I key)
    {
        if(crowdNeighborhoods.TryGetValue(key,out var neighborhood))return neighborhood;
        neighborhood=crowdNeighborhoodPool.Count>0?crowdNeighborhoodPool.Pop():new List<Unit>();
        for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)
            if(crowdBuckets.TryGetValue(key+new Vector2I(x,y),out var bucket))neighborhood.AddRange(bucket);
        neighborhood.Sort(static (left,right)=>left.Id.CompareTo(right.Id));
        crowdNeighborhoods[key]=neighborhood;
        return neighborhood;
    }
    // First index whose id exceeds the given one in an id-sorted list: the pair loop only looks at higher ids.
    private static int FirstAbove(List<Unit> sorted,int id)
    {
        int low=0,high=sorted.Count;
        while(low<high){int mid=(low+high)>>1;if(sorted[mid].Id<=id)low=mid+1;else high=mid;}
        return low;
    }
    private void FindTrafficNeighbors(Unit unit,int radius=1)
    {
        nearbyTraffic.Clear();var key=CrowdBucket(unit.Position);
        for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++)
            if(crowdBuckets.TryGetValue(key+new Vector2I(x,y),out var bucket))nearbyTraffic.AddRange(bucket);
    }
    private static readonly float[] TrafficAngles={MathF.PI/6,-MathF.PI/6,MathF.PI/3,-MathF.PI/3,MathF.PI/2,-MathF.PI/2};
    // Braking against the full separation distance pins merging convoys: the lead hull's next turn can
    // take away the only free step just as the separation pass moves the next car back. Allow a little
    // compression in the braking calculation. ResolveCrowding still separates the actual hulls.
    private const float GroundFollowSpacing=.91f;
    private Vector2 TrafficStep(Unit unit,Vector2 desired,out bool following)
    {
        following=false;
        if(!VehicleFootprints||!SolidVehicle(unit))return desired;
        FindTrafficNeighbors(unit,2);
        var step=desired-unit.Position;
        bool groundRecovery=Rules.GroundTraffic&&!unit.Seaborne;
        if(groundRecovery)
        {
            float length=step.Length();
            if(length<.0001f)return desired;
            var heading=step/length;
            float available=length;
            foreach(var front in nearbyTraffic)
            {
                if(front==unit||front.Team!=unit.Team||!front.Ready||front.Building||!SolidVehicle(front)||front.Seaborne||
                    front.Path.Count==0||heading.Dot((front.Path[0]-front.Position).Normalized())<.65f)continue;
                var relative=front.Position-unit.Position;
                float ahead=relative.Dot(heading),side=relative.Cross(heading);
                float gap=(BaseBodyRadius(unit)+BaseBodyRadius(front))*GroundFollowSpacing;
                if(ahead<=0||side*side>=gap*gap)continue;
                available=Math.Min(available,Math.Max(0,ahead-MathF.Sqrt(gap*gap-side*side)));
            }
            // Follow the leader's line inside the lane. Waiting for space leaves the existing route intact.
            following=available<length;
            if(following)
            {
                step=heading*available;
                desired=unit.Position+step;
            }
        }
        bool Clear(Vector2 point)
        {
            if(!CanMoveTo(unit,point))return false;
            foreach(var other in nearbyTraffic)
            {
                if(other==unit||!other.Ready||other.Building||!SolidVehicle(other)||other.Seaborne!=unit.Seaborne)continue;
                if(Rules.SurfaceRecovery&&other.Team==unit.Team&&other.Path.Count>0&&unit.Path.Count>0&&
                    (unit.Goal-unit.Position).Normalized().Dot((other.Goal-other.Position).Normalized())>.5f)continue;
                float radius=BaseBodyRadius(unit)+BaseBodyRadius(other);
                float before=unit.Position.DistanceSquaredTo(other.Position),after=point.DistanceSquaredTo(other.Position);
                // Already overlapping spawns may move outward but never deeper through a neighbor.
                if(after<radius*radius-.0001f&&after<before+.000001f)return false;
            }
            return true;
        }
        if(Clear(desired))return desired;
        if(following)return unit.Position;
        // Recovery v1: ask the actual parked blocker to make room before trying
        // tangential steering. Otherwise a barely legal sideways step can repeat
        // forever and the idle hull never receives a yield request.
        if(Rules.SurfaceRecovery){YieldTo(unit,step);if(Clear(desired))return desired;}

        foreach(float angle in TrafficAngles)
        {
            var candidate=unit.Position+step.Rotated(angle);
            if(Clear(candidate))return candidate;
        }
        if(Rules.ResponsiveMovement)YieldTo(unit,step);
        return unit.Position;
    }
    // Revision 24: an idle friendly vehicle directly ahead of a blocked mover slides aside, away from the mover's
    // line, by at most the mover's own step. The mover waits this tick and passes on the next. Units in combat,
    // deployed artillery and anything with a route of its own are never displaced; the order is by id, so the
    // result is deterministic.
    private void YieldTo(Unit mover,Vector2 step)
    {
        if(step.LengthSquared()<1e-8f)return;
        var heading=step.Normalized();var desired=mover.Position+step;
        // Only the hull that actually stops the intended step makes way. Nudging any idle neighbour ahead moved the
        // wrong tank in a cluster, and the one in the way never moved, so the order looked ignored.
        Unit? blocker=null;float best=float.MinValue;
        foreach(var other in nearbyTraffic)
        {
            if(other==mover||!other.Ready||other.Building||!SolidVehicle(other)||other.Seaborne!=mover.Seaborne)continue;
            float radius=BaseBodyRadius(mover)+BaseBodyRadius(other);
            float before=mover.Position.DistanceSquaredTo(other.Position),after=desired.DistanceSquaredTo(other.Position);
            if(after>=radius*radius-.0001f||after>=before+.000001f)continue;
            float ahead=(other.Position-mover.Position).Normalized().Dot(heading);
            if(ahead>best||ahead==best&&blocker!=null&&other.Id<blocker.Id){best=ahead;blocker=other;}
        }
        if(blocker is {} parked)
        {
            if(!CanYield(parked,mover.Team))return;
            var offset=parked.Position-mover.Position;
            float side=heading.Cross(offset)>=0?1:-1;
            var aside=new Vector2(-heading.Y,heading.X)*side;
            float amount=Math.Max(step.Length(),.03f);
            if(Rules.SurfaceRecovery)
            {
                int budget=18;
                TryYieldChain(parked,mover,heading,amount,0,ref budget);
                return;
            }
            var next=parked.Position+(aside*.8f+heading*.2f).Normalized()*amount;
            if(!CanMoveTo(parked,next)){next=parked.Position-aside*amount;if(!CanMoveTo(parked,next))return;}
            parked.Position=next;
        }
    }
    private bool CanYield(Unit unit,int team)=>unit.Team==team&&!unit.Guarding&&unit.Path.Count==0&&!PathPending(unit)&&
        unit.Target<0&&(unit.Deployed<=0||Rules.GroundTraffic&&!unit.Seaborne&&unit.Cooldown<=0)&&(unit.CurrentAction==UnitAction.Hold||
            Rules.GroundTraffic&&unit.Source=="Rally"&&unit.CurrentAction==UnitAction.Move&&ReachedMovementDestination(unit));
    // Per-call scratch only: positions are the sole durable result. No new
    // timer/queue state is needed in snapshots, and recursion never crosses threads.
    private readonly int[] yieldChain=new int[7];
    private readonly List<(Unit Unit,Vector2 Position)> yieldDisplaced=new();
    private bool TryYieldChain(Unit subject,Unit pusher,Vector2 heading,float amount,int depth,ref int budget)
    {
        if(depth>=yieldChain.Length||budget--<=0||!CanYield(subject,pusher.Team))return false;
        bool transactional=Rules.GroundTraffic;
        if(transactional&&depth==0)yieldDisplaced.Clear();
        for(int i=0;i<depth;i++)if(yieldChain[i]==subject.Id)return false;
        yieldChain[depth]=subject.Id;
        var offset=subject.Position-pusher.Position;
        var aside=heading.Orthogonal()*(heading.Cross(offset)>=0?-1:1);
        var neighbours=SortedNeighborhood(CrowdBucket(subject.Position));
        for(int choice=0;choice<3;choice++)
        {
            var direction=choice==0?(aside*.8f+heading*.2f).Normalized():choice==1?-aside:heading;
            var candidate=subject.Position+direction*amount;
            if(!CanMoveTo(subject,candidate))continue;
            int checkpoint=yieldDisplaced.Count;
            bool clear=false;
            for(int attempt=0;attempt<3;attempt++)
            {
                Unit? blocker=null;
                foreach(var neighbour in neighbours)
                {
                    if(neighbour==subject||!neighbour.Ready||neighbour.Building||!SolidVehicle(neighbour)||neighbour.Seaborne!=subject.Seaborne)continue;
                    float radius=BaseBodyRadius(subject)+BaseBodyRadius(neighbour);
                    float before=subject.Position.DistanceSquaredTo(neighbour.Position),after=candidate.DistanceSquaredTo(neighbour.Position);
                    if(after<radius*radius-.0001f&&after<before+.000001f){blocker=neighbour;break;}
                }
                if(blocker==null){clear=true;break;}
                if(!TryYieldChain(blocker,subject,direction,amount,depth+1,ref budget))break;
            }
            if(clear)
            {
                if(transactional)yieldDisplaced.Add((subject,subject.Position));
                subject.Position=candidate;
                if(transactional&&depth==0)
                    foreach(var (unit,_) in yieldDisplaced)
                    {
                        if(unit.Kind is Kind.Artillery or Kind.Atlas)unit.Deployed=0;
                        if(StationaryArmorEnabled)unit.BraceTimer=0;
                    }
                return true;
            }
            for(int i=yieldDisplaced.Count-1;transactional&&i>=checkpoint;i--)
            {
                var (unit,position)=yieldDisplaced[i];
                unit.Position=position;
                yieldDisplaced.RemoveAt(i);
            }
        }
        return false;
    }
    private readonly HashSet<int> trafficMovers=new();
    private readonly List<Unit> crowdMobile=new();
    // Scratch for the rare call outside a tick; inside one the shared snapshot is used instead.
    private readonly HashSet<Vector2I> crowdBuildingCells=new();
    private void ResolveCrowding(float dt)
    {
        // Buildings are stationary throughout this phase. The tick's shared structure snapshot was dropped
        // by any structure destroyed in damage resolution, so this rebuilds it once for the whole pass.
        var structureSnapshot=StructureCellsOrCollect(crowdBuildingCells);
        // Reused buffer, sorted by id (ids are unique, so this is the stable OrderBy it replaces).
        var mobile=crowdMobile;mobile.Clear();
        foreach(var u in Units)if(u.Ready&&!u.Building)mobile.Add(u);
        mobile.Sort(static (left,right)=>left.Id.CompareTo(right.Id));
#if DIAGNOSTICS
        double gatherMs=0,pairMs=0;long crowdStarted=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        bool bodySpacing=VehicleFootprints&&Rules.BodySpacing;bool harvesterRightOfWay=Rules.HarvesterRightOfWay;
        for(int pass=0;pass<(VehicleFootprints?4:1);pass++)
        {
        if(VehicleFootprints)RebuildCrowdBuckets(solidOnly:pass>0);
        for(int i=0;i<mobile.Count;i++)
        {
        var a=mobile[i];
        // Later passes only separate pairs of solid vehicles. A non-solid unit
        // cannot produce a correction in these passes, so do not gather/sort its
        // neighbors. Keep the order and all four passes for eligible pairs.
        if(pass>0&&!SolidVehicle(a))continue;
        List<Unit> candidates;int first;
        if(VehicleFootprints){candidates=SortedNeighborhood(CrowdBucket(a.Position));first=FirstAbove(candidates,a.Id);}
        else {candidates=mobile;first=i+1;}
#if DIAGNOSTICS
        if(StepMeasured!=null){long now=System.Diagnostics.Stopwatch.GetTimestamp();gatherMs+=System.Diagnostics.Stopwatch.GetElapsedTime(crowdStarted,now).TotalMilliseconds;crowdStarted=now;}
#endif
        for(int j=first;j<candidates.Count;j++)
        {
            var b=candidates[j];if(b.Id<=a.Id)continue;if(a.Layer!=b.Layer||VehicleFootprints&&a.Seaborne!=b.Seaborne)continue;bool solid=VehicleFootprints&&SolidVehicle(a)&&SolidVehicle(b);if(pass>0&&!solid)continue;
            bool soft=!solid&&bodySpacing&&!a.Airborne&&!(a.Kind==Kind.Harvester&&b.Kind==Kind.Harvester&&(a.Path.Count>0||b.Path.Count>0))&&
                !(harvesterRightOfWay&&(HarvesterPassing(a,b)||HarvesterPassing(b,a)))&&
                !(Rules.GroundTraffic&&(InfantryPassing(a,b)||InfantryPassing(b,a)));
            // Revision 34 spreads vehicles only once both have stopped (parked, holding or firing in place): units on
            // the move keep the base spacing, so convoys still file through ramps and two-cell lanes as before.
            float spacing=solid?RestingBodyRadius(a,b)+RestingBodyRadius(b,a):soft?SoftSpacing(a,b):.7f;var offset=a.Position-b.Position;float distance=offset.Length();
            if(distance>=spacing)continue;
            // Stable symmetry breaking handles exactly coincident spawn/path endpoints.
            var direction=distance>.001f?offset/distance:Vector2.FromAngle(((a.Id*31+b.Id*17)&7)*MathF.PI/4);
            var correction=direction*(spacing-distance)*(solid?.5f:soft?Math.Min(.5f,dt*SoftSpacingRate):Math.Min(.5f,dt*3));
            // Aircraft may pass settled player aircraft without moving their formation slots.
            // Treating these as ground traffic blocks slower mixed-speed arrivals.
            if(a.Airborne&&b.Airborne&&(a.Path.Count==0&&a.Source=="Player"&&b.Path.Count>0||b.Path.Count==0&&b.Source=="Player"&&a.Path.Count>0))continue;
            // Soft spacing: a soldier or service vehicle steps out of a combat vehicle's way rather than
            // shoving the hull; only when it cannot (terrain, structure) are both moved by half.
            if(soft&&SoftYieldOrder(a)!=SoftYieldOrder(b))
            {
                var (mover,sign)=SoftYieldOrder(a)>SoftYieldOrder(b)?(b,-1f):(a,1f);
                if(Displace(mover,correction*(2*sign)))continue;
            }
            Displace(a,correction);Displace(b,-correction);
            // Opposing surface traffic otherwise reaches a stable nose-to-nose balance:
            // path motion and separation cancel indefinitely. Pass on opposite sides
            // of the shared route, without replacing either mission. Aircraft retain
            // their separate formation/overflight behavior.
            if(pass==0&&a.Team==b.Team&&!a.Airborne&&!b.Airborne&&trafficMovers.Contains(a.Id)&&trafficMovers.Contains(b.Id)&&a.Path.Count>0&&b.Path.Count>0)
            {
                var headingA=(a.Path[0]-a.Position).Normalized();var headingB=(b.Path[0]-b.Position).Normalized();
                if(headingA.Dot(headingB)<-.5f)
                {
                    var side=new Vector2(-direction.Y,direction.X)*Math.Min(.04f,dt*.9f);
                    if(!CanMoveTo(a,a.Position+side,structureSnapshot)||!CanMoveTo(b,b.Position-side,structureSnapshot))side=-side;
                    if(CanMoveTo(a,a.Position+side,structureSnapshot)&&CanMoveTo(b,b.Position-side,structureSnapshot))
                    {Displace(a,side);Displace(b,-side);}
                }
            }
        }
#if DIAGNOSTICS
        if(StepMeasured!=null){long now=System.Diagnostics.Stopwatch.GetTimestamp();pairMs+=System.Diagnostics.Stopwatch.GetElapsedTime(crowdStarted,now).TotalMilliseconds;crowdStarted=now;}
#endif
        }
        }
#if DIAGNOSTICS
        // Timing only: neighbour gathering and sorting against the pair loop, so a crowding change is judged on
        // the half it touches. Reported per tick like the other step phases.
        if(StepMeasured!=null){StepMeasured("crowdGather",gatherMs);StepMeasured("crowdPairs",pairMs);}
#endif
        bool Displace(Unit unit,Vector2 correction)
        {
            var next=unit.Position+correction;if(!CanMoveTo(unit,next,structureSnapshot))return false;
            if(unit.Kind is Kind.Artillery or Kind.Atlas&&correction.LengthSquared()>(VehicleFootprints?.000004f:.00000001f))unit.Deployed=0;
            if(StationaryArmorEnabled&&correction.LengthSquared()>(VehicleFootprints?.000004f:.00000001f))unit.BraceTimer=0;
            unit.Position=next;
            return true;
        }
    }
    // Soft body spacing. Before it, any pair involving a soldier, harvester or medic only kept 0.7 cells apart, so
    // a harvester could sit three quarters inside a tank and infantry stood inside hulls (OverlapAudit: depths up
    // to 0.76 of the combined body radius). They now keep the bodies at most a fifth overlapped: some overlap
    // remains, as in a crowd it should, but no unit is drawn inside another. The push is gentler than the solid
    // pass (a fifth of the gap per tick), so harvesters still filter through traffic instead of blocking it.
    internal const float SoftOverlapAllowance=.2f,SoftSpacingRate=6;
    internal float SoftSpacing(Unit a,Unit b)=>Math.Max(.7f,(RestingBodyRadius(a,b)+RestingBodyRadius(b,a))*(1-SoftOverlapAllowance));
    /// <summary>A unit's radius against a neighbour in the separation pass: the world radius once both have no route,
    /// the base radius while either is driving (revision 34 spreads stopped vehicles, not moving traffic).</summary>
    private float RestingBodyRadius(Unit unit,Unit other)=>unit.Path.Count==0&&other.Path.Count==0?BodyRadius(unit):BaseBodyRadius(unit);
    // Who steps aside in a soft pair: the lower order moves alone (soldiers and medics for harvesters, harvesters
    // for combat hulls). Two harvesters keep the old 0.7 cell rule while either is driving and are only spaced
    // once both stand (unloading, mining): spacing them on the move too cost a sixth of a six-player economy
    // at four minutes, because they queue through the same ore cells and refinery dock.
    // Revision 35: a harvester on its route is not held off a parked friendly hull. Soft spacing kept it 1.36 cells
    // from the hull's centre, which is wider than the two-cell lane between a factory and its neighbour: one tank
    // waiting at the factory exit stopped both harvesters for the rest of the match (FactionMatrixAudit, seat 1 on
    // the atlas maps: 800 credits earned in total). Against a stopped friendly vehicle the driving harvester keeps
    // the 0.7 cells every world had before soft spacing, squeezes past and is spaced again once it stops.
    private bool HarvesterPassing(Unit harvester,Unit hull)=>harvester.Kind==Kind.Harvester&&harvester.Path.Count>0&&
        SolidVehicle(hull)&&hull.Path.Count==0&&!AreHostile(harvester.Team,hull.Team);
    // A soldier using the open shoulder of a lane needs clearance to pass the same parked hull it can walk past
    // on a wider approach. Keep the ordinary floor separation until the soldier's route is finished.
    private bool InfantryPassing(Unit soldier,Unit hull)=>Content.IsInfantry(soldier.Kind)&&soldier.Path.Count>0&&
        SolidVehicle(hull)&&hull.Path.Count==0&&hull.Team==soldier.Team;
    private static int SoftYieldOrder(Unit unit)=>SolidVehicle(unit)?2:unit.Kind==Kind.Harvester?1:0;
}
