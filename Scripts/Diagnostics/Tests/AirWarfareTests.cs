// AirWarfareTests.cs — 回归验证：实现空军目标、编队、出厂与空地战斗相关规则。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：实现空军目标、编队、出厂与空地战斗相关规则。</summary>
public static class AirWarfareTests
{
    /// <summary>回归验证：实现空军目标、编队、出厂与空地战斗相关规则；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Teams[0].Credits=5000;
        check(sim.BuildRequirement(0,Kind.DroneBay)=="Requires completed barracks.","drone bay has tech prerequisite");
        sim.Spawn(0,Kind.Barracks,new(4,14));sim.Spawn(0,Kind.PowerPlant,new(2,15));
        var bay=sim.Spawn(0,Kind.DroneBay,new(6,6));
        bay.Rally=new(11,10);sim.Rocks.Add(new(11,10));
        foreach(var direction in new[]{Vector2.Right,Vector2.Left,Vector2.Up,Vector2.Down})sim.Rocks.Add(Simulation.Cell(bay.Position+direction*1.2f));
        check(sim.Enqueue(0,Kind.Wisp,bay.Id,out _),"Wisp enters drone bay production queue");
        for(int i=0;i<270;i++)sim.Tick(1f/30);
        var wisp=sim.Units.SingleOrDefault(u=>u.Kind==Kind.Wisp);
        check(wisp!=null&&wisp.Airborne&&!wisp.Armed,"air production exits over blocked ground terrain");
        if(wisp==null)return;
        check(wisp.Goal==bay.Rally&&wisp.Path.Count>0,"newly produced Wisp receives airborne rally over rock terrain");
        wisp.Position=new(10,10);sim.Rocks.Add(new(11,10));
        sim.Order(wisp,"move",-1,new(12,10),"test",true);
        for(int i=0;i<45;i++)sim.Tick(1f/30);
        check(wisp.Position.DistanceTo(new(12,10))<.1f,"Wisp flies directly across rock terrain");
        check(sim.FormationSlots(new[]{wisp},new(11,10)).ContainsKey(wisp.Id),"air group movement can select a rock-covered destination");
        check(!sim.FormationSlots(new[]{wisp},new(-1,10)).ContainsKey(wisp.Id),"air formation rejects off-map destination");
        check(sim.CanSetRally(bay,new(11,10))&&!sim.CanSetRally(bay,new(-.1f,10)),"drone rally permits rock terrain and rejects fractional off-map coordinates");
        var groundProducer=sim.Units.First(u=>u.Kind==Kind.Barracks);
        check(!sim.CanSetRally(groundProducer,new(11,10)),"ground producer rally still rejects rock terrain");
        var groundMover=sim.Spawn(0,Kind.Infantry,new(9,10));
        var mixed=sim.FormationSlots(new[]{wisp,groundMover},new(11,10));
        check(mixed[wisp.Id]==new Vector2(11,10)&&mixed.TryGetValue(groundMover.Id,out var groundSlot)&&sim.Walkable(Simulation.Cell(groundSlot)),"mixed formation gives air exact rock destination and ground reachable terrain");
        wisp.Position=new(10,10);sim.RefreshVision();
        check(sim.IsVisible(0,new(12,10)),"air scout reveals terrain beyond rock obstruction");
        check(!sim.CanSee(1,wisp),"distant enemy does not gain vision from allied drone");
        wisp.LockUntil=0;
        check(sim.Apply(wisp.Id,wisp.Revision,"scout",30001,"test",true)&&wisp.Goal==new Vector2(8,4),"Wisp accepts public sector scout mission");
        check(!sim.Apply(wisp.Id,wisp.Revision,"scout",sim.Base(1).Id,"test",true)&&!sim.Apply(wisp.Id,wisp.Revision,"capture",20000,"test",true),"Wisp rejects entity-id scout targets and capture");
        wisp.Source="Pending";wisp.Hp=10;
        var batch=AiScheduling.Next(sim,true);
        check(batch.Length>0&&batch.All(u=>u.Airborne==batch[0].Airborne),"adaptive batches separate air reconnaissance from ground roles");
        var save=sim.Snapshot();var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(save)));
        check(restored.Get(wisp.Id) is {Kind:Kind.Wisp,Action:"scout",Airborne:true}&&restored.Get(bay.Id)?.Kind==Kind.DroneBay,"aircraft mission and producer survive version-two save restore");
        var legacy=new Simulation(expandedMap:false){ComputerEnabled=false}.Snapshot();legacy.Version=1;
        check(Simulation.Restore(SaveGame.Decode(SaveGame.Encode(legacy))).MobileCount(0)==3,"version-one ground save remains loadable");
        sim.Order(wisp,"hold",-1,wisp.Position,"test",true);
        sim.Rocks.Remove(new(11,10));
        var sentinel=sim.Spawn(1,Kind.Sentinel,new(12,10));sim.RefreshVision();float hp=wisp.Hp;
        sim.Tick(.1f);
        check(wisp.Hp<hp&&sentinel.Armed&&Content.Get(sentinel.Kind).Targets==CombatLayer.Air,"Sentinel detects and damages visible nearby Wisp");
        var defender=new Simulation(expandedMap:false){Time=200};defender.Teams[1].Credits=1000;
        defender.Spawn(1,Kind.PowerPlant,new(20,13));defender.Spawn(1,Kind.Refinery,new(18,13));
        defender.Spawn(1,Kind.Barracks,new(18,10));defender.Spawn(1,Kind.Factory,new(21,7));
        var intruder=defender.Spawn(0,Kind.Wisp,new(2,2));defender.RefreshVision();defender.Tick(.1f);
        check(!defender.Units.Any(u=>u.Team==1&&u.Kind==Kind.Sentinel),"computer does not build reactive anti-air from hidden drone knowledge");
        defender.Teams[1].Credits=2000;intruder.Position=new(18,7);defender.RefreshVision();
        for(int i=0;i<180;i++)defender.Tick(1f/30);
        check(defender.Units.Any(u=>u.Team==1&&u.Kind==Kind.Sentinel),"computer builds anti-air after observing an airborne intruder");
        var ground=sim.Spawn(0,Kind.Tank,new(12,11));
        check(Combat.Damage(sentinel,ground)==0,"Sentinel cannot damage ground armor");
        foreach(var difficulty in Enum.GetValues<OpponentDifficulty>())
        {
            var computer=new Simulation(expandedMap:false){Time=120,Difficulty=difficulty};computer.Teams[1].Credits=5000;
            computer.Spawn(1,Kind.PowerPlant,new(20,13));computer.Spawn(1,Kind.Refinery,new(18,13));
            computer.Spawn(1,Kind.Barracks,new(18,10));computer.Spawn(1,Kind.Factory,new(21,7));
            computer.Spawn(1,Kind.Harvester,new(20,11));
            for(int i=0;i<1800;i++)computer.Tick(1f/30);
            int expected=difficulty==OpponentDifficulty.Relaxed?1:2;
            check(computer.Units.Any(u=>u.Team==1&&u.Kind==Kind.DroneBay)&&computer.CountWithQueues(1,Kind.Wisp)==expected,$"{difficulty} computer builds and caps recon production including queues");
            check(computer.ReservedMobileCount(1)<=Difficulties.Get(difficulty).ArmyTarget,$"{difficulty} recon respects total army budget");
            check(computer.CountWithQueues(1,Kind.Hornet)>0&&computer.CountWithQueues(1,Kind.Hornet)<=expected,$"{difficulty} computer produces bounded attack drones after opening phase");
        }
        var poor=new Simulation(expandedMap:false){Time=120};poor.Teams[1].Credits=400;
        poor.Spawn(1,Kind.PowerPlant,new(20,13));poor.Spawn(1,Kind.Refinery,new(18,13));
        poor.Spawn(1,Kind.Barracks,new(18,10));poor.Spawn(1,Kind.Factory,new(21,7));
        poor.Spawn(1,Kind.Harvester,new(20,11));poor.Spawn(1,Kind.DroneBay,new(18,7));
        poor.Tick(.1f);
        check(poor.CountWithQueues(1,Kind.Wisp)==0,"computer does not spend recovery reserve on reconnaissance");
        var recovery=new Simulation(expandedMap:false){Time=120};recovery.Teams[1].Credits=0;
        recovery.Spawn(1,Kind.PowerPlant,new(20,13));var refinery=recovery.Spawn(1,Kind.Refinery,new(18,13));
        foreach(var miner in recovery.Units.Where(u=>u.Team==1&&u.Kind==Kind.Harvester))miner.Hp=0;
        var salvageBay=recovery.Spawn(1,Kind.DroneBay,new(18,7));
        recovery.Spawn(1,Kind.Sentinel,new(21,7));
        recovery.Tick(.1f);
        check(!salvageBay.Alive&&refinery.Queue.Any(q=>q.Kind==Kind.Harvester)&&recovery.CountWithQueues(1,Kind.Wisp)==0,"computer salvages air infrastructure to replace its last miner");
        var pickSim=new Simulation(expandedMap:false){ComputerEnabled=false};
        var pickBay=pickSim.Spawn(0,Kind.DroneBay,new(6,6));var pickAir=pickSim.Spawn(0,Kind.Wisp,new(6,6));
        Vector2 Screen(Unit u)=>u==pickBay?new(100,125):new(100,100);
        check(Selection.Pick(new[]{pickBay,pickAir},new(100,100),Screen)==pickAir,"click on raised drone selects only drone over its building");
        check(Selection.Pick(new[]{pickBay,pickAir},new(100,125),Screen)==pickBay,"building remains selectable beneath airborne drone");
        check(Selection.Pick(new[]{pickBay,pickAir},new(200,200),Screen)==null,"empty click does not select distant unit");
        check(Selection.Pick(new[]{pickAir,pickBay},new(100,100),_=>new(100,100))==pickAir,"equal-distance click follows air foreground independent of enumeration");
        pickAir.Hp=0;
        check(Selection.Pick(new[]{pickBay,pickAir},new(100,100),Screen)==pickBay,"destroyed drone does not intercept building selection");
    }
}
