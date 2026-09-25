using System;
using System.Linq;
using Godot;
namespace SignalFront;
public static class ModelMiningRecoveryTests
{
    public static void Run(Action<bool,string> check)
    {
        (Simulation sim,Unit miner) Fixture()
        {
            var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};
            sim.Rocks.Clear();sim.Water.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            sim.Spawn(0,Kind.Refinery,sim.Ores[0].Position+Vector2.Left*2);
            var miner=sim.Spawn(0,Kind.Harvester,sim.Base(0).Position+Vector2.Down*2);
            sim.RefreshVision();sim.Order(miner,"retreat",-1,miner.Position,"Model safety retreat");miner.LastDecisionAt=sim.Time;
            return(sim,miner);
        }
        var a=Fixture();a.sim.Time=239;a.sim.TickHybridAi();
        check(a.miner.Source=="Ollama"&&a.miner.Action=="retreat","model mining: fresh retreat retains its grace period");
        a.sim.Time=241;int revision=a.miner.Revision;a.sim.TickHybridAi();
        check(a.miner.Action=="harvest"&&a.miner.Source=="Economy","model mining: safe expired retreat resumes local mining without a model response");
        check(!a.sim.Apply(a.miner.Id,revision,"hold",-1,"Late provider reply",true),"model mining: local recovery invalidates old provider reply");
        int earned=a.sim.Teams[0].Earned;
        for(int i=0;i<900;i++){a.sim.TickHybridAi();a.sim.Tick(1f/30);}
        check(a.sim.Teams[0].Earned>earned,"model mining: resumed miner completes a paid delivery");
        var b=Fixture();b.sim.Order(b.miner,"retreat",-1,b.miner.Position,"Manual safety retreat",true);b.sim.Time=250;b.sim.TickHybridAi();
        check(b.miner.Action=="retreat"&&b.miner.Source=="Player","model mining: player retreat is not overridden by expiry");
        var c=Fixture();c.sim.Spawn(1,Kind.Tank,c.miner.Position+Vector2.Right*2);c.sim.RefreshVision();c.sim.Time=250;c.sim.TickHybridAi();
        check(c.miner.Action=="retreat","model mining: current incoming threat prevents return to mining");
        var standby=Fixture();standby.sim.Order(standby.miner,"hold",-1,standby.miner.Position,"Model standby");
        standby.sim.Time=239;standby.sim.TickHybridAi();
        check(standby.miner.Source=="Ollama"&&standby.miner.Action=="hold","model mining: fresh standby is preserved");
        standby.sim.Time=241;standby.sim.TickHybridAi();
        check(standby.miner.Source=="Economy"&&standby.miner.Action=="harvest","model mining: expired standby resumes local mining without a provider");
    }
}
