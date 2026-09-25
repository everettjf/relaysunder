// BuildingClearanceTests.cs — 回归验证建筑间距的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证建筑间距的正常路径与边界条件。</summary>
internal static class BuildingClearanceTests
{
    /// <summary>回归验证建筑间距的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var s=new Simulation(expandedMap:false){ComputerEnabled=false};s.Rocks.Clear();s.MutableUnits.RemoveAll(u=>!u.Building);
        var current=new Simulation(){ComputerEnabled=false};
        current.MutableUnits.RemoveAll(u=>!u.Building);current.Rocks.Clear();current.Water.Clear();
        var center=current.Base(0).Position;
        check(current.BuildSiteRequirement(0,Kind.PowerPlant,center+new Vector2(3,0))=="Leave more space between buildings.",
            "building clearance: current maps reserve a wider three-tile boundary");
        check(current.BuildSiteRequirement(0,Kind.PowerPlant,center+new Vector2(4,0))=="",
            "building clearance: four-tile spacing permits current-map construction");
        var credits=s.Teams[0].Credits;
        check(!s.Build(0,Kind.PowerPlant,new(4,10),out _)&&s.Teams[0].Credits==credits,
            "building clearance: crowded placement rejected without spending credits");
        check(s.Build(0,Kind.PowerPlant,new(5,12),out _),"building clearance: diagonal clearance still permits a real paid build");
        // Existing saves may contain the former legal two-tile spacing. Keep them
        // playable; only future placement uses the new clearance.
        var old=new Simulation(expandedMap:false){ComputerEnabled=false};old.MutableUnits.RemoveAll(u=>!u.Building);old.Rocks.Clear();
        var legacy=old.Spawn(0,Kind.PowerPlant,new(2,12));
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(old.Snapshot())));
        check(restored.Get(legacy.Id)?.Position==legacy.Position&&restored.Has(0,Kind.PowerPlant),
            "building clearance: existing dense save retains its completed structures");
        check(restored.BuildSiteRequirement(0,Kind.Factory,new(4,12))!="",
            "building clearance: restored games apply new spacing only to future construction");
    }
}
