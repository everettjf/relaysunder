// MissileDefenseTests.cs — 回归验证：推进来袭导弹探测与拦截规则。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Fixture、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：推进来袭导弹探测与拦截规则。</summary>
public static class MissileDefenseTests
{
    private static (Simulation Sim,Unit Defense,Unit Target,Unit Power) Fixture()
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
        var power=sim.Spawn(0,Kind.PowerPlant,new(5,12));var target=sim.Spawn(0,Kind.Refinery,new(8,8));var defense=sim.Spawn(0,Kind.Aegis,new(8,10));sim.RefreshVision();
        return(sim,defense,target,power);
    }
    /// <summary>按固定 30 Hz 推进夹具世界，供后续断言观察拦截结果。</summary>
    private static void Run(Simulation sim,int frames=100){for(int i=0;i<frames;i++)sim.Tick(1f/30);}
    /// <summary>回归验证：推进来袭导弹探测与拦截规则；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var single=Fixture();single.Sim.Shells.Add(new(1,new(14,8),single.Target.Position,0,3,true));Run(single.Sim);
        check(single.Target.Hp==single.Target.MaxHp&&single.Sim.Shells.Count==0,"point defense destroys cruise missile before it damages target");
        var salvo=Fixture();for(int i=0;i<2;i++)salvo.Sim.Shells.Add(new(1,new(14,8),salvo.Target.Position,0,3,true));Run(salvo.Sim);
        check(salvo.Target.Hp==salvo.Target.MaxHp-180,"simultaneous missile salvo saturates one defense cooldown");
        var outage=Fixture();outage.Power.Hp=0;outage.Sim.Shells.Add(new(1,new(14,8),outage.Target.Position,0,3,true));Run(outage.Sim);
        check(outage.Target.Hp==outage.Target.MaxHp-180,"low power prevents missile interception");
        var emp=Fixture();emp.Defense.DisabledUntil=10;emp.Sim.Shells.Add(new(1,new(14,8),emp.Target.Position,0,3,true));Run(emp.Sim);
        check(emp.Target.Hp==emp.Target.MaxHp-180,"disabled point defense cannot intercept");
        var shell=Fixture();shell.Sim.Shells.Add(new(1,new(14,8),shell.Target.Position,0,3));Run(shell.Sim);
        check(shell.Target.Hp==shell.Target.MaxHp-78,"point defense does not intercept ordinary artillery shells");
        var friendly=Fixture();friendly.Sim.Shells.Add(new(0,new(14,8),new(8,8),0,3,true));Run(friendly.Sim,45);
        check(friendly.Sim.Shells.Count==1&&friendly.Defense.Cooldown<=0,"point defense ignores allied missile traffic");
        check(!Combat.CanTarget(single.Defense,single.Target)&&!Combat.CanTarget(single.Defense,single.Sim.Spawn(1,Kind.Hornet,new(9,10))),"missile interception does not grant ground or aircraft weapons");
        var persistence=Fixture();persistence.Defense.Faction=Faction.Resonance;persistence.Sim.Shells.Add(new(1,new(14,8),persistence.Target.Position,0,3,true));
        for(int i=0;i<60&&persistence.Sim.Interceptions.Count==0;i++)persistence.Sim.Tick(1f/30);
        check(persistence.Sim.Interceptions.Count==1&&persistence.Defense.Cooldown>2,"interception emits visual event and starts cooldown");
        persistence.Defense.Faction=Faction.Bastion;
        check(persistence.Sim.Interceptions.Single().SourceFaction==Faction.Resonance,
            "interception visual retains launch faction after defender changes");
        var intercepted=persistence.Sim.Interceptions.Single();
        var impactPosition=intercepted.To;
        Run(persistence.Sim,3);
        check(intercepted.Missile.From==new Vector2(14,8)&&intercepted.Missile.To==persistence.Target.Position&&
            intercepted.To==impactPosition&&!persistence.Sim.Shells.Contains(intercepted.Missile),
            "interception retains removed missile trajectory and fixed impact time");
        var loaded=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(persistence.Sim.Snapshot())));
        loaded.Shells.Add(new(1,new(12,8),persistence.Target.Position,loaded.Time,loaded.Time+1,true));Run(loaded,35);
        check(loaded.Get(persistence.Target.Id)!.Hp==persistence.Target.MaxHp-180,"save restore preserves interception cooldown against follow-up missile");
    }
}
