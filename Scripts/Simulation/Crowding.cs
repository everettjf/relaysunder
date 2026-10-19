// Crowding.cs — 构建空间邻域、编队槽位与局部避让，减少单位拥堵。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：FormationSlots、RebuildCrowdBuckets、SortedNeighborhood、FindTrafficNeighbors、TrafficStep。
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
    private static bool SolidVehicle(Unit unit)=>!unit.Airborne&&!Content.IsInfantry(unit.Kind)&&unit.Kind is not (Kind.Harvester or Kind.Medic);
    public static float BodyRadius(Unit unit)=>Content.IsInfantry(unit.Kind)?.35f:unit.Airborne?.35f:unit.Seaborne?.75f:.85f;
    public Dictionary<int,Vector2> FormationSlots(Unit[] units,Vector2 center)
    {
        var remaining=units.Where(u=>u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne).DistinctBy(u=>u.Id).ToList();
        var slots=new Dictionary<int,Vector2>();
        var movingIds=units.Select(u=>u.Id).ToHashSet();
        bool ParkingClear(Unit unit,Vector2 point)=>!Rules.BattleUsability||
            !Units.Any(other=>other.Ready&&!other.Building&&!movingIds.Contains(other.Id)&&(other.Team==unit.Team||CanSee(unit.Team,other))&&other.Airborne==unit.Airborne&&
                other.Seaborne==unit.Seaborne&&other.Path.Count==0&&point.DistanceTo(other.Position)<BodyRadius(unit)+BodyRadius(other)+.15f)&&
            !Units.Any(other=>other.Ready&&other.Team==unit.Team&&other.Kind is Kind.Factory or Kind.Barracks or Kind.Shipyard&&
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
        float formationRadius=VehicleFootprints?Math.Max(6,MathF.Sqrt(remaining.Count)*remaining.Max(BodyRadius)*2):6;
        var candidates=Enumerable.Range(0,Width).SelectMany(x=>Enumerable.Range(0,Height).Select(y=>new Vector2(x,y)))
            .Where(p=>p.DistanceSquaredTo(center)<=formationRadius*formationRadius&&Walkable(Cell(p))).OrderBy(p=>p.DistanceSquaredTo(center)).ThenBy(p=>p.X).ThenBy(p=>p.Y);
        foreach(var candidate in candidates)
        {
            var unit=remaining.OrderBy(u=>u.Position.DistanceSquaredTo(candidate)).ThenBy(u=>u.Id)
                .FirstOrDefault(u=>ParkingClear(u,candidate)&&(!VehicleFootprints||!slots.Any(slot=>Get(slot.Key) is { } other&&!other.Airborne&&!other.Seaborne&&slot.Value.DistanceTo(candidate)<BodyRadius(u)+BodyRadius(other)+.05f))&&(Cell(u.Position)==Cell(candidate)||FindPath(u.Position,candidate).Count>0));
            if(unit==null)continue;
            slots[unit.Id]=candidate;remaining.Remove(unit);if(remaining.Count==0)break;
        }
        if(Rules.ResponsiveMovement)FillFormationFromFarSide(units,center,slots);
        return slots;
    }
    // Revision 24. The nearest unit used to take the slot nearest the click, so the front of the column parked in
    // the middle and everyone behind it had to find a way around parked hulls - which the body-aware planner treats
    // as 1.85-tile discs, sealing the inner slots once the outer ring filled. Twenty tanks crossing open ground
    // left fourteen circling after fifty seconds. The same set of slots is now handed out so that the first to
    // arrive take the far rows and later arrivals fill in behind, matched left-to-right within each row so paths
    // do not cross. Any pairing the terrain cannot route falls back to the original assignment.
    private void FillFormationFromFarSide(Unit[] units,Vector2 center,Dictionary<int,Vector2> slots)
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
            if(Cell(unit.Position)!=Cell(proposal[unit.Id])&&FindPath(unit.Position,proposal[unit.Id]).Count==0)return;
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
    private Vector2 TrafficStep(Unit unit,Vector2 desired)
    {
        if(!VehicleFootprints||!SolidVehicle(unit))return desired;
        FindTrafficNeighbors(unit,2);
        var step=desired-unit.Position;
        bool Clear(Vector2 point)
        {
            if(!CanMoveTo(unit,point))return false;
            foreach(var other in nearbyTraffic)
            {
                if(other==unit||!other.Ready||other.Building||!SolidVehicle(other)||other.Seaborne!=unit.Seaborne)continue;
                float radius=BodyRadius(unit)+BodyRadius(other);
                float before=unit.Position.DistanceSquaredTo(other.Position),after=point.DistanceSquaredTo(other.Position);
                // Already overlapping spawns may move outward but never deeper through a neighbor.
                if(after<radius*radius-.0001f&&after<before+.000001f)return false;
            }
            return true;
        }
        if(Clear(desired))return desired;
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
            float radius=BodyRadius(mover)+BodyRadius(other);
            float before=mover.Position.DistanceSquaredTo(other.Position),after=desired.DistanceSquaredTo(other.Position);
            if(after>=radius*radius-.0001f||after>=before+.000001f)continue;
            float ahead=(other.Position-mover.Position).Normalized().Dot(heading);
            if(ahead>best||ahead==best&&blocker!=null&&other.Id<blocker.Id){best=ahead;blocker=other;}
        }
        foreach(var other in blocker==null?Array.Empty<Unit>():new[]{blocker})
        {
            if(other.Team!=mover.Team)continue;
            if(other.Path.Count>0||PathPending(other)||other.Target>=0||other.Deployed>0||other.CurrentAction is not UnitAction.Hold)continue;
            var offset=other.Position-mover.Position;
            float side=heading.Cross(offset)>=0?1:-1;
            var aside=new Vector2(-heading.Y,heading.X)*side;
            float amount=Math.Max(step.Length(),.03f);
            var next=other.Position+(aside*.8f+heading*.2f).Normalized()*amount;
            if(!CanMoveTo(other,next)){next=other.Position-aside*amount;if(!CanMoveTo(other,next))continue;}
            other.Position=next;
            return;
        }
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
            var b=candidates[j];if(b.Id<=a.Id)continue;if(a.Layer!=b.Layer||VehicleFootprints&&a.Seaborne!=b.Seaborne)continue;bool solid=VehicleFootprints&&SolidVehicle(a)&&SolidVehicle(b);if(pass>0&&!solid)continue;float spacing=solid?BodyRadius(a)+BodyRadius(b):.7f;var offset=a.Position-b.Position;float distance=offset.Length();
            if(distance>=spacing)continue;
            // Stable symmetry breaking handles exactly coincident spawn/path endpoints.
            var direction=distance>.001f?offset/distance:Vector2.FromAngle(((a.Id*31+b.Id*17)&7)*MathF.PI/4);
            var correction=direction*(spacing-distance)*(solid?.5f:Math.Min(.5f,dt*3));
            // Aircraft may pass settled player aircraft without moving their formation slots.
            // Treating these as ground traffic blocks slower mixed-speed arrivals.
            if(a.Airborne&&b.Airborne&&(a.Path.Count==0&&a.Source=="Player"&&b.Path.Count>0||b.Path.Count==0&&b.Source=="Player"&&a.Path.Count>0))continue;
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
        void Displace(Unit unit,Vector2 correction)
        {
            var next=unit.Position+correction;if(!CanMoveTo(unit,next,structureSnapshot))return;
            if(unit.Kind is Kind.Artillery or Kind.Atlas&&correction.LengthSquared()>(VehicleFootprints?.000004f:.00000001f))unit.Deployed=0;
            if(StationaryArmorEnabled&&correction.LengthSquared()>(VehicleFootprints?.000004f:.00000001f))unit.BraceTimer=0;
            unit.Position=next;
        }
    }
}
