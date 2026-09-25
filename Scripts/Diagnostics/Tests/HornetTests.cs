// HornetTests.cs — 回归验证Hornet 飞行器的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证Hornet 飞行器的正常路径与边界条件。</summary>
public static class HornetTests
{
    /// <summary>回归验证Hornet 飞行器的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};
        sim.Rocks.Clear();sim.Teams[0].Credits=1000;
        foreach(var u in sim.Units.Where(u=>!u.Building))u.Hp=0;
        sim.Spawn(0,Kind.PowerPlant,new(3,12));
        var bay=sim.Spawn(0,Kind.DroneBay,new(8,8));
        check(sim.Enqueue(0,Kind.Hornet,bay.Id,out _),"Hornet can be produced by drone bay");
        for(int i=0;i<330;i++)sim.Tick(1f/30);
        var hornet=sim.Units.Single(u=>u.Kind==Kind.Hornet);
        check(hornet.Airborne&&hornet.Armed&&hornet.MaxHp==85,"Hornet is independent armed air entity");
        hornet.Position=new(10,10);hornet.LockUntil=0;
        var victim=sim.Spawn(1,Kind.Harvester,new(12,10));sim.RefreshVision();
        check(sim.Apply(hornet.Id,hornet.Revision,"attack",victim.Id,"test",true),"Hornet accepts visible ground attack intent");
        float hp=victim.Hp;sim.Tick(.1f);
        check(BattleObservation.TargetsInRange(sim,hornet)==1,"Hornet firing fact counts visible compatible target in range");
        check(victim.Hp<hp&&sim.Shots.Any(s=>s.FromAir&&!s.ToAir),"Hornet damages ground target with airborne tracer origin");
        var air=sim.Spawn(1,Kind.Wisp,new(11,10));sim.RefreshVision();
        check(BattleObservation.TargetsInRange(sim,hornet)==1,"Hornet firing fact excludes nearby air targets");
        check(!sim.Apply(hornet.Id,hornet.Revision,"attack",air.Id,"test",true)&&Combat.Damage(hornet,air)==0,"Hornet cannot attack airborne scouts");
        check(!sim.Apply(hornet.Id,hornet.Revision,"capture",20000,"test",true)&&!sim.Apply(hornet.Id,hornet.Revision,"scout",30001,"test",true),"attack drone rejects infantry capture and scout-only missions");
        check(Combat.Damage(victim,hornet)==0&&Combat.Damage(sim.Base(1),hornet)==0,"ground weapons cannot retaliate against aircraft");
        var defense=sim.Spawn(1,Kind.Sentinel,new(13,10));sim.RefreshVision();
        for(int i=0;i<180;i++)sim.Tick(1f/30);
        check(!hornet.Alive&&defense.Alive,"Sentinel destroys a nearby Hornet before losing its structure");
        var saved=sim.Spawn(0,Kind.Hornet,new(5,5));saved.AiLevel=0;
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.Get(saved.Id) is {Kind:Kind.Hornet,AiLevel:0,Airborne:true},"Hornet type and per-unit AI level survive save restore");
        saved.Position=new(10,10);sim.RefreshVision();
        var choices=TacticsRequestBuilder.PackedAirChoices(sim,new[]{saved},BattleObservation.Observe(sim,new[]{saved}),true);
        check(!choices[saved.Id].Contains("retreat:-1")&&!choices[saved.Id].Contains($"attack:{air.Id}")&&choices[saved.Id].Contains("hold:-1"),"packed air choices respect basic AI and enemy target layers");
        var revisions=new System.Collections.Generic.Dictionary<int,int>{{saved.Id,saved.Revision}};
        var decoded=TacticsRequestBuilder.DecodePackedAir($"{{\"{saved.Id}\":\"hold:-1\"}}",revisions,choices).Single();
        check(decoded.Id==saved.Id&&decoded.Revision==saved.Revision&&decoded.Action=="hold","packed air decoder preserves per-unit identity and revision");
        foreach(var invalid in new[]{"{}",$"{{\"{saved.Id}\":\"retreat:-1\"}}",$"{{\"{saved.Id}\":\"hold:-1\",\"{saved.Id}\":\"hold:-1\"}}"})
        {
            bool rejected=false;try{TacticsRequestBuilder.DecodePackedAir(invalid,revisions,choices);}catch(System.Text.Json.JsonException){rejected=true;}
            check(rejected,"packed air rejects missing, forbidden or duplicate unit decisions");
        }
    }
}
