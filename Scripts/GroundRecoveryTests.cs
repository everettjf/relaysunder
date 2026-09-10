using System;
using System.Linq;
using Godot;
namespace SignalFront;
public static class GroundRecoveryTests
{
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){Time=200};sim.Rocks.Clear();sim.Units.RemoveAll(u=>!u.Building);
        var soldiers=Enumerable.Range(0,4).Select(i=>sim.Spawn(1,Kind.Tank,new(18+i%2,10+i/2))).ToArray();
        foreach(var u in soldiers){sim.Order(u,"retreat",-1,u.Position,"Emergency: critical health under threat");u.Source="Rules";u.Path.Clear();u.Hp=u.MaxHp*.3f;}
        sim.TickHybridAi();check(soldiers.All(u=>u.Action=="retreat"),"ground recovery: damaged survivors keep recovering");
        foreach(var u in soldiers)u.Hp=u.MaxHp;
        sim=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        soldiers=soldiers.Select(u=>sim.Get(u.Id)!).ToArray();sim.TickHybridAi();
        check(soldiers.All(u=>u.Action=="hold"&&u.Source=="Pending"),"ground recovery: restored repaired survivors rejoin staging");
        sim.TickHybridAi();check(soldiers.All(u=>u.Action=="advance"),"ground recovery: recovered squad resumes real strike mission");
        var rover=sim.Spawn(1,Kind.Medic,new(20,12));sim.Order(rover,"retreat",-1,rover.Position,"Emergency: evade incoming artillery");rover.Source="Rules";rover.Path.Clear();
        soldiers[0].Position=new(19,12);soldiers[0].Hp=soldiers[0].MaxHp*.5f;
        sim.TickHybridAi();sim.TickHybridAi();
        check(rover.Action=="repair"&&rover.Target==soldiers[0].Id,"ground recovery: recovered rover resumes repair work");
        var player=sim.Spawn(0,Kind.Tank,new(3,10));sim.Order(player,"retreat",-1,player.Position,"Emergency recovery");player.Source="Rules";player.Path.Clear();sim.TickHybridAi();
        check(player.Action=="hold"&&player.Source=="Rules","ground recovery: player unit awaits orders instead of attacking automatically");
        sim.Order(player,"retreat",-1,player.Position,"Player retreat",true);player.Path.Clear();sim.TickHybridAi();
        check(player.Action=="retreat"&&player.Source=="Player","ground recovery: explicit player retreat remains untouched");
    }
}
