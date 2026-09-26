// InterceptorTests.cs — 回归验证：为拦截机维护本地常驻任务。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：为拦截机维护本地常驻任务。</summary>
public static class InterceptorTests
{
    /// <summary>回归验证：为拦截机维护本地常驻任务；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var ridge=new Simulation(expandedMap:false){ComputerEnabled=false};ridge.MutableUnits.RemoveAll(u=>!u.Building);ridge.Rocks.Clear();
        for(int y=0;y<ridge.Height;y++)ridge.Rocks.Add(new(10,y));
        var leftJet=ridge.Spawn(0,Kind.Kestrel,new(8,8));var rightJet=ridge.Spawn(1,Kind.Kestrel,new(12,8));
        ridge.RefreshVision();
        check(!ridge.ClearShot(leftJet.Position,rightJet.Position)&&ridge.ClearWeaponLine(leftJet,rightJet),"air-to-air weapon line clears ground ridge");
        check(BattleObservation.TargetsInRange(ridge,leftJet)==1&&BattleObservation.IncomingThreats(ridge,leftJet)==1&&BattleObservation.HasIncomingThreat(ridge,leftJet),"air combat and AI range/threat facts agree across ridge");
        ridge.Tick(.1f);
        // The requirement is that both jets take real damage, not that the number is 24: a hardcoded
        // value silently pins the global lethality scale and fails the moment it is tuned.
        check(leftJet.Hp==leftJet.MaxHp-Combat.Damage(leftJet,rightJet)&&rightJet.Hp==rightJet.MaxHp-Combat.Damage(rightJet,leftJet),
            "interceptors exchange real damage across ground obstruction");
        var leftTank=ridge.Spawn(0,Kind.Tank,new(8,12));var rightTank=ridge.Spawn(1,Kind.Tank,new(12,12));
        check(!ridge.ClearWeaponLine(leftTank,rightTank)&&!ridge.ClearWeaponLine(leftTank,rightJet),"ground and mixed-layer firing preserve terrain cover");
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};sim.Rocks.Clear();sim.Teams[0].Credits=5000;
        sim.Spawn(0,Kind.PowerPlant,new(4,4));var bay=sim.Spawn(0,Kind.DroneBay,new(6,6));
        check(sim.Enqueue(0,Kind.Kestrel,bay.Id,out _),"interceptor enters air production queue");
        for(int i=0;i<510;i++)sim.Tick(1f/30);
        var fighter=sim.Units.SingleOrDefault(u=>u.Kind==Kind.Kestrel);
        check(fighter!=null&&fighter.Airborne&&fighter.Armed,"interceptor completes production as armed aircraft");
        if(fighter==null)return;
        fighter.Position=new(10,10);fighter.Source="Pending";fighter.Action="hold";fighter.Path.Clear();
        var raider=sim.Spawn(1,Kind.Hornet,new(13,10));var tank=sim.Spawn(1,Kind.Tank,new(11,10));
        sim.RefreshVision();sim.TickHybridAi();
        check(fighter.Action=="attack"&&fighter.Target==raider.Id&&fighter.Source=="Rules","local interceptor acquires visible raider without model");
        int revision=fighter.Revision;sim.TickHybridAi();check(fighter.Revision==revision,"interceptor retains valid target without order churn");
        float tankHp=tank.Hp;for(int i=0;i<180;i++)sim.Tick(1f/30);
        check(!raider.Alive&&tank.Hp==tankHp,"interceptor destroys airborne raider without damaging ground armor");
        sim.TickHybridAi();check(fighter.Action=="hold","interceptor holds sector after target destruction");
        var hidden=sim.Spawn(1,Kind.Hornet,new(23,0));sim.RefreshVision();sim.TickHybridAi();
        check(fighter.Action=="hold"&&fighter.Target==-1,"interceptor does not pursue unseen aircraft");
        hidden.Position=fighter.Position+Vector2.Right*2;sim.RefreshVision();sim.Order(fighter,"hold",-1,fighter.Position,"manual",true);sim.TickHybridAi();
        check(fighter.Source=="Player"&&fighter.Action=="hold","manual interceptor hold overrides autonomous pursuit");
        check(Combat.Damage(hidden,fighter)==0&&Combat.Damage(sim.Spawn(1,Kind.Sentinel,new(12,12)),fighter)==18,"ground raider cannot return air fire while Sentinel counters interceptor");
        fighter.LockUntil=0;fighter.Source="Pending";fighter.Hp=20;sim.TickHybridAi();
        check(fighter.ServiceBay==bay.Id&&fighter.Action=="retreat","damaged tactical interceptor returns to air bay for repair");
        var computer=new Simulation(expandedMap:false){Time=200};computer.Teams[1].Credits=10000;
        computer.Spawn(1,Kind.PowerPlant,new(20,13));computer.Spawn(1,Kind.PowerPlant,new(22,13));computer.Spawn(1,Kind.PowerPlant,new(22,16));computer.Spawn(1,Kind.Refinery,new(18,13));
        computer.Spawn(1,Kind.Barracks,new(18,10));computer.Spawn(1,Kind.Factory,new(21,7));
        computer.Spawn(1,Kind.Harvester,new(20,11));computer.Spawn(1,Kind.DroneBay,new(18,7));
        var intruder=computer.Spawn(0,Kind.Hornet,new(1,1));computer.RefreshVision();computer.Tick(.1f);
        check(computer.CountWithQueues(1,Kind.Kestrel)==0,"computer does not buy interceptor from hidden air knowledge");
        intruder.Position=new(18,8);intruder.Hp=10000;computer.RefreshVision();
        for(int i=0;i<900;i++)computer.Tick(1f/30);
        check(computer.CountWithQueues(1,Kind.Kestrel)==1,"computer reserves exactly one interceptor after visible air threat");
        var loaded=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(loaded.Get(fighter.Id) is {Kind:Kind.Kestrel,Airborne:true}&&loaded.Get(fighter.Id)!.Speed>sim.Spawn(0,Kind.Hornet,new(2,2)).Speed,"interceptor save round-trip preserves fast air role");
    }
}
