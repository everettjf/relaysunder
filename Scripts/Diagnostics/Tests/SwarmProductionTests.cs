// SwarmProductionTests.cs — 回归验证大规模生产的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证大规模生产的正常路径与边界条件。</summary>
public static class SwarmProductionTests
{
    /// <summary>回归验证大规模生产的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
        sim.Spawn(0,Kind.PowerPlant,new(4,12));
        var bay=sim.Spawn(0,Kind.DroneBay,new(5,12));
        sim.Teams[0].Credits=20000;
        // Funded production fixture: every drone must pass the real queue, price and build timer.
        for(int frame=0;frame<21000&&sim.MobileCount(0)<Simulation.UnitCap;frame++)
        {
            if(bay.Queue.Count<5&&sim.ReservedMobileCount(0)<Simulation.UnitCap)
                if(!sim.Enqueue(0,Kind.Hornet,bay.Id,out var error))throw new Exception(error);
            sim.Tick(1f/30);
        }
        check(sim.MobileCount(0)==64&&bay.Queue.Count==0,"swarm production: 64 drones complete through paid timed production");
        check(Math.Abs(sim.Teams[0].Credits-(20000-64*Content.Get(Kind.Hornet).Cost))<.01f,"swarm production: all 64 drones paid at normal price");
        float credits=sim.Teams[0].Credits;
        check(!sim.Enqueue(0,Kind.Hornet,bay.Id,out var limit)&&limit.Contains("64")&&sim.Teams[0].Credits==credits,"swarm production: 65th order refused without charging");
        var loaded=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(loaded.MobileCount(0)==64&&!loaded.Enqueue(0,Kind.Hornet,bay.Id,out _),"swarm production: full army survives validated save round trip with cap intact");
        loaded.Units.First(u=>u.Team==0&&u.Kind==Kind.Hornet).Hp=0;
        check(loaded.Enqueue(0,Kind.Hornet,bay.Id,out _)&&loaded.ReservedMobileCount(0)==64,"swarm production: casualty frees one replacement slot");
        credits=loaded.Teams[0].Credits;
        check(!loaded.Enqueue(0,Kind.Hornet,bay.Id,out _)&&loaded.Teams[0].Credits==credits,"swarm production: queued replacement reserves the final slot");
        check(loaded.CancelProduction(loaded.Get(bay.Id)!)&&loaded.ReservedMobileCount(0)==63&&loaded.Teams[0].Credits==credits+Content.Get(Kind.Hornet).Cost,"swarm production: cancellation releases capacity and refunds replacement");
        check(Difficulties.Get(OpponentDifficulty.Standard).ArmyTarget==Simulation.UnitCap&&Difficulties.Get(OpponentDifficulty.Veteran).ArmyTarget==Simulation.UnitCap,"swarm production: standard and veteran can target the same army size as the player");
    }
}
