using Godot;
using System;
namespace SignalFront;
public static class MissileStandingOrdersTests
{
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
        var carrier=sim.Spawn(0,Kind.Atlas,new(6,8));var power=sim.Spawn(1,Kind.PowerPlant,new(14,8));
        var infantry=sim.Spawn(1,Kind.Infantry,new(10,8));var eye=sim.Spawn(0,Kind.Wisp,new(13,8));
        sim.RefreshVision();sim.TickHybridAi();
        check(carrier.Source=="Rules"&&carrier.Target==power.Id,"local missile battery prefers visible infrastructure over nearby infantry");
        int revision=carrier.Revision;sim.TickHybridAi();check(carrier.Revision==revision,"missile battery retains valid target without revision churn");
        var start=carrier.Position;
        for(int i=0;i<65;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(sim.Shells.Exists(s=>s.CruiseMissile)&&carrier.Position==start,"local missile battery launches from stand-off position without advancing");
        power.Position=new(18,8);infantry.Hp=0;sim.RefreshVision();sim.TickHybridAi();
        check(carrier.Action=="hold"&&carrier.Goal==carrier.Position,"out-of-range target does not lure local missile carrier forward");
        power.Position=new(14,8);sim.RefreshVision();sim.TickHybridAi();eye.Hp=0;sim.RefreshVision();sim.TickHybridAi();
        check(carrier.Action=="hold"&&carrier.Target==-1,"missile battery relinquishes target when spotter vision is lost");
        sim.Order(carrier,"move",-1,new(7,10),"Player reposition",true);revision=carrier.Revision;sim.TickHybridAi();
        check(carrier.Source=="Player"&&carrier.Revision==revision,"manual carrier reposition retains priority");
        carrier.LockUntil=0;sim.Order(carrier,"advance",-1,sim.Base(1).Position,"Model maneuver");revision=carrier.Revision;sim.TickHybridAi();
        check(carrier.Source=="Ollama"&&carrier.Revision==revision,"explicit model carrier maneuver retains priority");
        var group=new Simulation(expandedMap:false){Time=200};group.MutableUnits.RemoveAll(u=>!u.Building);group.Rocks.Clear();
        var battery=group.Spawn(1,Kind.Atlas,new(16,10));
        for(int i=0;i<4;i++)group.Spawn(1,Kind.Tank,new(16+i*.3f,11));
        group.TickGroundStandingOrders();
        check(battery.Action=="hold"&&battery.Source=="Pending","computer ground assault does not absorb stand-off missile battery");
    }
}
