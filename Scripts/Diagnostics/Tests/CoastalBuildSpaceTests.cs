// CoastalBuildSpaceTests.cs — 回归验证海岸建设空间的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证海岸建设空间的正常路径与边界条件。</summary>
internal static class CoastalBuildSpaceTests
{
    /// <summary>回归验证海岸建设空间的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        // Recorded mature Tempest layout: the central shoreline is occupied by
        // the drone bay, leaving port sites only beyond the old 6.5-tile radius.
        var sim=new Simulation(5){Time=240};sim.MutableUnits.RemoveAll(u=>!u.Building);
        foreach(var entry in new[]{(Kind.Refinery,new Vector2(82,29)),(Kind.PowerPlant,new Vector2(82,23)),
            (Kind.Barracks,new Vector2(87,23)),(Kind.Factory,new Vector2(87,29)),
            (Kind.Sentinel,new Vector2(80,26)),(Kind.PowerPlant,new Vector2(89,26)),(Kind.DroneBay,new Vector2(85,20))})
            sim.Spawn(1,entry.Item1,entry.Item2);
        sim.Spawn(1,Kind.Harvester,new(82,30));sim.Spawn(1,Kind.Harvester,new(83,30));
        sim.Teams[1].Credits=2000;sim.RefreshVision();
        var sites=Enumerable.Range(0,sim.Width).SelectMany(x=>Enumerable.Range(0,sim.Height).Select(y=>new Vector2(x,y)))
            .Where(p=>sim.CanBuild(1,Kind.Shipyard,p)=="").ToArray();
        check(sites.Length>0&&sites.All(p=>p.DistanceTo(sim.Base(1).Position)>6.5f),
            "coastal space: established spaced base retains legal outer shoreline for a port");
        var site=sites[0];
        Array.Clear(sim.Visible);
        check(sim.CanBuild(1,Kind.Shipyard,site).Contains("Scout"),
            "coastal space: outer construction still requires current allied vision");
        sim.RefreshVision();
        check(sim.IsVisible(1,site)&&sim.Build(1,Kind.Shipyard,site,out _),
            "coastal space: visible outer shoreline accepts actual paid construction");
        // These two assert the core's own radius, so they are measured on a map whose only friendly
        // structure is the core: a completed structure now projects 9 tiles of its own, and the shipyard
        // just built above would otherwise decide the answer.
        var coreOnly=new Simulation(5);coreOnly.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
        check(!coreOnly.InBuildArea(1,coreOnly.Base(1).Position+Vector2.Down*9.1f)&&coreOnly.InBuildArea(1,coreOnly.Base(1).Position+Vector2.Down*8.9f),
            "coastal space: expanded home construction remains bounded");
        var compact=new Simulation(2,expandedMap:false);compact.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
        check(!compact.InBuildArea(1,compact.Base(1).Position+Vector2.Down*7)&&compact.InBuildArea(1,compact.Base(1).Position+Vector2.Down*6),
            "coastal space: compact legacy construction radius is preserved");
    }
}
