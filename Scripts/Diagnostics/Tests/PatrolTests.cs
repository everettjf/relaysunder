// PatrolTests.cs — 回归验证巡逻命令的循环、追加巡逻点、替换、规则门槛、存档与回放录制。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → Scripts/Simulation/Patrol.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// A patrol is a self-renewing queued attack-move (Simulation/Patrol.cs). These checks pin the observable contract:
// the unit visits both ends repeatedly, a Shift-added point joins the cycle, any plain order ends it, legacy rules
// refuse it, the saved queue restores and keeps cycling, and the replay records the "patrol" wire action.
public static class PatrolTests
{
    /// <summary>回归验证巡逻命令；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation World()
        {
            var world=new Simulation(expandedMap:false){ComputerEnabled=false,ModernControls=true};
            world.Rocks.Clear();world.Water.Clear();world.MutableUnits.RemoveAll(u=>!u.Building);
            return world;
        }
        // Runs until the unit has come within reach of the point, or the tick budget runs out.
        bool Reaches(Simulation world,Unit unit,Vector2 point,int ticks=900)
        {
            for(int i=0;i<ticks;i++){world.Tick(1f/30);if(unit.Position.DistanceTo(point)<1.6f)return true;}
            return false;
        }
        var sim=World();sim.Recording=true;
        var tank=sim.Spawn(0,Kind.Tank,new(6,6));sim.RefreshVision();
        var origin=tank.Position;var far=new Vector2(14,6);
        check(sim.CanPatrol(tank)&&sim.Order(tank,Simulation.PatrolAction,-1,far,"Patrolling",true),"patrol: a mobile unit accepts a patrol under modern rules");
        check(tank.Action=="advance"&&tank.Goal==far&&tank.Orders.Count==1&&tank.Orders[0].Action==Simulation.PatrolAction&&tank.Orders[0].Goal==origin,
            "patrol: the first leg is an attack-move and the return leg waits in the queue");
        check(float.IsPositiveInfinity(tank.LockUntil)&&Simulation.Patrolling(tank),"patrol: the unit stays under the player's order while patrolling");
        check(sim.Replay.Count(e=>e.UnitId==tank.Id&&e.Action==Simulation.PatrolAction)==1,"patrol: one replay entry records the order, not each leg");
        bool there=Reaches(sim,tank,far),back=Reaches(sim,tank,origin),again=Reaches(sim,tank,far);
        check(there&&back&&again,"patrol: the unit cycles between the point and where it set out");
        check(tank.Orders.Count==1&&sim.Replay.Count(e=>e.UnitId==tank.Id)==1,"patrol: the plan neither grows nor records while cycling");
        // Shift adds a third point to the cycle.
        var third=new Vector2(10,12);
        check(sim.Order(tank,Simulation.PatrolAction,-1,third,"Patrolling",true,true)&&tank.Orders.Count==2,"patrol: a queued patrol point joins the plan");
        bool visitsThird=Reaches(sim,tank,third,2400),visitsFarAgain=Reaches(sim,tank,far,2400);
        check(visitsThird&&visitsFarAgain&&tank.Orders.Count==2,"patrol: every added point is visited in turn and the cycle stays bounded");
        // A plain order ends the patrol.
        sim.Order(tank,"move",-1,new(6,10),"Leave",true);
        check(tank.Orders.Count==0&&!Simulation.Patrolling(tank)&&tank.Action=="move","patrol: any plain order replaces the patrol");
        // Too short a leg, buildings, harvesters and the queue cap are refused without recording.
        int recorded=sim.Replay.Count;
        var harvester=sim.Spawn(0,Kind.Harvester,new(20,6));
        check(!sim.Order(harvester,Simulation.PatrolAction,-1,new(26,6),"Patrolling",true)&&!sim.Order(sim.Base(0),Simulation.PatrolAction,-1,new(26,6),"Patrolling",true),
            "patrol: harvesters and buildings do not patrol");
        var near=sim.Spawn(0,Kind.Tank,new(6,16));
        check(!sim.Order(near,Simulation.PatrolAction,-1,near.Position+new Vector2(.5f,0),"Patrolling",true)&&near.Orders.Count==0,"patrol: a leg shorter than a cell and a half is refused");
        check(sim.Order(near,Simulation.PatrolAction,-1,new(12,16),"Patrolling",true),"patrol: the same unit accepts a real leg");
        int added=0;for(int i=0;i<Simulation.MaxQueuedOrders+4;i++)if(sim.Order(near,Simulation.PatrolAction,-1,new(8+i,18),"Patrolling",true,true))added++;
        check(near.Orders.Count==Simulation.MaxQueuedOrders-1&&added==Simulation.MaxQueuedOrders-2,"patrol: one queue slot is kept for the return leg");
        check(sim.Replay.Count==recorded+1+added,"patrol: refused patrols are not recorded");
        // Rules from before queued attack-moves refuse the order instead of stalling after one leg.
        var legacy=new Simulation(expandedMap:false){ComputerEnabled=false};
        legacy.Rocks.Clear();legacy.Water.Clear();legacy.MutableUnits.RemoveAll(u=>!u.Building);
        var old=legacy.Spawn(0,Kind.Tank,new(6,6));
        check(!legacy.CanPatrol(old)&&!legacy.Order(old,Simulation.PatrolAction,-1,new(12,6),"Patrolling",true)&&old.Action=="hold","patrol: legacy rules refuse the order and leave the unit alone");
        // The command gateway reaches the same rule and reports why a unit cannot patrol.
        var gate=World();var commands=new BattleCommands(gate);
        var guard=gate.Spawn(0,Kind.Tank,new(6,6));var miner=gate.Spawn(0,Kind.Harvester,new(6,9));var foe=gate.Spawn(1,Kind.Tank,new(30,30));
        check(commands.Execute(new PatrolCommand(0,guard.Id,new(13,6)),out var accepted)&&accepted==""&&Simulation.Patrolling(guard),"patrol: the typed command starts a patrol");
        check(!commands.Execute(new PatrolCommand(0,miner.Id,new(13,9)),out var refusal)&&refusal=="This unit cannot patrol","patrol: the gateway explains a refusal");
        check(!commands.Execute(new PatrolCommand(0,foe.Id,new(13,9)),out _)&&!Simulation.Patrolling(foe),"patrol: another owner's unit is not commanded");
        // The controller patrols the selection in formation and skips units that cannot.
        var orders=new BattleOrderController(gate,commands,new BattleQueries(gate));
        var wing=gate.Spawn(0,Kind.Tank,new(8,12));
        var issued=orders.Patrol(0,new System.Collections.Generic.HashSet<int>{guard.Id,wing.Id,miner.Id},new(16,12),false);
        check(issued.Selected==2&&issued.Accepted==2&&guard.Goal!=wing.Goal,"patrol: the selection patrols to separate formation slots, harvesters excluded");
        // Save and restore keeps the cycle.
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(gate.Snapshot())));
        var copy=restored.Get(guard.Id)!;
        check(Simulation.Patrolling(copy)&&copy.Action=="advance","patrol: a restored unit keeps its patrol plan");
        var goal=copy.Goal;var home=copy.Orders[^1].Goal;
        bool reachGoal=Reaches(restored,copy,goal,1500),reachHome=Reaches(restored,copy,home,1500);
        check(reachGoal&&reachHome&&Simulation.Patrolling(copy),"patrol: the restored patrol keeps cycling");
    }
}
