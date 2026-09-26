// AirDefensePlacementTests.cs — 回归验证：为防空建筑提供候选位置。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：为防空建筑提供候选位置。</summary>
internal static class AirDefensePlacementTests
{
    /// <summary>回归验证：为防空建筑提供候选位置；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var s=new Simulation(expandedMap:false){ComputerEnabled=false};s.Rocks.Clear();s.MutableUnits.RemoveAll(u=>!u.Building);
        s.Spawn(1,Kind.Barracks,new(23,13));s.Spawn(1,Kind.PowerPlant,new(23,16));
        var air=s.Spawn(0,Kind.Hornet,new(19,6));s.RefreshVision();
        Vector2[] sites={new(20,13),new(19,8)};
        check(s.CanSee(1,air)&&s.AirDefenseSites(1,sites).First()==sites[1],"air defense placement: covers observed northern raid instead of southern preset");
        air.Position=new(19,14);s.RefreshVision();
        check(s.AirDefenseSites(1,sites).First()==sites[0],"air defense placement: responds to observed southern approach");
        air.Position=new(1,1);s.RefreshVision();var hidden=s.AirDefenseSites(1,sites).ToArray();
        air.Position=new(2,1);s.RefreshVision();
        check(!s.CanSee(1,air)&&hidden.SequenceEqual(s.AirDefenseSites(1,sites)),"air defense placement: hidden aircraft movement cannot affect site order");
        check(s.BuildSiteRequirement(1,Kind.Sentinel,new(22,7))==""&&s.AirDefenseSites(1,new[]{new Vector2(22,7),new Vector2(16,10)}).First()==new Vector2(16,10),
            "air defense placement: preserve front approach coverage instead of rear-only protection");
        s.Rocks.Add(Simulation.Cell(sites[0]));
        check(!s.AirDefenseSites(1,sites).Contains(sites[0]),"air defense placement: invalid terrain excluded");
        // Compare accepted sites, not just the filter formula: relay ownership and
        // completed outposts must retain exactly the old legal-site order for every kind.
        var anchor=s.Base(1).Position;
        var allSites=(from x in Enumerable.Range(0,s.Width)
                      from y in Enumerable.Range(0,s.Height)
                      select new Vector2(x,y)).OrderBy(p=>p.DistanceSquaredTo(anchor)).ToArray();
        foreach(bool expansion in new[]{false,true})foreach(bool relay in new[]{false,true})
        {
            s.ExpandingBuildArea=expansion;s.RelayOwner=relay?1:-1;
            var candidates=s.ComputerBuildCandidates(1,anchor).ToArray();
            check(Content.Buildings.All(kind=>
                allSites.Where(p=>s.BuildSiteRequirement(1,kind,p)=="").SequenceEqual(
                    candidates.Where(p=>s.BuildSiteRequirement(1,kind,p)==""))),
                $"computer building candidates preserve all legal sites and ties: expansion={expansion}, relay={relay}");
            check(s.AirDefenseSites(1,allSites).SequenceEqual(s.AirDefenseSites(1,candidates)),
                $"computer building candidates preserve air defense ranking: expansion={expansion}, relay={relay}");
        }
    }
}
