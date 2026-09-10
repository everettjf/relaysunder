using System;
using System.Linq;
using Godot;
namespace SignalFront;
public static class RepairStandingOrdersTests
{
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.Units.RemoveAll(u=>!u.Building);
        var rover=sim.Spawn(0,Kind.Medic,new(8,8));var tank=sim.Spawn(0,Kind.Tank,new(10,8));tank.Hp-=18;
        var drone=sim.Spawn(0,Kind.Hornet,new(9,8));drone.Hp=1;
        sim.TickHybridAi();check(rover.Target==tank.Id&&rover.Source=="Rules","repair rules: select damaged ground ally, not aircraft");
        int revision=rover.Revision;sim.TickHybridAi();check(rover.Revision==revision,"repair rules: retain active repair without churn");
        float credits=sim.Teams[0].Credits;
        for(int i=0;i<90;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(tank.Hp==tank.MaxHp&&sim.Teams[0].Credits==credits-6&&rover.Action=="hold","repair rules: actual paid repair completes and returns to standby");
        tank.Hp-=18;sim.Order(rover,"hold",-1,rover.Position,"Player hold",true);sim.TickHybridAi();
        check(rover.Source=="Player","repair rules: manual hold overrides automatic support");
        rover.LockUntil=0;sim.Order(rover,"move",-1,new(7,8),"Model reposition");sim.TickHybridAi();
        check(rover.Source=="Ollama"&&rover.Action=="move","repair rules: preserve model positioning");
        int requestedRevision=rover.Revision;
        check(sim.Apply(rover.Id,requestedRevision,"hold",-1,"Model standby",true),"repair rules: accept model standby");
        sim.TickHybridAi();
        check(rover.Source=="Rules"&&rover.Action=="repair"&&rover.Target==tank.Id,"repair rules: model standby still provides local support");
        check(!sim.Apply(rover.Id,requestedRevision,"hold",-1,"Stale standby",true),"repair rules: stale model reply cannot undo new support");
        float beforeRepair=tank.Hp;float beforePayment=sim.Teams[0].Credits;
        for(int i=0;i<90;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(tank.Hp>beforeRepair&&sim.Teams[0].Credits<beforePayment,"repair rules: model standby results in actual paid healing");
        var designated=sim.Spawn(0,Kind.Tank,new(9,9));
        sim.Order(rover,"repair",designated.Id,designated.Position,"Model escort");tank.Hp-=18;
        sim.TickHybridAi();
        check(rover.Source=="Ollama"&&rover.Target==designated.Id,"repair rules: preserve explicit model escort despite nearby casualty");
        sim.Order(rover,"hold",-1,rover.Position,"Player hold",true);rover.LockUntil=0;
        sim.TickHybridAi();
        check(rover.Source=="Player"&&rover.Action=="hold","repair rules: player hold remains authoritative after lock expires");
        sim.Order(rover,"hold",-1,rover.Position,"Standby");rover.Source="Rules";
        tank.Position=new(12,8);tank.Hp=1;sim.TickHybridAi();
        check(rover.Target==tank.Id,"repair rules: distant reachable casualty acquired");
        for(int y=0;y<sim.Height;y++)sim.Rocks.Add(new Vector2I(10,y));
        var alternate=sim.Spawn(0,Kind.Tank,new(8,11));alternate.Hp-=20;
        sim.Time=rover.RepathAt;sim.TickHybridAi();
        check(rover.Target==alternate.Id,"repair rules: blocked active route switches to reachable casualty");
    }
}
