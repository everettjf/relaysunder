// PathBurstTests.cs — 回归验证突发寻路请求的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
namespace SignalFront;
// Burst smoothing: a whole-army order must not compute every path inside one tick. These checks pin the
// per-tick budget, the fact that the rest of the order still completes, that an identical order sequence
// produces an identical world, and that a save taken while requests are waiting still moves afterwards.
public static class PathBurstTests
{
    /// <summary>回归验证突发寻路请求的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};
        sim.Rocks.Clear();sim.Water.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        var units=Enumerable.Range(0,40).Select(i=>sim.Spawn(0,Kind.Tank,new Vector2(4+i%8,4+i/8))).ToArray();
        sim.RefreshVision();
        long before=sim.RepathComputations;
        for(int i=0;i<units.Length;i++)sim.Order(units[i],"move",-1,new Vector2(14+i%6,12+i/8),"Burst order",true);
        long computed=sim.RepathComputations-before;
        check(computed<=Simulation.MaxRepathsPerTick,$"path burst: one tick computes at most {Simulation.MaxRepathsPerTick} paths (computed {computed})");
        check(sim.PendingRepaths>0,"path burst: the rest of a large order waits for later ticks");
        // Wait reporting must describe the queue, not count every path as a delay: the requests served
        // inside this tick never waited, so the distribution starts empty and only the drain fills it.
        check(sim.PathWaitSamples==0,"path burst: a request computed immediately is not reported as waiting");
        check(sim.PathWaitMaxSeconds==0,"path burst: no wait is reported before the queue is drained");
        for(int i=0;i<120&&sim.PendingRepaths>0;i++)sim.Tick(1f/30);
        check(sim.PendingRepaths==0,"path burst: the queue drains completely");
        check(sim.PathWaitSamples>0&&sim.PathWaitMaxSeconds>0,
            $"path burst: deferred requests report a positive wait (samples {sim.PathWaitSamples}, max {sim.PathWaitMaxSeconds:0.000}s)");
        // Percentiles are reported as the upper edge of one-tick buckets, so they may exceed the slowest
        // sample by up to a tick; the point of the check is that they are not wildly above it.
        check(sim.PathWaitQuantile(.5)<=sim.PathWaitMaxSeconds+1.0/30.0&&sim.PathWaitQuantile(1)<=sim.PathWaitMaxSeconds+1.0/30.0,
            "path burst: wait percentiles stay within one bucket of the observed maximum");
        check(sim.PathWaitSamples<=sim.RepathComputations,
            "path burst: deferred waits cannot outnumber the paths that were computed");
        // A unit that reached its goal has an empty path on purpose, so arrival counts as success.
        check(units.All(u=>u.Path.Count>0||u.Position.DistanceTo(u.Goal)<1.6f),
            "path burst: every unit receives its route or reaches its goal");

        // Two identical bursts in identical worlds must reach the same state.
        Simulation Build()
        {
            var world=new Simulation(expandedMap:false){ComputerEnabled=false};
            world.Rocks.Clear();world.Water.Clear();world.MutableUnits.RemoveAll(u=>!u.Building);
            var squad=Enumerable.Range(0,32).Select(i=>world.Spawn(0,Kind.Tank,new Vector2(5+i%8,6+i/8))).ToArray();
            world.RefreshVision();
            for(int i=0;i<squad.Length;i++)world.Order(squad[i],"move",-1,new Vector2(15+i%5,12+i/8),"Burst order",true);
            for(int i=0;i<40;i++)world.Tick(1f/30);
            return world;
        }
        check(Build().WorldHash()==Build().WorldHash(),"path burst: an identical burst produces an identical world");

        // A save taken while requests are still waiting must not strand the restored units.
        var pending=new Simulation(expandedMap:false){ComputerEnabled=false};
        pending.Rocks.Clear();pending.Water.Clear();pending.MutableUnits.RemoveAll(u=>!u.Building);
        var group=Enumerable.Range(0,20).Select(i=>pending.Spawn(0,Kind.Tank,new Vector2(5+i%5,5+i/5))).ToArray();
        pending.RefreshVision();
        foreach(var unit in group)pending.Order(unit,"move",-1,new Vector2(18,16),"Pending order",true);
        check(pending.PendingRepaths>0,"path burst: a large order leaves requests waiting");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(pending.Snapshot())));
        check(restored.PendingRepaths==pending.PendingRepaths,"path burst: a restored world preserves waiting requests");
        var archived=SaveGame.Decode(SaveGame.Encode(pending.Snapshot()));archived.PathRequests=null;
        check(Simulation.Restore(archived).PendingRepaths==0,"path burst: archived saves retain missing-queue behavior");
        var marchers=restored.Units.Where(u=>u.Team==0&&!u.Building).ToArray();
        var started=marchers.ToDictionary(u=>u.Id,u=>u.Position);
        for(int i=0;i<120;i++)restored.Tick(1f/30);
        check(marchers.Any(u=>u.Position.DistanceTo(started[u.Id])>1f),"path burst: a restored waiting order still moves its unit");
    }
}
