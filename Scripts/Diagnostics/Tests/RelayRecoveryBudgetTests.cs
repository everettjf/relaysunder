// RelayRecoveryBudgetTests.cs — 回归验证：通过保留关键经济设施和回收可选建筑筹措中继恢复预算。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：通过保留关键经济设施和回收可选建筑筹措中继恢复预算。</summary>
internal static class RelayRecoveryBudgetTests
{
    /// <summary>回归验证：通过保留关键经济设施和回收可选建筑筹措中继恢复预算；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        Simulation Fixture()
        {
            var sim=new Simulation(expandedMap:false){Time=400,RelayOwner=0};
            sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            foreach(var ore in sim.Ores)ore.Amount=0;
            sim.Ores[2].Amount=8000;
            sim.Spawn(1,Kind.Wisp,sim.Ores[2].Position);
            sim.Spawn(1,Kind.Harvester,sim.Base(1).Position+Vector2.Down);
            sim.Spawn(1,Kind.Barracks,sim.Base(1).Position+Vector2.Left*4);
            sim.Spawn(1,Kind.Factory,sim.Base(1).Position+Vector2.Up*4);
            sim.Teams[1].Credits=1;sim.RefreshVision();return sim;
        }
        var sim=Fixture();var factory=sim.Units.Single(u=>u.Team==1&&u.Kind==Kind.Factory);
        int refund=sim.SalvageValue(factory),cost=Content.Get(Kind.Infantry).Cost;
        check(sim.FundRelayRecovery()&&!factory.Alive&&sim.Teams[1].Credits==1+refund-cost&&sim.Teams[1].Earned==0&&
            sim.Units.Any(u=>u.Team==1&&u.Kind==Kind.Barracks&&u.Queue.Any(q=>q.Kind==Kind.Infantry)),
            "relay budget: actual salvage pays for a queued capturer without free income");
        check(!sim.FundRelayRecovery(),"relay budget: queued recovery does not trigger another sale");
        void Preserved(Simulation world,string reason)
        {
            var buildings=world.Units.Where(u=>u.Team==1&&u.Building).ToArray();float credits=world.Teams[1].Credits;
            check(!world.FundRelayRecovery()&&buildings.All(u=>u.Alive)&&world.Teams[1].Credits==credits,"relay budget: preserves structures "+reason);
        }
        var healthy=Fixture();healthy.Spawn(1,Kind.Infantry,healthy.Base(1).Position);Preserved(healthy,"with a healthy capturer");
        var wounded=Fixture();var rocket=wounded.Spawn(1,Kind.Rocket,wounded.Base(1).Position);
        rocket.Hp=rocket.MaxHp*.3f;rocket.Action="retreat";rocket.Source="Rules";
        check(wounded.FundRelayRecovery(),"relay budget: a wounded retreating capturer cannot block a paid replacement before recovery");
        var capped=Fixture();while(capped.ReservedMobileCount(1)<Simulation.UnitCap)capped.Spawn(1,Kind.Tank,capped.Base(1).Position);
        Preserved(capped,"at the population cap");
        var cargo=Fixture();cargo.Units.Single(u=>u.Kind==Kind.Harvester).Cargo=80;Preserved(cargo,"while income is returning");
        var unknown=Fixture();Array.Clear(unknown.Explored);Preserved(unknown,"without known forward ore");
        var threatened=Fixture();threatened.Spawn(0,Kind.Tank,threatened.Units.Single(u=>u.Kind==Kind.Factory).Position+Vector2.Left);
        threatened.RefreshVision();Preserved(threatened,"under observed attack");
    }
}
