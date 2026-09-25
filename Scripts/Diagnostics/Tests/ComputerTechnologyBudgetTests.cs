// ComputerTechnologyBudgetTests.cs — 回归验证：按存活及排队兵种决定车辆补充与科技储备。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证：按存活及排队兵种决定车辆补充与科技储备。</summary>
public static class ComputerTechnologyBudgetTests
{
    /// <summary>回归验证：按存活及排队兵种决定车辆补充与科技储备；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Ready(int map)
        {
            var s=new Simulation(map,expandedMap:false){Time=240};s.Teams[1].Credits=500;
            s.Spawn(1,Kind.Factory,new(19,10));s.Spawn(1,Kind.Refinery,new(19,13));s.Spawn(1,Kind.Barracks,new(21,13));
            s.Spawn(1,Kind.PowerPlant,new(23,13));s.Spawn(1,Kind.PowerPlant,new(23,10));s.Spawn(1,Kind.PowerPlant,new(23,16));
            var miner=s.Spawn(1,Kind.Harvester,new(20,12));s.Order(miner,"harvest",s.Ores[1].Id,s.Ores[1].Position,"Automatic mining cycle");miner.Source="Economy";
            s.RefreshVision();return s;
        }
        var s=Ready(2);
        s.Time=179;check(s.ComputerTechnologyReserve(1)==0,"technology budget: naval savings do not interrupt the opening economy");
        s.Time=180;check(s.NavalEconomyReady(1)&&s.ComputerTechnologyReserve(1)==750,"technology budget: established coastal economy starts saving at three minutes");
        s.Time=240;
        check(s.ComputerTechnologyReserve(1)==750,"technology budget: saves toward shipyard before it is affordable");
        s.Tick(.1f);
        check(s.Units.Where(u=>u.Team==1&&u.Kind is Kind.Factory or Kind.Barracks).All(u=>u.Queue.Count==0),"technology budget: routine ground queues cannot consume reserved shipyard funds");
        for(int i=0;i<5400&&!s.Units.Any(u=>u.Team==1&&u.Kind==Kind.Tidebreaker&&u.Ready)&&!s.Finished;i++)s.Tick(1f/30);
        check(s.Has(1,Kind.Shipyard)&&s.Units.Any(u=>u.Team==1&&u.Kind==Kind.Tidebreaker&&u.Ready),"technology budget: actual mining funds shipyard construction and frigate completion");
        check(s.Teams[1].Credits>=0&&s.ReservedMobileCount(1)<=Simulation.UnitCap,"technology budget: fleet purchase respects funds and population");
        s=Ready(2);var enemy=s.Spawn(0,Kind.Tank,new(18,10));s.RefreshVision();
        check(s.ComputerTechnologyReserve(1)==0,"technology budget: visible base raid releases savings for immediate defense");
        enemy.Position=new(2,2);s.RefreshVision();
        check(s.ComputerTechnologyReserve(1)==750,"technology budget: hidden distant troops do not suppress naval funding");
        for(int x=0;x<s.Width;x++)s.Rocks.Add(new(x,5));
        check(s.ComputerTechnologyReserve(1)==0,"technology budget: no legal shoreline means no stranded shipyard reserve");
        s=Ready(0);check(s.ComputerTechnologyReserve(1)==0,"technology budget: dry map and no known siege target reserve nothing");
        s.Spawn(0,Kind.Refinery,new(18,8));s.RefreshVision();
        check(s.ComputerTechnologyReserve(1)==900,"technology budget: visible building justifies missile carrier savings");
        s.Spawn(1,Kind.Atlas,new(20,10));
        check(s.ComputerTechnologyReserve(1)==0,"technology budget: fulfilled missile order releases ordinary recruitment");
    }
}
