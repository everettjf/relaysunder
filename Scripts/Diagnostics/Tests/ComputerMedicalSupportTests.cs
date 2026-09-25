// ComputerMedicalSupportTests.cs — 回归验证：为受损军队安排付费医疗补充，避免被可选科技预算阻塞。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Fixture、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
/// <summary>回归验证：为受损军队安排付费医疗补充，避免被可选科技预算阻塞。</summary>
internal static class ComputerMedicalSupportTests
{
    private static Simulation Fixture()
    {
        var sim=new Simulation(5){Time=480};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
        foreach(var ore in sim.Ores)ore.Amount=0;
        sim.Spawn(1,Kind.Refinery,new(84,29));sim.Spawn(1,Kind.Factory,new(82,23));
        sim.Spawn(1,Kind.PowerPlant,new(80,27));sim.Spawn(1,Kind.PowerPlant,new(80,31));
        sim.Spawn(1,Kind.Harvester,new(85,30));sim.Spawn(1,Kind.Harvester,new(86,30));
        sim.Spawn(1,Kind.Shipyard,new(85,20));sim.Spawn(1,Kind.Tidebreaker,new(84,18));
        foreach(var p in new[]{new Vector2(83,25),new Vector2(84,27),new Vector2(86,27),new Vector2(85,28)})
        {var u=sim.Spawn(1,Kind.Tank,p);u.Hp=20;sim.Order(u,"retreat",-1,p,"Emergency: critical health under threat");u.Source="Rules";}
        sim.Teams[1].Credits=638;sim.RefreshVision();return sim;
    }
    /// <summary>回归验证：为受损军队安排付费医疗补充，避免被可选科技预算阻塞；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        var sim=Fixture();var factory=sim.Units.Single(u=>u.Team==1&&u.Kind==Kind.Factory);
        check(sim.ComputerTechnologyReserve(1)>sim.Teams[1].Credits,"Medical recovery fixture reproduces unattainable naval saving target");
        float funds=sim.Teams[1].Credits,spent=sim.Teams[1].Spent;
        sim.Tick(1f/30);
        check(factory.Queue.Any(q=>q.Kind==Kind.Medic)&&sim.Teams[1].Credits==funds-Content.Get(Kind.Medic).Cost&&sim.Teams[1].Spent==spent+Content.Get(Kind.Medic).Cost,"Wounded army gets an ordinarily paid repair rover before optional naval savings");
        check(!sim.RecruitRecoveryMedic(1,64,1),"Queued repair rover prevents duplicate medical procurement");
        var saved=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(!saved.RecruitRecoveryMedic(1,64,1),"Saved repair queue preserves duplicate protection");
        var patients=sim.Units.Where(u=>u.Team==1&&u.Kind==Kind.Tank).ToArray();
        for(int tick=0;tick<3600;tick++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(patients.Count(u=>u.Hp>=u.MaxHp*.6f)>=3&&sim.Teams[1].Spent>spent+Content.Get(Kind.Medic).Cost&&sim.Teams[1].Credits>=0,"Repair rover actually restores stranded troops using paid repairs");
        sim=Fixture();sim.Teams[1].Credits=Content.Get(Kind.Medic).Cost+89;
        check(!sim.RecruitRecoveryMedic(1,64,1),"Medical procurement preserves a minimum paid repair budget");
        sim=Fixture();foreach(var u in sim.Units.Where(u=>u.Kind==Kind.Tank))u.Hp=u.MaxHp;
        check(!sim.RecruitRecoveryMedic(1,64,1),"Healthy army does not trigger emergency medical procurement");
        sim=Fixture();
        check(!sim.RecruitRecoveryMedic(1,sim.ReservedMobileCount(1),1),"Medical procurement respects reserved population limit");
    }
}
