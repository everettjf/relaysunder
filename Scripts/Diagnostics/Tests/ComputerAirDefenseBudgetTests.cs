// ComputerAirDefenseBudgetTests.cs — 回归验证电脑防空预算的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证电脑防空预算的正常路径与边界条件。</summary>
internal static class ComputerAirDefenseBudgetTests
{
    /// <summary>回归验证电脑防空预算的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var s=new Simulation(expandedMap:false){Time=100};s.Rocks.Clear();s.MutableUnits.RemoveAll(u=>!u.Building);
        s.Spawn(1,Kind.Factory,new(19,13));var refinery=s.Spawn(1,Kind.Refinery,new(21,13));
        s.Spawn(1,Kind.Barracks,new(19,16));s.Spawn(1,Kind.PowerPlant,new(23,13));s.Spawn(1,Kind.PowerPlant,new(23,16));
        var miner=s.Spawn(1,Kind.Harvester,new(20,12));s.Spawn(1,Kind.Harvester,new(21,12));
        var scout=s.Spawn(0,Kind.Wisp,new(21,8));s.RefreshVision();s.Teams[1].Credits=200;
        s.Tick(.1f);
        check(s.Teams[1].Credits==200&&s.Units.Where(u=>u.Team==1&&u.Kind is Kind.Factory or Kind.Barracks).All(u=>u.Queue.Count==0),
            "air defense budget: routine troops preserve insufficient Sentinel construction funds");
        miner.Position=refinery.Position+Vector2.Left;miner.Cargo=160;
        s.Order(miner,"harvest",s.Ores[1].Id,s.Ores[1].Position,"Mining income for defense");
        // The requirement is about funds, not about a duration. A fixed sixteen-second window silently
        // encoded the old three-second director cadence, so it is derived from the profile instead.
        float window=Difficulties.Get(OpponentDifficulty.Standard).DirectorInterval+Content.Get(Kind.Sentinel).Seconds+3;
        for(int i=0;i<(int)(window*30);i++)s.Tick(1f/30);
        check(s.Teams[1].Earned>=160&&s.Has(1,Kind.Sentinel)&&s.Units.Count(u=>u.Team==1&&u.Alive&&u.Kind==Kind.Sentinel)==1,
            "air defense budget: actual ore delivery funds exactly one completed Sentinel");
        check(s.Teams[1].Credits>=0,"air defense budget: completed defense uses real funds");
    }
}
