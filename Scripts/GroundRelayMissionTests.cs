using Godot;
using System;
using System.Linq;
namespace SignalFront;
public static class GroundRelayMissionTests
{
    public static void Run(Action<bool,string> check)
    {
        Simulation Fixture()
        {
            var sim=new Simulation(expandedMap:false){Time=200,DiagnosticRelayAssault=true};sim.Rocks.Clear();sim.Units.RemoveAll(u=>!u.Building);
            sim.Teams[0].Credits=sim.Teams[1].Credits=0;
            sim.Spawn(1,Kind.Infantry,new(15,9));sim.Spawn(1,Kind.Rocket,new(15,10));
            sim.Spawn(1,Kind.Tank,new(16,9));sim.Spawn(1,Kind.Tank,new(16,10));sim.RefreshVision();return sim;
        }
        var sim=Fixture();var rifle=sim.Units.First(u=>u.Kind==Kind.Infantry);int old=rifle.Revision;
        sim.TickGroundStandingOrders();
        check(rifle.Action=="capture"&&rifle.Target==20000&&rifle.Path.Count>0&&
            sim.Units.Where(u=>u.Kind==Kind.Tank).All(u=>u.Action=="advance"&&u.Goal.DistanceTo(sim.RelayPosition)<3),
            "relay mission: capturers and ground escorts receive reachable central objectives");
        check(!sim.Apply(rifle.Id,old,"hold",-1,"stale tactics",true),"relay mission: old model result cannot cancel assignment");
        int revision=rifle.Revision;sim.TickGroundStandingOrders();
        check(rifle.Revision==revision,"relay mission: in-progress capture does not churn orders");
        sim=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        for(int i=0;i<1200&&sim.RelayOwner!=1;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        sim.TickHybridAi();
        check(sim.RelayOwner==1&&sim.Get(rifle.Id)!.Action=="hold"&&sim.Units.Where(u=>u.Kind==Kind.Tank).All(u=>u.Action=="advance"&&u.Goal==sim.Base(0).Position),
            "relay mission: saved team actually captures, garrisons infantry and advances armor");
        sim.RelayOwner=0;sim.TickGroundStandingOrders();
        check(sim.Get(rifle.Id)!.Action=="capture"&&sim.Get(rifle.Id)!.Target==20000,"relay mission: surviving garrison responds to ownership loss");
        var lost=Fixture();lost.TickGroundStandingOrders();
        foreach(var u in lost.Units.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket))u.Hp=0;
        lost.TickGroundStandingOrders();
        check(lost.Units.Where(u=>u.Kind==Kind.Tank).All(u=>u.Source=="Pending"&&u.Action=="hold"),
            "relay mission: surviving escorts regroup when all capturers are lost");
        var overridden=Fixture();overridden.TickGroundStandingOrders();var controlled=overridden.Units.First(u=>u.Kind==Kind.Infantry);
        overridden.Order(controlled,"hold",-1,controlled.Position,"Explicit model defense");overridden.RelayOwner=1;overridden.TickGroundStandingOrders();
        check(controlled.Source=="Ollama"&&controlled.Action=="hold","relay mission: capture completion preserves explicit model replacement");
    }
}
