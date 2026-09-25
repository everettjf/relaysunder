// DefenseCoverageTests.cs — 回归验证：从已探索地形估计防御覆盖，避免读取隐藏敌情。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：从已探索地形估计防御覆盖，避免读取隐藏敌情。</summary>
public static class DefenseCoverageTests
{
    /// <summary>回归验证：从已探索地形估计防御覆盖，避免读取隐藏敌情；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var risk=new Simulation(expandedMap:false){ComputerEnabled=false};risk.Rocks.Clear();
        var site=new Vector2(3,13);var threat=risk.Spawn(1,Kind.Tank,new(6,13));risk.RefreshVision();
        check(risk.KnownGroundThreatAt(0,site)&&risk.CanBuild(0,Kind.PowerPlant,Simulation.Cell(site))=="","placement exposure: known tank coverage is advisory and keeps legal construction available");
        risk.Visible[0,6,13]=false;
        check(!risk.KnownGroundThreatAt(0,site),"placement exposure: hidden attackers do not leak through warning");
        risk.Visible[0,6,13]=true;risk.Rocks.Add(new(5,13));
        check(!risk.KnownGroundThreatAt(0,site),"placement exposure: intervening ridge blocks direct ground fire");
        risk.Rocks.Clear();threat.Kind=Kind.Kestrel;
        check(!risk.KnownGroundThreatAt(0,site),"placement exposure: air-only interceptor cannot threaten construction");
        threat.Kind=Kind.Atlas;
        check(!risk.KnownGroundThreatAt(0,site),"placement exposure: missile minimum range is respected");
        threat.Position=new(10,13);risk.Visible[0,10,13]=true;risk.Rocks.Add(new(5,13));
        check(risk.KnownGroundThreatAt(0,site),"placement exposure: visible cruise missile coverage crosses terrain");
        var sim=new Simulation(1,expandedMap:false){ComputerEnabled=false};var origin=new Vector2(5,13);
        for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Explored[0,x,y]=true;
        var cells=sim.DefenseCoverage(0,Kind.Turret,origin);
        check(cells.Any(c=>c.Cell==new Vector2I(5,10)&&!c.Clear)&&cells.Any(c=>c.Cell==new Vector2I(3,13)&&c.Clear),
            "defense coverage: ridge blocks the core approach while clear flank remains covered");
        check(cells.All(c=>((Vector2)c.Cell).DistanceTo(origin)<=4.1f&&c.Clear==sim.ClearShot(origin,c.Cell)),
            "defense coverage: explored cell classification follows actual weapon range and terrain line");
        sim.Explored[0,5,12]=false;
        var hidden=sim.DefenseCoverage(0,Kind.Turret,origin);
        sim.Rocks.Remove(new(5,12));var changed=sim.DefenseCoverage(0,Kind.Turret,origin);
        check(hidden.SequenceEqual(changed)&&!hidden.Any(c=>c.Cell==new Vector2I(5,10)),
            "defense coverage: unseen intervening terrain is omitted and cannot reveal hidden rocks");
        sim.Rocks.Add(new(5,12));sim.Explored[0,5,12]=true;
        sim.MutableUnits.Clear();sim.Spawn(0,Kind.Base,new(0,0));sim.Spawn(1,Kind.Base,new(23,19));
        sim.Spawn(0,Kind.PowerPlant,new(0,3));sim.Spawn(0,Kind.Turret,origin);sim.Spawn(0,Kind.Wisp,new(6,10));
        var covered=sim.Spawn(1,Kind.Infantry,new(3,13));var blocked=sim.Spawn(1,Kind.Tank,new(5,10));sim.RefreshVision();
        for(int i=0;i<120;i++)sim.Tick(1f/30);
        check(covered.Hp<covered.MaxHp&&blocked.Hp==blocked.MaxHp,"defense coverage: actual turret damages clear target and cannot fire across ridge");
    }
}
