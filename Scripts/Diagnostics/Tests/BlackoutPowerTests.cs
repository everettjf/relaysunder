// BlackoutPowerTests.cs — 回归验证断电行为的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
/// <summary>回归验证断电行为的正常路径与边界条件。</summary>
public static class BlackoutPowerTests
{
    /// <summary>回归验证断电行为的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(0,Faction.Veil,Faction.Bastion,expandedMap:false){ComputerEnabled=false,Time=100};
        sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        sim.Teams[0].Credits=2000;sim.Teams[1].Credits=2000;
        sim.Spawn(0,Kind.Factory,new(3,13));sim.Spawn(0,Kind.PowerPlant,new(2,15));
        var generator=sim.Spawn(1,Kind.PowerPlant,new(13,8));
        var factory=sim.Spawn(1,Kind.Factory,new(18,14));
        var scout=sim.Spawn(0,Kind.Wisp,new(11,8));
        sim.RefreshVision();
        check(sim.Enqueue(1,Kind.Tank,factory.Id,out _)&&sim.Supply(1)==100,"blackout grid: funded production starts with full supply");
        check(sim.CastSupport(0,generator.Position,out _),"blackout grid: observed enemy generator accepts support target");
        for(int i=0;i<90;i++)sim.Tick(1f/30);
        check(generator.DisabledUntil>sim.Time&&factory.DisabledUntil<=sim.Time&&sim.Supply(1)==20&&sim.BuildingEfficiency(factory)==.35f,
            "blackout grid: disabled generator slows remote factory without disabling it");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        var savedFactory=restored.Get(factory.Id)!;var savedGenerator=restored.Get(generator.Id)!;
        check(restored.Supply(1)==20&&restored.BuildingEfficiency(savedFactory)==.35f,"blackout grid: loading preserves loss of supply");
        float remaining=savedFactory.Queue[0].Remaining;restored.Tick(1);
        check(Math.Abs(remaining-savedFactory.Queue[0].Remaining-.35f)<.001f,"blackout grid: remote production advances at low-power rate");
        restored.Time=savedGenerator.DisabledUntil;
        remaining=savedFactory.Queue[0].Remaining;restored.Tick(1);
        check(restored.Supply(1)==100&&Math.Abs(remaining-savedFactory.Queue[0].Remaining-1)<.001f,
            "blackout grid: expiry restores power and full production rate");
        savedGenerator.DisabledUntil=restored.Time+10;savedGenerator.Hp=0;
        restored.Time+=11;
        check(restored.Supply(1)==20,"blackout grid: destroyed generator does not return after expiry");
    }
}
