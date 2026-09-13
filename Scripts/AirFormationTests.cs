using Godot;
using System;
using System.Linq;
namespace SignalFront;
public static class AirFormationTests
{
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);
        var drones=Enumerable.Range(0,64).Select(i=>sim.Spawn(0,Kind.Wisp,new(4+i%8*.8f,4+i/8*.8f))).ToArray();
        var corner=sim.FormationSlots(drones,Vector2.Zero);
        check(corner.Count==64&&corner.Values.Distinct().Count()==64&&corner.Values.All(sim.InAirBounds),"air formation: full-cap swarm gets unique valid slots at map corner");
        var reversed=sim.FormationSlots(drones.Reverse().Concat(drones).ToArray(),Vector2.Zero);
        check(corner.All(pair=>reversed[pair.Key]==pair.Value),"air formation: assignment is stable under selection order and duplicate input");
        var destination=new Vector2(11.25f,10.2f);sim.Rocks.Add(Simulation.Cell(destination));
        check(sim.FormationSlots(new[]{drones[0]},destination)[drones[0].Id]==destination,"air formation: one aircraft retains exact fractional destination over rocks");
        var slots=sim.FormationSlots(drones,destination);
        foreach(var drone in drones)sim.Order(drone,"move",-1,slots[drone.Id],"Player swarm movement",true);
        for(int i=0;i<1200;i++)sim.Tick(1f/30);
        GD.Print("AIR_FORMATION_ARRIVAL "+System.Text.Json.JsonSerializer.Serialize(drones.Where(u=>u.Path.Count>0||u.Position.DistanceTo(slots[u.Id])>=.35f).Select(u=>new{u.Id,path=u.Path.Count,x=u.Position.X,y=u.Position.Y,gx=slots[u.Id].X,gy=slots[u.Id].Y,distance=u.Position.DistanceTo(slots[u.Id])})));
        check(drones.All(u=>u.Path.Count==0&&u.Position.DistanceTo(slots[u.Id])<.35f),"air formation: 64 aircraft complete actual flight into their assigned slots");
        check(drones.SelectMany((u,i)=>drones.Skip(i+1).Select(v=>u.Position.DistanceTo(v.Position))).Min()>.6f,"air formation: arriving swarm stays separated");
        foreach(var edge in new[]{Vector2.Zero,new Vector2(23.8f,19.8f)})
        {
            var edgeSlots=sim.FormationSlots(drones,edge);
            foreach(var drone in drones)sim.Order(drone,"move",-1,edgeSlots[drone.Id],"Player edge movement",true);
            for(int frame=0;frame<1500;frame++)sim.Tick(1f/30);
            check(drones.All(u=>sim.InAirBounds(u.Position)&&u.Path.Count==0&&u.Position.DistanceTo(edgeSlots[u.Id])<.35f),"air formation: full swarm completes edge-to-edge movement within bounds");
        }
        var airKinds=new[]{Kind.Kestrel,Kind.Hornet,Kind.Wisp,Kind.Skyhammer,Kind.Marauder,Kind.Lifter};
        for(int i=0;i<drones.Length;i++)drones[i].Kind=airKinds[i%airKinds.Length];
        var mixedSlots=sim.FormationSlots(drones,new Vector2(8,6));sim.Base(1).Hp=100000;
        foreach(var drone in drones)sim.Order(drone,"move",-1,mixedSlots[drone.Id],"Player mixed aircraft movement",true);
        for(int frame=0;frame<1500;frame++)sim.Tick(1f/30);
        GD.Print("MIXED_AIR_ARRIVAL "+System.Text.Json.JsonSerializer.Serialize(drones.Where(u=>u.Path.Count>0||u.Position.DistanceTo(mixedSlots[u.Id])>=.35f)
            .Select(u=>new{u.Id,kind=u.Kind.ToString(),u.Action,u.Reason,u.PassUntil,path=u.Path.Count,position=u.Position.ToString(),goal=u.Goal.ToString(),slot=mixedSlots[u.Id].ToString()})));
        check(drones.All(u=>u.Path.Count==0&&u.Position.DistanceTo(mixedSlots[u.Id])<.35f),"air formation: different aircraft speeds still complete a shared formation move");

    }
}
