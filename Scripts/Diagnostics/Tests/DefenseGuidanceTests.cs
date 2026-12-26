// DefenseGuidanceTests.cs — 回归验证：只依据本方和可见敌情生成建议，不自动下令。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：只依据本方和可见敌情生成建议，不自动下令。</summary>
public static class DefenseGuidanceTests
{
    /// <summary>回归验证：只依据本方和可见敌情生成建议，不自动下令；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(3){ComputerEnabled=false};
        var home=sim.Base(0);var p=home.Position;
        var bomber=sim.Spawn(1,Kind.Skyhammer,p+new Vector2(5,0));
        Array.Clear(sim.Visible);
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.None,"defense advice never reveals a hidden air attacker");
        sim.RefreshVision();
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.Aircraft&&home.Hp==home.MaxHp,"visible air warning precedes core damage");
        bomber.Position=p+new Vector2(16,0);
        Array.Clear(sim.Visible);
        var approach=Simulation.Cell(bomber.Position);
        sim.Visible[0,approach.X,approach.Y]=true;
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.Aircraft,
            "visible approach at sixteen tiles warns while reserves can still move");
        bomber.Position=p+new Vector2(19,0);
        var distant=Simulation.Cell(bomber.Position);
        sim.Visible[0,distant.X,distant.Y]=true;
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.None,"distant aircraft does not trigger a base alarm");
        bomber.Position=p+new Vector2(5,0);sim.RefreshVision();
        bomber.Kind=Kind.Kestrel;
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.None,"an air-only interceptor is not advertised as a core attacker");
        bomber.Kind=Kind.Wisp;
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.None,"an unarmed scout is not advertised as a core attacker");
        bomber.Kind=Kind.Artillery;
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.Siege,"visible artillery receives siege counterplay guidance");
        bomber.Kind=Kind.Tank;
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.Armor,"visible tanks receive armor counterplay guidance");
        bomber.Kind=Kind.Infantry;
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.Infantry,"visible ground troops receive home defense guidance");
        bomber.Hp=0;
        check(DefenseGuidance.Observe(sim,0)==HomeThreat.None,"destroyed contacts stop producing defense warnings");
        sim.Winner=1;
        check(DefenseGuidance.Debrief(sim,0).Contains("mining chain"),"debrief identifies an absent refinery instead of inventing a combat cause");
        sim.Spawn(0,Kind.Refinery,p+new Vector2(0,4));
        sim.Spawn(0,Kind.Factory,p+new Vector2(4,4));
        check(DefenseGuidance.Debrief(sim,0).StartsWith("Power was insufficient"),"debrief reports an observed power shortage");
        sim.Spawn(0,Kind.PowerPlant,p+new Vector2(4,0));
        for(int i=0;i<3;i++)sim.Spawn(0,Kind.Tank,p+new Vector2(15,i));
        check(DefenseGuidance.Debrief(sim,0).Contains("3 combat units"),"debrief counts a distant army without blaming hidden enemies");
        sim.Winner=0;
        check(DefenseGuidance.Debrief(sim,0).StartsWith("Compare both"),"victory retains a neutral review prompt");
    }
}
