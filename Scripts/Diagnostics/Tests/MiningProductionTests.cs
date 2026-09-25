// MiningProductionTests.cs — 回归验证：选择适合新矿车的生产建筑，保留现有玩家任务。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：选择适合新矿车的生产建筑，保留现有玩家任务。</summary>
internal static class MiningProductionTests
{
    /// <summary>回归验证：选择适合新矿车的生产建筑，保留现有玩家任务；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var routing=new Simulation(expandedMap:false){ComputerEnabled=false};
        routing.Rocks.Clear();routing.MutableUnits.RemoveAll(u=>!u.Building);routing.Ores.Clear();
        var near=new Ore(10000,new(6,8));var far=new Ore(10001,new(3,13));
        routing.Ores.Add(near);routing.Ores.Add(far);
        var worker=routing.Spawn(0,Kind.Harvester,new(4,8));routing.Spawn(0,Kind.Refinery,new(3,11));routing.RefreshVision();
        foreach(var d in new[]{Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up})routing.Rocks.Add(Simulation.Cell(near.Position)+d);
        check(routing.PreferredOre(worker)==far,"ore routing: automatic preference skips an enclosed nearer field");
        check(!routing.Apply(worker.Id,worker.Revision,"harvest",near.Id,"Model proposal",true,out var rejected)&&rejected=="No route to ore deposit","ore routing: model proposals cannot reassign a sealed mineral field");
        int oreRevision=worker.Revision;
        check(!routing.AssignMining(worker,near.Id,out var routeHint)&&routeHint.Contains("route")&&worker.Revision==oreRevision,"ore routing: unreachable manual assignment explains failure and preserves order");
        routing.Order(worker,"harvest",near.Id,near.Position,"Previously assigned field",true);
        for(int i=0;i<1200&&routing.Teams[0].Earned==0;i++)routing.Tick(1f/30);
        check(routing.Teams[0].Earned>=160&&worker.Target==far.Id,"ore routing: obstructed standing cycle switches fields and delivers real income");
        routing.Rocks.Remove(new(5,8));worker.Position=new(4,8);
        check(routing.PreferredOre(worker)==near&&routing.AssignMining(worker,near.Id,out _),"ore routing: cleared route restores field selection and manual assignment");
        var delivery=new Simulation(expandedMap:false){ComputerEnabled=false};
        delivery.Rocks.Clear();delivery.MutableUnits.RemoveAll(u=>!u.Building);delivery.Ores.Clear();
        var blocked=delivery.Spawn(0,Kind.Refinery,new(6,8));
        var accessible=delivery.Spawn(0,Kind.Refinery,new(3,13));
        foreach(var d in new[]{Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up})delivery.Rocks.Add(Simulation.Cell(blocked.Position)+d);
        var loaded=delivery.Spawn(0,Kind.Harvester,new(4,8));loaded.Cargo=160;
        delivery.Order(loaded,"harvest",-1,loaded.Position,"Existing cargo delivery",true);
        int ownerRevision=loaded.Revision;
        for(int i=0;i<900&&loaded.Cargo>0;i++)delivery.Tick(1f/30);
        check(loaded.Cargo==0&&delivery.Teams[0].Earned==160,"mining delivery: bypasses sealed nearest refinery and pays cargo at reachable facility");
        check(loaded.Source=="Player"&&loaded.Revision==ownerRevision,"mining delivery: alternate return route preserves manual order ownership");
        loaded.Position=new(4,8);loaded.Cargo=160;loaded.Path.Clear();accessible.Hp=0;
        for(int i=0;i<120;i++)delivery.Tick(1f/30);
        check(loaded.Cargo==160&&delivery.Teams[0].Earned==160&&loaded.Path.Count==0,"mining delivery: no reachable facility preserves cargo without phantom payment");
        delivery.Rocks.Remove(new(5,8));
        for(int i=0;i<900&&loaded.Cargo>0;i++)delivery.Tick(1f/30);
        check(loaded.Cargo==0&&delivery.Teams[0].Earned==320,"mining delivery: opening a route automatically resumes cargo delivery");
        var s=new Simulation(expandedMap:false){ComputerEnabled=false};s.Rocks.Clear();s.MutableUnits.RemoveAll(u=>!u.Building);
        s.Ores.Clear();s.Ores.Add(new(10000,new(3,6)));s.Ores.Add(new(10001,new(10,14)));
        var home=s.Spawn(0,Kind.Refinery,new(3,8));var forward=s.Spawn(0,Kind.Refinery,new(10,12));
        s.Spawn(0,Kind.PowerPlant,new(5,10));s.RefreshVision();s.Teams[0].Credits=1000;
        var a=s.Spawn(0,Kind.Harvester,new(3,7));var b=s.Spawn(0,Kind.Harvester,new(4,7));
        s.AssignMining(a,10000,out _);s.AssignMining(b,10000,out _);
        check(s.PreferredMiningProducer(0)==forward,"mining production: unstaffed reachable expansion precedes staffed home refinery");
        int revision=a.Revision;
        s.Enqueue(0,Kind.Harvester,forward.Id,out _);s.Enqueue(0,Kind.Harvester,forward.Id,out _);
        check(s.PreferredMiningProducer(0)==home,"mining production: queued workers count toward field staffing");
        check(a.Target==10000&&a.Revision==revision&&a.Source=="Player","mining production: selecting producer preserves existing manual assignments");
        for(int i=0;i<2400&&!s.Units.Any(u=>u.Kind==Kind.Harvester&&u.Id>b.Id&&u.Cargo>0);i++)s.Tick(1f/30);
        check(s.Units.Any(u=>u.Kind==Kind.Harvester&&u.Id>b.Id&&u.Target==10001&&u.Cargo>0),"mining production: paid forward worker reaches expansion and extracts ore");
        forward.Queue.Clear();s.Ores[1].Amount=0;s.RefreshVision();
        check(s.PreferredMiningProducer(0)==home,"mining production: known depleted field does not attract new workers");
        s.Ores[1].Amount=8000;s.RefreshVision();
        foreach(var d in new[]{Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up})s.Rocks.Add(Simulation.Cell(s.Ores[1].Position)+d);
        check(s.PreferredMiningProducer(0)==home,"mining production: inaccessible expansion does not attract new workers");
    }
}
