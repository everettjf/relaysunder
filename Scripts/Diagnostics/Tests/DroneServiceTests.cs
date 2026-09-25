// DroneServiceTests.cs — 回归验证：寻找有电且可达的维护设施，处理无人机与舰艇付费维修。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using Godot;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：寻找有电且可达的维护设施，处理无人机与舰艇付费维修。</summary>
public static class DroneServiceTests
{
    /// <summary>回归验证：寻找有电且可达的维护设施，处理无人机与舰艇付费维修；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        sim.Spawn(0,Kind.PowerPlant,new(2,3));
        var bay=sim.Spawn(0,Kind.DroneBay,new(5,8));
        var drone=sim.Spawn(0,Kind.Hornet,new(8,8));drone.Hp=14;sim.RefreshVision();
        sim.TickHybridAi();check(drone.ServiceBay==bay.Id&&drone.Goal==bay.Position,"service: damaged tactical drone returns to friendly bay");
        float distance=drone.Position.DistanceTo(bay.Position);
        for(int i=0;i<15;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(drone.Position.DistanceTo(bay.Position)<distance-.5f,"service: return mission produces actual flight toward bay");
        check(sim.AiReviewReason(drone)=="","service: repair journey owns unit while model waits");
        var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(saved.Get(drone.Id)!.ServiceBay==bay.Id,"service: assignment persists through save/load");
        drone.Position=bay.Position;drone.Path.Clear();float hp=drone.Hp,credits=sim.Teams[0].Credits;
        sim.Tick(1);check(Math.Abs(drone.Hp-hp-8)<.01f&&Math.Abs(credits-sim.Teams[0].Credits-8)<.01f,"service: powered bay restores HP and charges exact cost");
        bay.DisabledUntil=sim.Time+10;hp=drone.Hp;sim.Tick(1);
        check(drone.Hp==hp,"service: disabled bay cannot repair");
        bay.DisabledUntil=0;sim.Teams[0].Credits=2;sim.Tick(1);
        check(Math.Abs(drone.Hp-hp-2)<.01f&&sim.Teams[0].Credits==0,"service: repairs cannot overspend remaining funds");
        hp=drone.Hp;sim.Tick(1);check(drone.Hp==hp,"service: no free repair when broke");
        sim.Teams[0].Credits=1000;drone.Hp=drone.MaxHp-1;sim.Tick(1);sim.TickHybridAi();
        check(drone.Hp==drone.MaxHp&&drone.ServiceBay==-1&&drone.Action=="advance","service: repaired Hornet resumes raid");
        drone.Hp=14;sim.TickHybridAi();sim.Order(drone,"move",-1,new(8,8),"player",true);
        check(drone.ServiceBay==-1&&drone.Source=="Player","service: manual order cancels autonomous service");
        drone.LockUntil=0;sim.TickHybridAi();bay.Hp=0;sim.TickHybridAi();
        check(drone.ServiceBay==-1&&!Simulation.RuleRetreatInProgress(drone),"service: destroyed bay releases waiting drone");
        var slots=new Simulation(expandedMap:false){ComputerEnabled=false};slots.MutableUnits.RemoveAll(u=>!u.Building);slots.Rocks.Clear();
        var power=slots.Spawn(0,Kind.PowerPlant,new(2,3));var workshop=slots.Spawn(0,Kind.DroneBay,new(5,8));
        var first=slots.Spawn(0,Kind.Wisp,workshop.Position);first.Hp=10;
        var second=slots.Spawn(0,Kind.Wisp,workshop.Position);second.Hp=30;
        slots.Tick(1);
        check(first.Hp==18&&second.Hp==30,"service: one bay repairs only one drone per tick");
        power.Hp=0;float before=first.Hp;slots.Tick(1);
        check(Math.Abs(first.Hp-before-2.8f)<.01f,"service: low power slows repair to 35 percent");
        power.Hp=power.MaxHp;slots.Spawn(0,Kind.DroneBay,workshop.Position);second.Hp=second.MaxHp;
        before=first.Hp;slots.Tick(1);
        check(Math.Abs(first.Hp-before-8)<.01f,"service: overlapping bays cannot stack repairs on one drone");
        first.Hp=first.MaxHp;
        var raider=slots.Spawn(0,Kind.Hornet,workshop.Position);raider.Hp=14;
        var target=slots.Spawn(1,Kind.Harvester,new(7,8));slots.RefreshVision();float targetHp=target.Hp;
        slots.Tick(.1f);
        check(raider.Hp>14&&target.Hp==targetHp,"service: active repair prevents simultaneous weapon fire");
        raider.Position=new(8,8);slots.RefreshVision();slots.Tick(.1f);
        check(target.Hp<targetHp,"service: leaving service range restores weapon fire");
        var queue=new Simulation(expandedMap:false){ComputerEnabled=false,Time=60};queue.Rocks.Clear();queue.MutableUnits.RemoveAll(u=>!u.Building);
        queue.Spawn(0,Kind.PowerPlant,new(2,3));queue.Spawn(0,Kind.DroneBay,new(5,8));
        var returning=Enumerable.Range(0,8).Select(i=>queue.Spawn(0,Kind.Hornet,new(8,6+i*.5f))).ToArray();
        foreach(var unit in returning)unit.Hp=14;
        queue.Teams[0].Credits=2000;queue.RefreshVision();
        for(int i=0;i<85*30;i++){queue.TickHybridAi();queue.Tick(1f/30);}
        if(returning.Any(u=>u.Hp<u.MaxHp-.01f||u.ServiceBay!=-1))
            GD.Print("SERVICE_QUEUE_STATE "+string.Join("; ",returning.Select(u=>$"{u.Id}: hp={u.Hp}, pos={u.Position}, path={u.Path.Count}, bay={u.ServiceBay}, action={u.Action}")));
        check(returning.All(u=>u.Hp>=u.MaxHp-.01f&&u.ServiceBay==-1),"service: eight returning drones finish repairs without crowding deadlock");
        check(Math.Abs(queue.Teams[0].Credits-(2000-8*(85-14)))<.2f,"service: multi-drone cycle charges only restored health");
        var recovery=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};recovery.MutableUnits.RemoveAll(u=>!u.Building);recovery.Rocks.Clear();
        recovery.Spawn(0,Kind.PowerPlant,new(2,3));
        var oldBay=recovery.Spawn(0,Kind.DroneBay,new(5,8));
        var replacement=recovery.Spawn(0,Kind.DroneBay,new(8,12));
        var evac=recovery.Spawn(0,Kind.Wisp,new(6,8));evac.Hp=10;recovery.RefreshVision();recovery.TickHybridAi();
        check(evac.ServiceBay==oldBay.Id&&recovery.SellBuilding(oldBay,out _),"service: assigned bay can be salvaged during return");
        var resumed=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(recovery.Snapshot())));
        resumed.TickHybridAi();var evacRestored=resumed.Get(evac.Id)!;
        check(evacRestored.ServiceBay==replacement.Id&&evacRestored.Goal==replacement.Position,"service: save immediately after salvage resumes toward surviving bay");
        for(int i=0;i<20*30;i++){resumed.TickHybridAi();resumed.Tick(1f/30);}
        check(evacRestored.Hp==evacRestored.MaxHp&&evacRestored.ServiceBay==-1,"service: replacement bay completes restored repair journey");
        check(evacRestored.Source=="Rules"&&evacRestored.Action=="scout"&&evacRestored.Path.Count>0,
            "service: repaired scout resumes reconnaissance after saved bay replacement");
        int scoutRevision=evacRestored.Revision;
        check(!resumed.Apply(evacRestored.Id,scoutRevision-1,"hold",-1,"Obsolete repair decision",true)&&
            evacRestored.Action=="scout"&&evacRestored.Revision==scoutRevision,
            "service: stale model reply cannot cancel resumed reconnaissance");
        resumed.Order(evacRestored,"hold",-1,evacRestored.Position,"Player hold after repairs",true);
        scoutRevision=evacRestored.Revision;
        for(int i=0;i<90;i++){resumed.TickHybridAi();resumed.Tick(1f/30);}
        check(evacRestored.Source=="Player"&&evacRestored.Action=="hold"&&evacRestored.Path.Count==0&&
            evacRestored.Revision==scoutRevision&&evacRestored.ServiceBay==-1,
            "service: player hold supersedes repaired scout patrol without reassignment");
        oldBay.Hp=oldBay.MaxHp;oldBay.DisabledUntil=recovery.Time+20;
        var reroute=recovery.Spawn(0,Kind.Wisp,new(5,8));reroute.Hp=10;recovery.RefreshVision();recovery.TickHybridAi();
        check(reroute.ServiceBay==replacement.Id,"service: new return prefers working bay over closer disabled bay");
        oldBay.DisabledUntil=0;replacement.DisabledUntil=recovery.Time+20;int prior=reroute.Revision;recovery.TickHybridAi();
        check(reroute.ServiceBay==oldBay.Id&&reroute.Goal==oldBay.Position&&reroute.Revision>prior,"service: interrupted repair diverts to operational bay");
        check(!recovery.Apply(reroute.Id,prior,"hold",-1,"stale",true),"service: diversion rejects prior model reply");
        oldBay.DisabledUntil=recovery.Time+20;prior=reroute.Revision;recovery.TickHybridAi();recovery.TickHybridAi();
        check(reroute.ServiceBay==oldBay.Id&&reroute.Revision==prior,"service: all disabled bays wait without diversion loop");
    }
}
