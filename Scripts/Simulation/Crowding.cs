// Crowding.cs — 构建空间邻域、编队槽位与局部避让，减少单位拥堵。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：FormationSlots、RebuildCrowdBuckets、FindTrafficNeighbors、TrafficStep。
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
    private static bool SolidVehicle(Unit unit)=>!unit.Airborne&&unit.Kind is not (Kind.Infantry or Kind.Rocket or Kind.Harvester or Kind.Medic);
    public static float BodyRadius(Unit unit)=>unit.Kind is Kind.Infantry or Kind.Rocket?.35f:unit.Airborne?.35f:unit.Seaborne?.75f:.85f;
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
        return slots;
    }
    internal bool BodyAwareRoute(Unit unit)=>Rules.ProductionSpacing&&unit.Source=="Rally"||
        Rules.BattleUsability&&unit.Source=="Player"&&unit.Action is "move" or "advance";
    private readonly Dictionary<Vector2I,List<Unit>> crowdBuckets=new();
    private readonly List<Unit> nearbyTraffic=new();
    private static Vector2I CrowdBucket(Vector2 point)=>new((int)MathF.Floor(point.X/2),(int)MathF.Floor(point.Y/2));
    private void RebuildCrowdBuckets()
    {
        foreach(var bucket in crowdBuckets.Values)bucket.Clear();
        foreach(var unit in Units)
        {
            if(!unit.Ready||unit.Building)continue;
            var key=CrowdBucket(unit.Position);
            if(!crowdBuckets.TryGetValue(key,out var bucket))crowdBuckets[key]=bucket=new();
            bucket.Add(unit);
        }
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
        return unit.Position;
    }
    private readonly HashSet<int> trafficMovers=new();
    private readonly HashSet<Vector2I> crowdBuildingCells=new();
    private void ResolveCrowding(float dt)
    {
        // Buildings are stationary throughout this phase. Rebuild after damage
        // resolution every tick, including newly built and newly destroyed sites;
        // never reuse this snapshot for ordinary movement or the next tick.
        crowdBuildingCells.Clear();
        foreach(var building in Units)
            if(building.Alive&&building.Building)crowdBuildingCells.Add(Cell(building.Position));
        var mobile=Units.Where(u=>u.Ready&&!u.Building).OrderBy(u=>u.Id).ToArray();
        for(int pass=0;pass<(VehicleFootprints?4:1);pass++)
        {
        if(VehicleFootprints)RebuildCrowdBuckets();
        for(int i=0;i<mobile.Length;i++)
        {
        var a=mobile[i];
        // Later passes only separate pairs of solid vehicles. A non-solid unit
        // cannot produce a correction in these passes, so do not gather/sort its
        // neighbors. Keep the order and all four passes for eligible pairs.
        if(pass>0&&!SolidVehicle(a))continue;
        if(VehicleFootprints){FindTrafficNeighbors(a,2);nearbyTraffic.Sort((left,right)=>left.Id.CompareTo(right.Id));}
        else {nearbyTraffic.Clear();nearbyTraffic.AddRange(mobile.Skip(i+1));}
        for(int j=0;j<nearbyTraffic.Count;j++)
        {
            var b=nearbyTraffic[j];if(b.Id<=a.Id)continue;if(a.Layer!=b.Layer||VehicleFootprints&&a.Seaborne!=b.Seaborne)continue;bool solid=VehicleFootprints&&SolidVehicle(a)&&SolidVehicle(b);if(pass>0&&!solid)continue;float spacing=solid?BodyRadius(a)+BodyRadius(b):.7f;var offset=a.Position-b.Position;float distance=offset.Length();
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
                    if(!CanMoveTo(a,a.Position+side,crowdBuildingCells)||!CanMoveTo(b,b.Position-side,crowdBuildingCells))side=-side;
                    if(CanMoveTo(a,a.Position+side,crowdBuildingCells)&&CanMoveTo(b,b.Position-side,crowdBuildingCells))
                    {Displace(a,side);Displace(b,-side);}
                }
            }
        }
        }
        }
        void Displace(Unit unit,Vector2 correction)
        {
            var next=unit.Position+correction;if(!CanMoveTo(unit,next,crowdBuildingCells))return;
            if(unit.Kind is Kind.Artillery or Kind.Atlas&&correction.LengthSquared()>(VehicleFootprints?.000004f:.00000001f))unit.Deployed=0;
            if(StationaryArmorEnabled&&correction.LengthSquared()>(VehicleFootprints?.000004f:.00000001f))unit.BraceTimer=0;
            unit.Position=next;
        }
    }
}
