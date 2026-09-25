// ComputerMissileDefenseTests.cs — 回归验证电脑反导建设的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证电脑反导建设的正常路径与边界条件。</summary>
public static class ComputerMissileDefenseTests
{
    /// <summary>回归验证电脑反导建设的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){Time=240};sim.Rocks.Clear();sim.Teams[1].Credits=2000;
        var power=sim.Spawn(1,Kind.PowerPlant,new(20,13));sim.Spawn(1,Kind.Refinery,new(18,13));
        sim.Spawn(1,Kind.Barracks,new(18,10));sim.Spawn(1,Kind.Factory,new(21,7));
        var hostile=sim.Spawn(0,Kind.Atlas,new(1,1));sim.RefreshVision();
        check(sim.PlannedMissileDefense(1)==null,"computer missile defense ignores hidden launchers");
        hostile.Position=new(18,7);sim.RefreshVision();
        check(sim.PlannedMissileDefense(1)==Kind.PowerPlant,"computer funds full interception power before point defense");
        var pending=sim.Spawn(1,Kind.PowerPlant,new(22,13));pending.Construction=4;
        check(sim.PlannedMissileDefense(1)==null,"computer waits for pending interception power without duplication");
        pending.Construction=0;
        check(sim.PlannedMissileDefense(1)==Kind.Aegis,"visible launcher and available power enable defensive response");
        sim.Teams[1].Credits=669;check(sim.PlannedMissileDefense(1)==null,"point defense procurement preserves 350-credit reserve");sim.Teams[1].Credits=2000;
        sim.Tick(.1f);
        var defense=sim.Units.SingleOrDefault(u=>u.Team==1&&u.Kind==Kind.Aegis);
        check(defense!=null&&defense.Construction>0&&defense.Position.DistanceTo(sim.Base(1).Position)<4.5f,"computer actually constructs point defense near core");
        check(sim.PlannedMissileDefense(1)==null,"computer does not duplicate unfinished point defense");
        var missileOnly=new Simulation(expandedMap:false){Time=240};missileOnly.Teams[1].Credits=2000;missileOnly.Rocks.Clear();
        missileOnly.Spawn(1,Kind.Factory,new(21,7));missileOnly.Spawn(1,Kind.Refinery,new(18,13));missileOnly.Spawn(1,Kind.PowerPlant,new(20,13));missileOnly.Spawn(1,Kind.PowerPlant,new(22,13));
        missileOnly.RefreshVision();missileOnly.Shells.Add(new(0,new(19,10),new(21,10),239,242,true));
        check(missileOnly.PlannedMissileDefense(1)==Kind.Aegis,"visible inbound missile can trigger defense without seeing launcher");
        missileOnly.Shells.Clear();missileOnly.Time+=10;
        check(missileOnly.PlannedMissileDefense(1)==Kind.Aegis,"observed missile defense requirement survives loss of current threat visibility");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(missileOnly.Snapshot())));
        check(restored.PlannedMissileDefense(1)==Kind.Aegis&&restored.Teams[1].MissileThreatUntil==missileOnly.Teams[1].MissileThreatUntil,"missile threat memory persists through save restore");
        restored.Time=restored.Teams[1].MissileThreatUntil+.1f;
        check(restored.PlannedMissileDefense(1)==null,"missile threat memory expires without fresh sightings");
        var brief=new Simulation(expandedMap:false){Time=240,ComputerEnabled=false};brief.Rocks.Clear();brief.RefreshVision();
        brief.Shells.Add(new(0,new(20,10),new(21,10),240,240.2f,true));brief.Tick(.1f);brief.Tick(.2f);
        check(brief.Shells.Count==0&&brief.Teams[1].MissileThreatUntil>brief.Time,"brief visible missile is remembered between director updates");
    }
}
