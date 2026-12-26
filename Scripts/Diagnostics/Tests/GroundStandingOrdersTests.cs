// GroundStandingOrdersTests.cs — 回归验证：为闲置电脑地面单位补充常驻任务，保留显式命令优先级。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证：为闲置电脑地面单位补充常驻任务，保留显式命令优先级。</summary>
public static class GroundStandingOrdersTests
{
    /// <summary>回归验证：为闲置电脑地面单位补充常驻任务，保留显式命令优先级；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        CheckTerritorialOpening(check);
        var capped=new Simulation(expandedMap:false){Time=299,Difficulty=OpponentDifficulty.Relaxed};
        capped.Rocks.Clear();capped.MutableUnits.RemoveAll(u=>!u.Building);
        var limited=Enumerable.Range(0,3).Select(i=>capped.Spawn(1,Kind.Tank,new Vector2(15+i%2,10+i/2))).ToArray();
        for(int i=0;i<9;i++)capped.Spawn(1,Kind.Harvester,new Vector2(20,10));
        capped.TickGroundStandingOrders();
        check(limited.All(u=>u.Action=="hold"),"ground capacity: small capped group retains the opening assembly window");
        capped.Time=300;
        var pending=capped.Spawn(1,Kind.Barracks,new Vector2(20,5));pending.Queue.Add(new Production(Kind.Infantry));
        capped.TickGroundStandingOrders();
        check(limited.All(u=>u.Action=="hold"),"ground capacity: a queued reinforcement is allowed to finish");
        pending.Queue.Clear();limited[2].LockUntil=float.PositiveInfinity;
        capped.TickGroundStandingOrders();
        check(limited.Take(2).All(u=>u.Action=="advance")&&limited[2].Action=="hold",
            "ground capacity: capped reserves launch without overriding a manual hold");
        var single=new Simulation(expandedMap:false){Time=600,Difficulty=OpponentDifficulty.Relaxed};
        single.Rocks.Clear();single.MutableUnits.RemoveAll(u=>!u.Building);
        var survivor=single.Spawn(1,Kind.Tank,new Vector2(15,10));
        for(int i=0;i<11;i++)single.Spawn(1,Kind.Harvester,new Vector2(20,10));
        single.TickGroundStandingOrders();
        check(survivor.Action=="hold","ground capacity: a lone survivor is not sent on a forced attack");
        var forward=new Simulation(expandedMap:false){Time=600,ModernControls=true,SurfaceMovementRecovery=true};
        forward.Rocks.Clear();forward.MutableUnits.RemoveAll(u=>!u.Building);
        var front=Enumerable.Range(0,4).Select(i=>forward.Spawn(1,Kind.Tank,new Vector2(7+i%2,10+i/2))).ToArray();
        forward.TickGroundStandingOrders();
        check(front.All(u=>u.Action=="advance"),"ground rules: an assembled forward squad can advance when no troops are waiting at home");
        var scattered=new Simulation(expandedMap:false){Time=200};scattered.Rocks.Clear();scattered.MutableUnits.RemoveAll(u=>!u.Building);scattered.Teams[1].Credits=0;
        var reserves=new[]{new Vector2(15,5),new Vector2(21,5),new Vector2(15,15),new Vector2(21,15)}
            .Select(p=>scattered.Spawn(1,Kind.Tank,p)).ToArray();
        scattered.TickGroundStandingOrders();
        check(reserves.Any(u=>u.Source=="Rules"&&u.Action=="move"&&u.Path.Count>0),"ground rules: dispersed reserves receive a reachable regroup route");
        var marching=reserves.First(u=>u.Path.Count>0);int regroupRevision=marching.Revision;
        scattered.TickGroundStandingOrders();check(marching.Revision==regroupRevision,"ground rules: ongoing regroup travel is preserved");
        var resumed=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(scattered.Snapshot())));
        var resumedMarch=resumed.Get(marching.Id)!;int resumedRevision=resumedMarch.Revision;
        resumed.TickGroundStandingOrders();
        check(resumedMarch.Action=="move"&&resumedMarch.Path.Count>0&&resumedMarch.Revision==resumedRevision,"ground rules: saved regroup route resumes without replacement");
        var raid=resumed.Spawn(0,Kind.Infantry,new(19,8));resumed.RefreshVision();resumed.TickHybridAi();
        check(resumedMarch.Action=="attack"&&resumedMarch.Target==raid.Id,"ground rules: visible base raid interrupts regroup travel");
        raid.Hp=0;resumed.Time+=.6f;resumed.RefreshVision();resumed.TickHybridAi();
        check(resumedMarch.Action=="advance"&&resumedMarch.Target==-1,"ground rules: interrupted regroup resumes offensive after base threat ends");
        bool launched=false;
        for(int i=0;i<1800&&!launched;i++){scattered.TickHybridAi();scattered.Tick(1f/30);launched=reserves.Any(u=>u.Action=="advance");}
        check(launched,"ground rules: dispersed reserves actually converge and launch an attack");
        var sim=new Simulation(expandedMap:false){Time=200};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        var squad=Enumerable.Range(0,4).Select(i=>sim.Spawn(1,Kind.Tank,new Vector2(15+i%2,10+i/2))).ToArray();
        foreach(var u in squad){sim.Order(u,"move",-1,u.Position,"Factory rally point");u.Source="Rally";u.Path.Clear();}
        squad[3].LockUntil=float.PositiveInfinity;
        sim.TickHybridAi();
        check(squad.All(u=>u.Source=="Rally"),"ground rules: undersized group waits and player lock is excluded");
        squad[3].LockUntil=0;
        sim.Order(squad[3],"hold",-1,squad[3].Position,"Model defense order");
        sim.TickHybridAi();
        check(squad[3].Source=="Ollama"&&squad[0].Source=="Rally","ground rules: model defense is preserved");
        squad[3].Source="Rally";squad[3].Action="move";
        sim.Time=100;sim.TickHybridAi();
        check(squad.All(u=>u.Source=="Rally"),"ground rules: no opening rush");
        squad[3].Goal=squad[3].Position+Vector2.Right*3;
        sim.Time=200;sim.TickHybridAi();
        check(squad.All(u=>u.Source=="Rally"),"ground rules: distant rally travel is not interrupted");
        squad[3].Goal=squad[3].Position+Vector2.Right*1.2f;
        squad[3].Path.Add(squad[3].Goal);
        sim.Time=200;int revision=squad[0].Revision;sim.TickHybridAi();
        check(squad.All(u=>u.Action=="advance"&&u.Source=="Rules"),"ground rules: assembled squad receives attack move");
        check(!sim.Apply(squad[0].Id,revision,"hold",-1,"stale",true),"ground rules: stale model result cannot undo launch");
        revision=squad[0].Revision;sim.TickHybridAi();
        check(squad[0].Revision==revision,"ground rules: active mission does not churn revisions");
        var start=squad[0].Position;sim.ComputerEnabled=false;
        for(int i=0;i<30;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(squad[0].Position.DistanceTo(start)>.3f,"ground rules: standing order moves actual ground units");
        check(sim.Apply(squad[0].Id,squad[0].Revision,"hold",-1,"Defend this sector",true),"ground rules: fresh model tactics can replace standing mission");
    }
    private static void CheckTerritorialOpening(Action<bool,string> check)
    {
        Simulation New(OpponentDifficulty difficulty) =>
            Simulation.ForSkirmish(46,Faction.Bastion,Faction.Veil,difficulty,5000,true,RuleSet.Fortress);
        var sim = New(OpponentDifficulty.Standard);
        check(sim.TerritorialOpening && New(OpponentDifficulty.Relaxed).TerritorialOpening &&
            !New(OpponentDifficulty.Veteran).TerritorialOpening && !new Simulation().TerritorialOpening,
            "opening: only Standard and Relaxed quick skirmishes opt into the territorial opponent");
        sim.Time = 200;
        var home = sim.Base(1).Position;
        var bomber = sim.Spawn(1,Kind.Marauder,home+Vector2.Down);
        sim.TickHybridAi();
        check(bomber.Action=="advance" && bomber.Goal.DistanceTo(sim.RelayPosition)<1,
            "opening: first strike aircraft contests the relay");
        var restored = Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        var wing = restored.Get(bomber.Id)!;
        check(restored.TerritorialOpening && wing.Goal==bomber.Goal && wing.Reason==bomber.Reason,
            "opening: save restores both policy and offensive assignment");
        // Staggered reassessment runs once every 150 ticks for this unit.
        restored.Time = (30*14*60 + wing.Id%150)/30f;
        restored.TickHybridAi();
        check(wing.Goal.DistanceTo(restored.RelayPosition)<1,"opening: aircraft wait for the ground column");
        restored.Time += 60;
        restored.TickHybridAi();
        check(wing.Goal.DistanceTo(restored.Base(0).Position)<1,"opening: the air wing joins the main attack");
        var mine = sim.Spawn(0,Kind.Refinery,sim.RelayPosition + Vector2.Right*10);
        var cell = Simulation.Cell(mine.Position);
        sim.Time = (30*8*60 + bomber.Id%150)/30f;
        Array.Clear(sim.Visible);
        sim.TickHybridAi();
        check(bomber.Goal.DistanceTo(sim.RelayPosition)<1,"opening: hidden expansion is not a raid target");
        sim.Visible[1,cell.X,cell.Y] = true;
        sim.TickHybridAi();
        check(bomber.Goal.DistanceTo(mine.Position)<1,"opening: a visible forward refinery attracts the wing");
        sim.ApplyDamage(sim.Base(1),100,0);
        check(sim.Base(1).Hp<sim.Base(1).MaxHp,"opening: the player can damage the enemy core before the assault");
        sim.Order(bomber,"hold",-1,bomber.Position,"Hold this sector");
        sim.Time = restored.Time;
        sim.TickHybridAi();
        check(bomber.Action=="hold" && bomber.Goal!=sim.Base(0).Position,"opening: explicit hold survives escalation");
        var probe=Simulation.ForSkirmish(46,Faction.Bastion,Faction.Veil,OpponentDifficulty.Standard,5000,true,RuleSet.Balanced);
        probe.MutableUnits.RemoveAll(u=>!u.Building);
        probe.Time=9*60;probe.RelayOwner=1;
        var probeHome=probe.Base(1).Position;
        var front=new[]{Kind.Tank,Kind.Rocket,Kind.Tank,Kind.Rocket}
            .Select((kind,i)=>probe.Spawn(1,kind,probeHome+new Vector2(2+i%2,2+i/2))).ToArray();
        probe.TickGroundStandingOrders();
        var approach=probe.Base(0).Position+(probe.RelayPosition-probe.Base(0).Position).Normalized()*8;
        check(front.Count(u=>u.Goal.DistanceSquaredTo(approach)<4)==2&&
            front.Count(u=>u.Goal.DistanceSquaredTo(probe.RelayPosition)<4)==2,
            "opening: a secured relay releases only two ground probes and keeps the rest in midfield");
    }

}
