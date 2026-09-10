using System;
namespace SignalFront;
public static class CoreAlertTests
{
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};var alert=new CoreDamageAlert();
        check(!alert.Update(sim)&&!alert.Visible(sim),"core alert: opening state is silent");
        sim.Time=1;sim.Base(1).Hp-=50;
        check(!alert.Update(sim)&&!alert.Visible(sim),"core alert: enemy damage cannot reveal an alarm");
        sim.Base(0).Hp-=20;
        check(alert.Update(sim)&&alert.Visible(sim),"core alert: own damage triggers visible warning and sound");
        sim.Time=3;sim.Base(0).Hp-=20;
        check(!alert.Update(sim)&&alert.Visible(sim),"core alert: repeated damage refreshes display without sound spam");
        sim.Time=10;sim.Base(0).Hp+=10;
        check(!alert.Update(sim)&&!alert.Visible(sim),"core alert: repair does not trigger and old warning expires");
        sim.Time=14;sim.Base(0).Hp-=20;
        check(alert.Update(sim),"core alert: later attack can sound again");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(!alert.Update(restored)&&!alert.Visible(restored),"core alert: loaded damaged core starts without false warning");
        restored.Finished=true;restored.Base(0).Hp=0;
        check(!alert.Update(restored)&&!alert.Visible(restored),"core alert: match result supersedes core warning");
    }
}
