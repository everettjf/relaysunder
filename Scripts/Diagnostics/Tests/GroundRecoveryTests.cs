// GroundRecoveryTests.cs — 回归验证：结束地面单位撤退休整并恢复战斗任务。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证：结束地面单位撤退休整并恢复战斗任务。</summary>
public static class GroundRecoveryTests
{
    /// <summary>回归验证：结束地面单位撤退休整并恢复战斗任务；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){Time=200};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        var soldiers=Enumerable.Range(0,4).Select(i=>sim.Spawn(1,Kind.Tank,new(18+i%2,10+i/2))).ToArray();
        foreach(var u in soldiers){sim.Order(u,"retreat",-1,u.Position,"Emergency: critical health under threat");u.Source="Rules";u.Path.Clear();u.Hp=u.MaxHp*.3f;}
        sim.TickHybridAi();check(soldiers.All(u=>u.Action=="retreat"),"ground recovery: damaged survivors keep recovering");
        foreach(var u in soldiers)u.Hp=u.MaxHp;
        sim=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        soldiers=soldiers.Select(u=>sim.Get(u.Id)!).ToArray();sim.TickHybridAi();
        check(soldiers.All(u=>u.Action=="hold"&&u.Source=="Pending"),"ground recovery: restored repaired survivors rejoin staging");
        sim.TickHybridAi();check(soldiers.All(u=>u.Action=="advance"),"ground recovery: recovered squad resumes real strike mission");
        var rover=sim.Spawn(1,Kind.Medic,new(20,12));sim.Order(rover,"retreat",-1,rover.Position,"Emergency: evade incoming artillery");rover.Source="Rules";rover.Path.Clear();
        soldiers[0].Position=new(19,12);soldiers[0].Hp=soldiers[0].MaxHp*.5f;
        sim.TickHybridAi();sim.TickHybridAi();
        check(rover.Action=="repair"&&rover.Target==soldiers[0].Id,"ground recovery: recovered rover resumes repair work");
        var player=sim.Spawn(0,Kind.Tank,new(3,10));sim.Order(player,"retreat",-1,player.Position,"Emergency recovery");player.Source="Rules";player.Path.Clear();sim.TickHybridAi();
        check(player.Action=="hold"&&player.Source=="Rules","ground recovery: player unit awaits orders instead of attacking automatically");
        sim.Order(player,"retreat",-1,player.Position,"Player retreat",true);player.Path.Clear();sim.TickHybridAi();
        check(player.Action=="retreat"&&player.Source=="Player","ground recovery: explicit player retreat remains untouched");
        var model=new Simulation(expandedMap:false){Time=220};model.Rocks.Clear();model.MutableUnits.RemoveAll(u=>!u.Building);
        var reserves=Enumerable.Range(0,4).Select(i=>model.Spawn(1,Kind.Tank,new(18+i%2,10+i/2))).ToArray();
        foreach(var u in reserves){model.Order(u,"retreat",-1,u.Position,"Model regroup retreat");u.LastDecisionAt=220;}
        model.Time=239;model.TickHybridAi();
        check(reserves.All(u=>u.Action=="retreat"&&u.Source=="Ollama"),"ground recovery: fresh model retreat remains authoritative");
        model.Time=241;model.TickHybridAi();model.TickHybridAi();
        check(reserves.All(u=>u.Action=="advance"&&u.Source=="Rules"),"ground recovery: expired safe model retreat returns the squad to local operations");
        var wounded=model.Spawn(1,Kind.Tank,new(20,12));wounded.Hp=wounded.MaxHp*.3f;
        model.Order(wounded,"retreat",-1,wounded.Position,"Model recovery");wounded.LastDecisionAt=200;model.TickHybridAi();
        check(wounded.Action=="retreat","ground recovery: model expiry does not send a critically wounded survivor back to battle");
    }
}
