// BlockedAdvanceTests.cs — 回归验证受阻推进的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证受阻推进的正常路径与边界条件。</summary>
public static class BlockedAdvanceTests
{
    /// <summary>回归验证受阻推进的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Fixture()
        {
            var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};
            sim.Rocks.Clear();sim.Water.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            var core=sim.Base(1);
            foreach(var delta in new[]{Vector2.Left,Vector2.Right,Vector2.Up,Vector2.Down})
                sim.Spawn(1,Kind.Refinery,core.Position+delta);
            return sim;
        }
        var sim=Fixture();var goal=sim.Base(1).Position;
        var gun=sim.Spawn(0,Kind.Artillery,goal+Vector2.Left*9);sim.RefreshVision();
        sim.Order(gun,"advance",-1,goal,"Player attack-move into fortified base",true);
        var origin=gun.Position;
        for(int i=0;i<360;i++)sim.Tick(1f/30);
        check(gun.Position.DistanceTo(origin)>1,"blocked advance: battery approaches an enclosed core instead of remaining outside range");
        check(sim.Units.Any(u=>u.Team==1&&u.Building&&u.Hp<u.MaxHp),"blocked advance: approach results in real damage to a visible defending structure");
        check(gun.Action=="advance"&&gun.Goal==goal&&gun.Source=="Player"&&float.IsPositiveInfinity(gun.LockUntil),"blocked advance: recovery preserves the player's mission and authority");
        var held=Fixture();var sentry=held.Spawn(0,Kind.Artillery,held.Base(1).Position+Vector2.Left*9);
        held.Order(sentry,"hold",-1,sentry.Position,"Player hold",true);var heldOrigin=sentry.Position;
        for(int i=0;i<90;i++)held.Tick(1f/30);
        check(sentry.Position==heldOrigin,"blocked advance: a held battery does not acquire an unsolicited advance");
        var sealedMap=Fixture();var blocked=sealedMap.Spawn(0,Kind.Tank,new(8,8));
        foreach(var delta in new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down})sealedMap.Rocks.Add(new Vector2I(8,8)+delta);
        sealedMap.Order(blocked,"advance",-1,sealedMap.Base(1).Position,"Enclosed unit",true);
        long before=sealedMap.RepathComputations;
        for(int i=0;i<150;i++)sealedMap.Tick(1f/30);
        check(sealedMap.RepathComputations-before<=5,"blocked advance: impossible routes retry at bounded intervals instead of every tick");
        check(blocked.Position==new Vector2(8,8),"blocked advance: partial route never crosses impassable terrain");
    }
}
