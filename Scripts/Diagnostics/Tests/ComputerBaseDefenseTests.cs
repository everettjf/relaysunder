using System;
using System.Linq;
using Godot;
namespace SignalFront;
public static class ComputerBaseDefenseTests
{
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){Time=100};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        var guard=sim.Spawn(1,Kind.Tank,new(21,11));
        var manual=sim.Spawn(1,Kind.Tank,new(21,12));sim.Order(manual,"hold",-1,manual.Position,"Player hold",true);
        var model=sim.Spawn(1,Kind.Tank,new(20,12));sim.Order(model,"hold",-1,model.Position,"Model guard");
        var raider=sim.Spawn(0,Kind.Infantry,new(17,10));sim.RefreshVision();
        sim.TickHybridAi();
        check(guard.Target==raider.Id&&guard.Source=="Rules"&&guard.Action=="attack","base defense: nearby guard intercepts visible raider before opening strike time");
        check(manual.Source=="Player"&&model.Source=="Ollama","base defense: player and model missions are preserved");
        int revision=guard.Revision;sim.Time+=.6f;sim.TickHybridAi();
        check(guard.Revision==revision,"base defense: unchanged contact does not churn revisions");
        check(!sim.Apply(guard.Id,revision-1,"hold",-1,"stale",true),"base defense: stale inference cannot overwrite interception");
        float hp=raider.Hp;var start=guard.Position;
        for(int i=0;i<90;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(guard.Position.DistanceTo(start)>.1f&&raider.Hp<hp,"base defense: interception actually moves and damages the raider");
        raider.Hp=0;sim.Time=120;sim.TickHybridAi();
        check(guard.Action=="hold"&&guard.Source=="Pending","base defense: early contact loss returns to staging");
        var second=sim.Spawn(0,Kind.Tank,new(18,10));sim.Time=200;sim.RefreshVision();sim.TickHybridAi();
        check(guard.Target==second.Id,"base defense: later incursion creates a new defense mission");
        // A hidden enemy still exists but must not retain a tracking order.
        second.Position=new(2,2);sim.RefreshVision();sim.Time+=.6f;sim.TickHybridAi();
        check(guard.Action=="advance"&&guard.Target==-1,"base defense: lost contact resumes strike without tracking hidden raider");
        var scout=sim.Spawn(0,Kind.Wisp,new(20,10));sim.Time+=.6f;sim.RefreshVision();revision=guard.Revision;sim.TickHybridAi();
        check(guard.Revision==revision,"base defense: unarmed aircraft does not distract ground guards");
        var third=sim.Spawn(0,Kind.Tank,new(18,10));sim.Time+=.6f;sim.RefreshVision();sim.ComputerEnabled=false;sim.TickHybridAi();
        check(guard.Revision==revision,"base defense: disabled computer does not redirect units");
    }
}
