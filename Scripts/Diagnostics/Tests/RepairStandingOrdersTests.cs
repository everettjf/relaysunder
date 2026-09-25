// RepairStandingOrdersTests.cs — 回归验证：为维修单位补充本地支援任务，保留显式移动与维修命令。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证：为维修单位补充本地支援任务，保留显式移动与维修命令。</summary>
public static class RepairStandingOrdersTests
{
    /// <summary>回归验证：为维修单位补充本地支援任务，保留显式移动与维修命令；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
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
        sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        rover=sim.Spawn(0,Kind.Medic,new(8,8));rover.Hp=1;
        tank=sim.Spawn(0,Kind.Tank,new(9,8));tank.Hp-=30;
        sim.Order(rover,"retreat",-1,rover.Position,"Emergency retreat");rover.Source="Rules";rover.Path.Clear();
        credits=sim.Teams[0].Credits;
        for(int i=0;i<120;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(tank.Hp==tank.MaxHp&&sim.Teams[0].Credits==credits-12&&rover.Hp==1,"repair rules: wounded rover repairs in safety without free self-healing");
        tank.Hp-=30;sim.Order(rover,"retreat",-1,rover.Position,"Manual retreat",true);rover.LockUntil=0;
        sim.TickHybridAi();check(rover.Source=="Player"&&rover.Action=="retreat","repair rules: completed player retreat remains authoritative");
        sim.Order(rover,"retreat",-1,new(5,8),"Emergency retreat");rover.Source="Rules";
        sim.TickHybridAi();check(rover.Action=="retreat"&&rover.Path.Count>0,"repair rules: support does not interrupt travel to safety");

    }
}
