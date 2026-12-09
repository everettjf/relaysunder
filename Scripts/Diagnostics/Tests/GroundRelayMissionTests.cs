// GroundRelayMissionTests.cs — 回归验证：给符合条件的部队安排中继站任务和枯竭经济恢复。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：给符合条件的部队安排中继站任务和枯竭经济恢复。</summary>
public static class GroundRelayMissionTests
{
    /// <summary>回归验证：给符合条件的部队安排中继站任务和枯竭经济恢复；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Fixture()
        {
            var sim=new Simulation(expandedMap:false){Time=200,DiagnosticRelayAssault=true};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            sim.Teams[0].Credits=sim.Teams[1].Credits=0;
            sim.Spawn(1,Kind.Infantry,new(15,9));sim.Spawn(1,Kind.Rocket,new(15,10));
            sim.Spawn(1,Kind.Tank,new(16,9));sim.Spawn(1,Kind.Tank,new(16,10));sim.RefreshVision();return sim;
        }
        var sim=Fixture();var rifle=sim.Units.First(u=>u.Kind==Kind.Infantry);int old=rifle.Revision;
        sim.TickGroundStandingOrders();
        check(rifle.Action=="capture"&&rifle.Target==20000&&rifle.Path.Count>0&&
            sim.Units.Where(u=>u.Kind==Kind.Tank).All(u=>u.Action=="advance"&&u.Goal.DistanceTo(sim.RelayPosition)<3),
            "relay mission: capturers and ground escorts receive reachable central objectives");
        check(!sim.Apply(rifle.Id,old,"hold",-1,"stale tactics",true),"relay mission: old model result cannot cancel assignment");
        int revision=rifle.Revision;sim.TickGroundStandingOrders();
        check(rifle.Revision==revision,"relay mission: in-progress capture does not churn orders");
        sim=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        for(int i=0;i<1200&&sim.RelayOwner!=1;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        sim.TickHybridAi();
        check(sim.RelayOwner==1&&sim.Get(rifle.Id)!.Action=="hold"&&sim.Units.Where(u=>u.Kind==Kind.Tank).All(u=>u.Action=="advance"&&u.Goal==sim.Base(0).Position),
            "relay mission: saved team actually captures, garrisons infantry and advances armor");
        sim.RelayOwner=0;sim.TickGroundStandingOrders();
        check(sim.Get(rifle.Id)!.Action=="capture"&&sim.Get(rifle.Id)!.Target==20000,"relay mission: surviving garrison responds to ownership loss");
        var lost=Fixture();lost.TickGroundStandingOrders();
        foreach(var u in lost.Units.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket))u.Hp=0;
        lost.TickGroundStandingOrders();
        check(lost.Units.Where(u=>u.Kind==Kind.Tank).All(u=>u.Source=="Pending"&&u.Action=="hold"),
            "relay mission: surviving escorts regroup when all capturers are lost");
        var overridden=Fixture();overridden.TickGroundStandingOrders();var controlled=overridden.Units.First(u=>u.Kind==Kind.Infantry);
        overridden.Order(controlled,"hold",-1,controlled.Position,"Explicit model defense");overridden.RelayOwner=1;overridden.TickGroundStandingOrders();
        check(controlled.Source=="Ollama"&&controlled.Action=="hold","relay mission: capture completion preserves explicit model replacement");
        var overtime=Fixture();
        overtime.DiagnosticRelayAssault=false;
        var sentry=overtime.Units.First(u=>u.Kind==Kind.Infantry);
        var volunteer=overtime.Units.First(u=>u.Kind==Kind.Rocket);
        overtime.Order(sentry,"hold",-1,sentry.Position,"Explicit defense",true);
        overtime.Time=Simulation.OvertimeAnnounceSeconds;
        overtime.TickGroundStandingOrders();
        check(volunteer.Action=="capture"&&sentry.Source=="Player"&&sentry.Action=="hold",
            "overtime: available infantry contests a neutral relay without taking a player guard");
        int captureRevision=volunteer.Revision;
        overtime.TickGroundStandingOrders();
        check(volunteer.Revision==captureRevision,"overtime: an active capture retains its order");
        var depleted=Fixture();depleted.DiagnosticRelayAssault=false;depleted.RelayOwner=0;
        var survivor=depleted.Units.First(u=>u.Kind==Kind.Infantry);
        depleted.MutableUnits.RemoveAll(u=>!u.Building&&u!=survivor);
        depleted.Spawn(1,Kind.Harvester,depleted.Base(1).Position+Vector2.Down);
        foreach(var ore in depleted.Ores)ore.Amount=0;
        depleted.Ores[2].Amount=8000;depleted.Spawn(1,Kind.Wisp,depleted.Ores[2].Position);depleted.RefreshVision();
        var unscouted=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(depleted.Snapshot())));
        Array.Clear(unscouted.Explored);unscouted.TickGroundStandingOrders();
        check(unscouted.Get(survivor.Id)!.Action=="hold","relay recovery: an unseen resource cannot trigger an economic mission");
        var productive=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(depleted.Snapshot())));
        productive.Ores[1].Amount=8000;productive.Units.First(u=>u.Kind==Kind.Harvester).Position=productive.Ores[1].Position;
        productive.RefreshVision();productive.TickGroundStandingOrders();
        check(productive.Get(survivor.Id)!.Action=="hold","relay recovery: a productive home economy retains ordinary squad assembly");
        depleted.TickGroundStandingOrders();
        check(survivor.Action=="capture"&&survivor.Target==20000,"relay recovery: a depleted economy does not wait for four troops it cannot afford");
    }
}
