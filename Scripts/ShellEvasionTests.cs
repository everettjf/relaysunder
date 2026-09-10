using System;
using System.Linq;
using Godot;
namespace SignalFront;
public static class ShellEvasionTests
{
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.Units.RemoveAll(u=>!u.Building);
        var tactical=sim.Spawn(0,Kind.Infantry,new(8,8));tactical.AiLevel=1;
        var basic=sim.Spawn(0,Kind.Infantry,new(8,12));basic.AiLevel=0;
        var manual=sim.Spawn(0,Kind.Infantry,new(12,8));
        sim.Order(manual,"hold",-1,manual.Position,"Player hold",true);
        foreach(var unit in new[]{tactical,basic,manual})sim.Shells.Add(new(1,new(16,8),unit.Position,0,1.2f));
        sim.RefreshVision();int old=tactical.Revision;sim.TickHybridAi();
        check(tactical.Action=="retreat"&&tactical.Source=="Rules","shell evasion: tactical unit reacts to visible impact");
        check(basic.Action=="hold"&&manual.Source=="Player","shell evasion: basic level and manual control are respected");
        check(!sim.Apply(tactical.Id,old,"hold",-1,"stale",true),"shell evasion: stale reply cannot cancel dodge");
        int revision=tactical.Revision;sim.TickHybridAi();
        check(tactical.Revision==revision,"shell evasion: active dodge does not churn orders");
        for(int i=0;i<40;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(tactical.Hp==tactical.MaxHp&&basic.Hp<basic.MaxHp&&manual.Hp<manual.MaxHp,"shell evasion: actual movement avoids damage while stationary units are hit");
        var siege=new Simulation(expandedMap:false){ComputerEnabled=false};siege.Rocks.Clear();siege.Units.RemoveAll(u=>!u.Building);
        var battery=siege.Spawn(0,Kind.Artillery,new(8,10));
        siege.Spawn(0,Kind.Wisp,new(11,10));
        var tower=siege.Spawn(1,Kind.PhotonArray,new(14,10));
        siege.Spawn(1,Kind.PowerPlant,new(18,15));siege.RefreshVision();
        for(int i=0;i<660;i++)siege.Tick(1f/30);
        check(!tower.Alive&&battery.Hp==battery.MaxHp,"siege counter: scouted artillery destroys powered photon array outside beam range");
        var mining=new Simulation(expandedMap:false){ComputerEnabled=false};mining.Rocks.Clear();
        var miner=mining.Units.First(u=>u.Team==0&&u.Kind==Kind.Harvester);
        miner.AiLevel=1;miner.Position=new(2,4);miner.Path.Clear();miner.Cargo=80;
        mining.Spawn(0,Kind.Refinery,new(2,6));mining.RefreshVision();
        mining.Shells.Add(new(1,new(8,4),miner.Position,0,1.2f));mining.TickHybridAi();
        check(miner.Action=="retreat"&&miner.Cargo==80,"shell evasion: miner retains cargo during dodge");
        mining=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(mining.Snapshot())));
        miner=mining.Get(miner.Id)!;
        for(int i=0;i<900;i++){mining.TickHybridAi();mining.Tick(1f/30);}
        check(miner.Action=="harvest"&&miner.Source=="Economy"&&mining.Teams[0].Earned>0,"shell evasion: saved miner resumes work and delivers cargo without model");
        var attack=new Simulation(expandedMap:false){Time=200};attack.Rocks.Clear();attack.Units.RemoveAll(u=>!u.Building);
        var raider=attack.Spawn(1,Kind.Tank,new(12,10));
        attack.Order(raider,"advance",-1,attack.Base(0).Position,"Standing mission");raider.Source="Rules";
        attack.Shells.Add(new(0,new(6,10),raider.Position,200,201.2f));attack.RefreshVision();attack.TickHybridAi();
        check(raider.ResumeGroundAdvance&&raider.Action=="retreat","shell evasion: standing ground mission is remembered");
        attack=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(attack.Snapshot())));raider=attack.Get(raider.Id)!;
        attack.ComputerEnabled=false;
        for(int i=0;i<90;i++){attack.TickHybridAi();attack.Tick(1f/30);}
        attack.ComputerEnabled=true;attack.TickHybridAi();
        check(raider.Action=="advance"&&!raider.ResumeGroundAdvance,"shell evasion: saved strike mission resumes after dodge");
        raider.ResumeGroundAdvance=true;attack.Order(raider,"hold",-1,raider.Position,"Player hold",true);
        check(!raider.ResumeGroundAdvance,"shell evasion: explicit new order cancels pending mission resume");
    }
}
