// ScoutStandingOrdersTests.cs — 回归验证：使用公共位置与已探索地图分配互不重复的侦察目的地。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：使用公共位置与已探索地图分配互不重复的侦察目的地。</summary>
public static class ScoutStandingOrdersTests
{
    /// <summary>回归验证：使用公共位置与已探索地图分配互不重复的侦察目的地；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var routing=new Simulation(expandedMap:false){ComputerEnabled=false};routing.MutableUnits.Clear();
        var routeScout=routing.Spawn(0,Kind.Wisp,new(2,10));
        var defense=routing.Spawn(1,Kind.Sentinel,new(10,10));routing.RefreshVision();
        var goal=new Vector2(18,10);
        check(routing.ScoutRoute(routeScout,goal).Count==1,"scout route does not reveal a hidden air defense");
        routing.Visible[0,10,10]=true;
        var route=routing.ScoutRoute(routeScout,goal);var previous=routeScout.Position;
        bool safe=route.Count>1&&route[^1]==goal;
        foreach(var point in route){safe&=Geometry2D.GetClosestPointToSegment(defense.Position,previous,point).DistanceTo(defense.Position)>=defense.Range+.59f;previous=point;}
        check(safe,"scout detours around every segment of observed anti-air coverage");
        check(routing.ScoutRoute(routeScout,defense.Position).Count==0,"scout rejects a destination inside observed anti-air coverage");
        defense.DisabledUntil=100;
        check(routing.ScoutRoute(routeScout,goal).Count==1,"scout can cross a currently disabled air defense");
        defense.DisabledUntil=0;routeScout.Position=new(9,10);
        route=routing.ScoutRoute(routeScout,new(2,10));
        check(route.Count>0&&route[0].X<9,"scout already inside coverage can escape outward");
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();
        sim.MutableUnits.RemoveAll(u=>!u.Building);
        var first=sim.Spawn(0,Kind.Wisp,new(3,8));var second=sim.Spawn(0,Kind.Wisp,new(3,9));
        first.AiLevel=0;second.AiLevel=0;
        sim.RefreshVision();sim.TickHybridAi();
        check(first.Source=="Rules"&&first.Action=="scout"&&first.Target>=30000,"rules-only scout starts public-sector reconnaissance");
        check(second.Action=="scout"&&second.Target!=first.Target,"local scouts divide unexplored sectors");
        int revision=first.Revision;sim.TickHybridAi();check(first.Revision==revision,"scout retains in-progress route without revision churn");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        var loaded=restored.Get(first.Id)!;int restoredRevision=loaded.Revision;restored.TickHybridAi();
        check(loaded.Target==first.Target&&loaded.Revision==restoredRevision&&loaded.Source=="Rules","local scout route resumes unchanged after save restore");
        for(int i=0;i<1800;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(sim.ScoutSites().All(s=>sim.IsExplored(0,new(s.x,s.y))),"local scouts actually reveal all public sectors through simulation");
        sim.TickHybridAi();int completeRevision=first.Revision;sim.TickHybridAi();
        check(first.Action=="hold"&&first.Revision==completeRevision,"completed reconnaissance settles without repeated orders");
        first.AiLevel=1;sim.Visible[0,15,4]=false;sim.TickHybridAi();
        check(first.Action=="scout"&&first.Reason.Contains("refresh sector visibility"),"Tactical scout revisits explored sectors that lost visibility");
        int patrolTarget=first.Target;revision=first.Revision;sim.TickHybridAi();
        check(first.Target==patrolTarget&&first.Revision==revision,"Tactical patrol preserves its in-progress destination");
        var patrolSave=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        patrolSave.TickHybridAi();check(patrolSave.Get(first.Id)!.Target==patrolTarget,"reconnaissance patrol destination survives save restoration");
        Array.Clear(sim.Explored);sim.Order(first,"hold",-1,first.Position,"Player hold",true);sim.TickHybridAi();
        check(first.Source=="Player"&&first.Action=="hold","manual scout hold overrides local exploration");
        first.LockUntil=0;sim.Order(first,"scout",30001,new(8,4),"Model sector");revision=first.Revision;sim.TickHybridAi();
        check(first.Source=="Ollama"&&first.Target==30001&&first.Revision==revision,"explicit model scout sector is preserved");
    }
}
