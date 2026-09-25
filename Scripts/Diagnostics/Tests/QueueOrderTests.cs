// QueueOrderTests.cs — 回归验证命令队列的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// Shift-queued player orders: the unit finishes the current order, then works through the queue, and a
// plain order or Q replaces the plan. The queue is part of the saved unit, so a restored match continues
// the same plan.
public static class QueueOrderTests
{
    /// <summary>回归验证命令队列的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};
        sim.Rocks.Clear();sim.Water.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        var tank=sim.Spawn(0,Kind.Tank,new(6,6));
        var second=sim.Spawn(0,Kind.Tank,new(6,8));
        sim.RefreshVision();
        // Queue two moves behind the current one; the plain order clears anything queued before it.
        sim.Order(tank,"move",-1,new(8,6),"First leg",true);
        sim.Order(tank,"move",-1,new(10,6),"Second leg",true,true);
        sim.Order(tank,"move",-1,new(12,6),"Third leg",true,true);
        check(tank.Orders.Count==2&&tank.Goal==new Vector2(8,6),"queue: shift orders wait behind the current one");
        for(int i=0;i<600&&(tank.Orders.Count>0||tank.Path.Count>0);i++)sim.Tick(1f/30);
        check(tank.Orders.Count==0&&tank.Position.DistanceTo(new Vector2(12,6))<1.6f,"queue: every queued leg is executed in order");
        // Completing the last leg releases the player lock, exactly like a single finished order, so
        // local AI may resume instead of the unit standing locked forever.
        check(tank.Action=="hold"&&tank.LockUntil==0,"queue: the unit stops and releases the player lock after the last leg");
        // A queued order on an idle unit starts immediately, and a plain order replaces the plan.
        sim.Order(second,"move",-1,new(8,8),"Immediate",true,true);
        check(second.Orders.Count==0&&second.Action=="move","queue: an order queued while idle starts at once");
        sim.Order(second,"move",-1,new(9,8),"Queue A",true,true);
        sim.Order(second,"move",-1,new(10,8),"Queue B",true,true);
        check(second.Orders.Count==2,"queue: further orders accumulate");
        sim.Order(second,"move",-1,new(7,8),"Replacement",true);
        check(second.Orders.Count==0&&second.Goal==new Vector2(7,8),"queue: a plain order drops the queued plan");
        // The cap keeps the queue bounded whatever the player does.
        var third=sim.Spawn(0,Kind.Tank,new(6,10));sim.Recording=true;
        sim.Order(third,"move",-1,new(25,10),"Long leg",true);
        int accepted=0,rejected=0;
        for(int i=0;i<Simulation.MaxQueuedOrders+6;i++)
            if(sim.Order(third,"move",-1,new(10+i%3,10),"Spam",true,true))accepted++;else rejected++;
        check(third.Orders.Count==Simulation.MaxQueuedOrders,"queue: the queued plan stays bounded");
        check(accepted==Simulation.MaxQueuedOrders&&rejected==6&&sim.Replay.Count(e=>e.UnitId==third.Id&&e.Queued)==accepted,
            "queue: rejected orders are not acknowledged or recorded for replay");
        // An unreachable queued leg is skipped instead of wedging the unit.
        var blocked=sim.Spawn(0,Kind.Tank,new(14,14));
        for(int offset=-2;offset<=2;offset++)sim.Rocks.Add(new Vector2I(16,14+offset));
        // The wall alone was a full barrier only while movement was four-way: a unit can now round its ends
        // diagonally, so the target is enclosed outright and the check no longer depends on the movement rule.
        foreach(var neighbour in new[]{new Vector2I(-1,-1),new Vector2I(-1,0),new Vector2I(-1,1),new Vector2I(0,-1),
            new Vector2I(0,1),new Vector2I(1,-1),new Vector2I(1,0),new Vector2I(1,1)})
            sim.Rocks.Add(new Vector2I(19,14)+neighbour);
        sim.Order(blocked,"move",-1,new(13,14),"Reach the wall",true);
        sim.Order(blocked,"move",-1,new(19,14),"Behind the wall",true,true);
        sim.Order(blocked,"move",-1,new(13,16),"Then step aside",true,true);
        for(int i=0;i<900&&(blocked.Orders.Count>0||blocked.Path.Count>0);i++)sim.Tick(1f/30);
        check(blocked.Orders.Count==0&&blocked.Action=="hold","queue: an unreachable leg does not wedge the plan");
        check(blocked.Position.DistanceTo(new Vector2(13,16))<1.6f,"queue: the plan resumes after a blocked leg");
        // Save and restore keeps the queued plan and it still runs.
        var queued=new Simulation(expandedMap:false){ComputerEnabled=false};
        queued.Rocks.Clear();queued.Water.Clear();queued.MutableUnits.RemoveAll(u=>!u.Building);
        var saved=queued.Spawn(0,Kind.Tank,new(6,6));queued.RefreshVision();
        queued.Order(saved,"move",-1,new(9,6),"Restored leg one",true);
        queued.Order(saved,"move",-1,new(12,6),"Restored leg two",true,true);
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(queued.Snapshot())));
        var restoredTank=restored.Get(saved.Id)!;
        check(restoredTank.Orders.Count==1&&restoredTank.Orders[0].Goal==new Vector2(12,6),"queue: the queued plan survives save and restore");
        for(int i=0;i<900&&(restoredTank.Orders.Count>0||restoredTank.Path.Count>0);i++)restored.Tick(1f/30);
        check(restoredTank.Orders.Count==0&&restoredTank.Position.DistanceTo(new Vector2(12,6))<1.6f,"queue: a restored plan still executes");
    }
}
