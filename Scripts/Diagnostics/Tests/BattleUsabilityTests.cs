// BattleUsabilityTests.cs — 验证编队停车、手动移动/攻击移动及固定区域守卫。
// 学习顺序：BattleOrderController.cs → Crowding.cs → LocalCounterattack.cs。
// 使用方式：自检入口以固定模拟步运行；同时验证旧规则与快照/回放，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class BattleUsabilityTests
{
    private static Simulation World(int revision=23)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision};
        s.Rocks.Clear();s.Water.Clear();s.MutableUnits.Clear();
        s.Spawn(0,Kind.Base,new(1,1));s.Spawn(1,Kind.Base,new(40,40));return s;
    }
    private static void Step(Simulation s,int count){for(int i=0;i<count;i++)s.Tick(1f/30);}
    internal static void Run(Action<bool,string> check)
    {
        var s=World();var parked=s.Spawn(0,Kind.Tank,new(20,10));var factory=s.Spawn(0,Kind.Factory,new(20,14));
        var tanks=Enumerable.Range(0,4).Select(i=>s.Spawn(0,Kind.Tank,new(8+i%2*2,8+i/2*2))).ToArray();
        var battle=new BattleSession{World=s};
        var result=battle.Orders.Issue(0,tanks.Select(u=>u.Id).ToHashSet(),parked.Position,-1,-1,false,false,false);
        check(result.Accepted==4&&tanks.Select(u=>u.Goal).Distinct().Count()==4,"usability: formation gives every tank a separate destination");
        check(tanks.All(u=>u.Goal.DistanceTo(parked.Position)>=1.8f&&u.Goal.DistanceTo(factory.Position)>=2.5f),"usability: formation keeps parked vehicles and producer exits clear");
        Step(s,1200);
        GD.Print("USABILITY_FORMATION "+string.Join(";",tanks.Select(u=>$"{u.Position}->{u.Goal} path={u.Path.Count}")));
        check(tanks.All(u=>u.Position.DistanceTo(u.Goal)<.6f),"usability: four tanks actually finish body-aware formation movement");
        check(tanks.All(a=>tanks.All(b=>a==b||a.Position.DistanceTo(b.Position)>=1.65f)),"usability: arriving tanks retain body spacing");
        var ship=s.Spawn(0,Kind.Tidebreaker,new(10,15));
        result=battle.Orders.Issue(0,new System.Collections.Generic.HashSet<int>{ship.Id},new(15,15),-1,-1,false,false,false);
        check(result.Accepted==0&&result.Unreachable==1&&!result.QueueFull,"usability: unreachable order is not reported as queue overflow");
        var sea=World();for(int x=8;x<20;x++)for(int y=8;y<20;y++)sea.Water.Add(new(x,y));
        var ships=new[]{sea.Spawn(0,Kind.Tidebreaker,new(9,9)),sea.Spawn(0,Kind.Tidebreaker,new(9,12))};
        var seaSlots=sea.FormationSlots(ships,new(15,15));
        check(seaSlots.Count==2&&seaSlots[ships[0].Id].DistanceTo(seaSlots[ships[1].Id])>=1.6f,"usability: ship formation separates hulls on navigable water");
        var fog=World();var scout=fog.Spawn(0,Kind.Tank,new(8,8));var hidden=fog.Spawn(1,Kind.Tank,new(30,30));fog.RefreshVision();
        var unseenSlot=fog.FormationSlots(new[]{scout},hidden.Position)[scout.Id];
        hidden.Hp=0;
        check(fog.FormationSlots(new[]{scout},new(30,30))[scout.Id]==unseenSlot,"usability: hidden enemy does not change formation destinations");
        foreach(string action in new[]{"move","advance"})
        {
            s=World();var tank=s.Spawn(0,Kind.Tank,new(8,8));var enemy=s.Spawn(1,Kind.Tank,new(12,8));enemy.Cooldown=100;enemy.Hp=10000;s.RefreshVision();
            s.Order(tank,action,-1,new(19,8),"Player order",true);Step(s,240);
            check(action=="move"?tank.Position.X>14:tank.Position.X<11,$"usability: {action} travels through or stops to engage as documented");
        }
        s=World();var guard=s.Spawn(0,Kind.Tank,new(8,8));var intruder=s.Spawn(1,Kind.Tank,new(12.7f,8));intruder.Cooldown=100;intruder.Hp=10000;s.RefreshVision();
        s.GuardPlayerUnit(guard);var origin=guard.Position;Step(s,180);
        check(guard.Guarding&&intruder.Hp<10000&&guard.Position.DistanceTo(origin)<=3.01f,"usability: guard proactively intercepts visible local intruder without being hit");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
        check(restored.Get(guard.Id)!.Guarding&&restored.Get(guard.Id)!.GuardOrigin==origin,"usability: guard anchor survives save and load");
        intruder.Position=new(30,30);s.RefreshVision();Step(s,240);
        check(guard.Guarding&&guard.Position.DistanceTo(origin)<.65f&&guard.Reason=="Guarding position","usability: guard returns and keeps watching its original sector");
        s.Order(guard,"move",-1,new(15,15),"Player override",true);
        check(!guard.Guarding,"usability: explicit command cancels persistent guard");
        s.GuardPlayerUnit(guard);s.ReturnToAutonomy(guard,"Control delegated");
        check(!guard.Guarding,"usability: Auto releases guard ownership");
        s=World(22);guard=s.Spawn(0,Kind.Tank,new(8,8));s.GuardPlayerUnit(guard);
        check(!guard.Guarding,"usability: old guard semantics remain on revision 22");
        ulong hash=s.WorldHash();guard.Guarding=true;guard.GuardOrigin=new(7,7);
        check(s.WorldHash()==hash,"usability: old hashes exclude new guard fields");
        var (log,report)=ReplayRunner.RecordAndVerify("guard-usability",()=>
        {
            var world=World();world.Spawn(0,Kind.Tank,new(8,8));var enemy=world.Spawn(1,Kind.Tank,new(12.7f,8));enemy.Cooldown=100;enemy.Hp=10000;world.RefreshVision();return world;
        },360,(world,tick)=>{if(tick==0)world.GuardPlayerUnit(world.Units.First(u=>u.Team==0&&u.Kind==Kind.Tank));},_=>{},hybridRuleLayer:false);
        check(log.Entries.Any(e=>e.Action=="guard-reactions")&&report.Contains("REPLAY_MATCH_OK"),"usability: guard command and automatic interception replay exactly: "+report);
    }
}
