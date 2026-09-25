// SignalSuperweaponTests.cs — 回归验证：推进信号尖塔充能、电脑选点与风暴施放。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
/// <summary>回归验证：推进信号尖塔充能、电脑选点与风暴施放。</summary>
public static class SignalSuperweaponTests
{
    /// <summary>回归验证：推进信号尖塔充能、电脑选点与风暴施放；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(playerFaction:Faction.Resonance,enemyFaction:Faction.Veil){ComputerEnabled=false};
        var spire=sim.Spawn(0,Kind.SignalSpire,new(5,5));
        for(int i=0;i<5;i++)sim.Spawn(0,Kind.PowerPlant,new(3+i,4));
        var enemy=sim.Spawn(1,Kind.Tank,new(6,6));sim.RefreshVision();
        check(spire.Building&&!spire.Armed&&Content.Get(Kind.SignalSpire).Owner==Faction.Resonance,"signal spire is an unarmed exclusive structure");
        check(!sim.CastSignalStorm(0,new(6,6),out _),"signal storm cannot fire before charging");
        sim.Tick(1f/30);check(spire.SignalCharge>0,"powered completed signal spire charges in real simulation ticks");
        spire.DisabledUntil=100;float charge=spire.SignalCharge;sim.Tick(1f/30);
        check(spire.SignalCharge==charge,"disabled spire cannot charge");spire.DisabledUntil=0;
        spire.SignalCharge=Simulation.SignalChargeSeconds;
        var versioned=sim.Snapshot();check(versioned.Version==6,"Resonance snapshots declare the new save version");
        versioned.Version=5;bool oldRejected=false;
        try{SaveGame.Decode(SaveGame.Encode(versioned));}catch(System.IO.InvalidDataException){oldRejected=true;}
        check(oldRejected,"new faction state cannot masquerade as a legacy save version");
        var snapshot=SaveGame.Encode(sim.Snapshot());var restored=Simulation.Restore(SaveGame.Decode(snapshot));
        check(restored.ReadySignalSpire(0)!=null&&restored.WorldHash()==sim.WorldHash(),"charged spire survives save restore");
        var playback=ReplayRunner.CreateWorld(new ReplayLog{Version=2,InitialSnapshot=snapshot});sim.Recording=true;
        check(sim.CastSignalStorm(0,new(6,6),out _)&&spire.SignalCharge==0,"signal storm consumes charge and creates a telegraphed field");
        foreach(var entry in sim.Replay)ReplayRunner.ApplyEntry(playback,entry);
        check(playback.Supports.Count==1&&playback.WorldHash()==sim.WorldHash(),"signal storm replay includes field state and consumed charge");
        check(sim.WeaponRecoveryRate(enemy)==1,"signal storm grants its defender the full warning window");
        sim.Time+=3;
        check(sim.WeaponRecoveryRate(enemy)==.25f,"signal storm quarters hostile surface weapon recovery");
        var hash=sim.WorldHash();var field=sim.Supports[0];sim.Supports[0]=field with{Target=new(7,7)};
        check(sim.WorldHash()!=hash,"signal field target participates in deterministic digest");sim.Supports[0]=field;
        var ai=Simulation.Restore(SaveGame.Decode(snapshot));
        check(ai.ComputerSignalStormTarget(0)==null,"computer preserves signal charge against an isolated target");
        ai.Spawn(1,Kind.Tank,new(6,7));ai.Spawn(1,Kind.Rocket,new(7,6));ai.RefreshVision();
        check(ai.ComputerSignalStormTarget(0)!=null,"computer identifies a visible hostile surface cluster");
        ai.TickComputerSignalStorm(0);
        check(ai.Supports.Count==1&&ai.Supports[0].Superweapon&&ai.ReadySignalSpire(0)==null,"computer fires its own charged signal spire");
        var invalid=ai.Snapshot();invalid.Supports[0]=invalid.Supports[0] with{Faction=Faction.Veil};
        bool rejected=false;try{SaveGame.Decode(SaveGame.Encode(invalid));}catch(System.IO.InvalidDataException){rejected=true;}
        check(rejected,"save validation rejects a foreign-faction signal superweapon record");
        spire.Hp=0;check(sim.WeaponRecoveryRate(enemy)==1,"destroying the signal spire immediately stops its active field");
    }
}
