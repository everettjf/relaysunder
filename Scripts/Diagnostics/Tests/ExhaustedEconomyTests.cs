// ExhaustedEconomyTests.cs — 回归验证枯竭经济的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证枯竭经济的正常路径与边界条件。</summary>
public static class ExhaustedEconomyTests
{
    /// <summary>回归验证枯竭经济的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Fixture(bool observed,bool refinery)
        {
            var sim=new Simulation(expandedMap:false){Time=100};sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();
            foreach(var ore in sim.Ores)ore.Amount=0;
            if(observed)
            {
                foreach(var ore in sim.Ores)sim.Spawn(1,Kind.Wisp,ore.Position);
                sim.RefreshVision();sim.MutableUnits.RemoveAll(u=>u.Kind==Kind.Wisp);
            }
            var home=sim.Base(1).Position;
            sim.Spawn(1,Kind.PowerPlant,home+new Vector2(-2,0));
            sim.Spawn(1,Kind.Barracks,home+new Vector2(0,-2));
            sim.Spawn(1,Kind.Factory,home+new Vector2(-2,-2));
            if(refinery)sim.Spawn(1,Kind.Refinery,home+new Vector2(-3,1));
            sim.Teams[1].Credits=0;return sim;
        }
        var depleted=Fixture(true,true);depleted.Tick(.1f);
        check(depleted.Units.Where(u=>u.Team==1&&u.Building).All(u=>u.Alive),"exhaustion: confirmed empty mines do not trigger salvage of combat infrastructure");
        check(depleted.CountWithQueues(1,Kind.Harvester)==0,"exhaustion: no replacement miner ordered after confirmed depletion");
        var unknown=Fixture(false,true);unknown.Tick(.1f);
        check(unknown.CountWithQueues(1,Kind.Harvester)>0,"exhaustion: hidden depletion cannot suppress recovery using unexplored deposits");
        var delivery=Fixture(true,false);var miner=delivery.Spawn(1,Kind.Harvester,delivery.Base(1).Position+new Vector2(-1,0));miner.Cargo=80;
        delivery.Tick(.1f);
        check(delivery.Units.Any(u=>u.Team==1&&u.Alive&&u.Kind==Kind.Refinery),"exhaustion: carried ore still triggers refinery recovery");
        var missing=Fixture(true,false);missing.Tick(.1f);
        check(!missing.Units.Any(u=>u.Team==1&&u.Alive&&u.Kind==Kind.Refinery),"exhaustion: no empty-economy refinery rebuild without ore or cargo");
    }
}
