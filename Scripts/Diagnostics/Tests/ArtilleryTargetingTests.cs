// ArtilleryTargetingTests.cs — 回归验证火炮选敌的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证火炮选敌的正常路径与边界条件。</summary>
public static class ArtilleryTargetingTests
{
    /// <summary>回归验证火炮选敌的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        (Simulation sim,Unit gun,Unit infantry) Fixture()
        {
            var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            var gun=sim.Spawn(0,Kind.Artillery,new(16,10));
            var infantry=sim.Spawn(1,Kind.Infantry,new(19,10));sim.RefreshVision();
            return(sim,gun,infantry);
        }
        void Step(Simulation sim,float seconds){for(int i=0;i<(int)(seconds*30);i++)sim.Tick(1f/30);}
        var a=Fixture();Step(a.sim,2);
        check(a.sim.Shells.Any(s=>s.Team==0&&s.To==a.sim.Base(1).Position),"siege auto-target: visible in-range building takes priority over closer infantry");
        Step(a.sim,1);
        check(a.sim.Base(1).Hp<a.sim.Base(1).MaxHp&&a.infantry.Hp==a.infantry.MaxHp,"siege auto-target: actual impact damages the chosen structure");
        var b=Fixture();b.sim.Order(b.gun,"attack",b.infantry.Id,b.infantry.Position,"Player selected target",true);Step(b.sim,2);
        check(b.sim.Shells.Any(s=>s.Team==0&&s.To==b.infantry.Position),"siege auto-target: explicit player infantry target retains priority");
        var c=Fixture();c.sim.Rocks.Add(new Vector2I(20,10));c.sim.RefreshVision();Step(c.sim,2);
        check(!c.sim.CanSee(0,c.sim.Base(1))&&c.sim.Shells.Any(s=>s.Team==0&&s.To==c.infantry.Position),"siege auto-target: obscured structure does not override a visible infantry target");
        var d=Fixture();var tooClose=d.sim.Spawn(1,Kind.Refinery,new(17,10));d.sim.RefreshVision();Step(d.sim,2);
        check(d.sim.Shells.Any(s=>s.Team==0&&s.To==d.sim.Base(1).Position)&&!d.sim.Shells.Any(s=>s.Team==0&&s.To==tooClose.Position),"siege auto-target: minimum range still excludes nearby structures");
    }
}
