// ArtilleryRallyTests.cs — 回归验证火炮集结的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证火炮集结的正常路径与边界条件。</summary>
public static class ArtilleryRallyTests
{
    /// <summary>回归验证火炮集结的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.MutableUnits.Clear();
        sim.Spawn(0,Kind.Base,new(0,0));sim.Spawn(1,Kind.Base,new(23,19));
        sim.Spawn(0,Kind.PowerPlant,new(3,15));var factory=sim.Spawn(0,Kind.Factory,new(4,10));factory.Rally=new(6,10);
        sim.Spawn(0,Kind.Wisp,new(8,10));var target=sim.Spawn(1,Kind.Refinery,new(10,10));sim.RefreshVision();
        float credits=sim.Teams[0].Credits;
        check(sim.Enqueue(0,Kind.Artillery,factory.Id,out _)&&sim.Teams[0].Credits==credits-Content.Get(Kind.Artillery).Cost,
            "artillery rally: factory accepts paid siege production");
        Unit? gun=null;bool deployedInTransit=false;
        for(int i=0;i<1200;i++)
        {
            sim.Tick(1f/30);gun=sim.Units.FirstOrDefault(u=>u.Kind==Kind.Artillery);
            if(gun==null)continue;
            if(gun.Path.Count>0&&gun.Deployed>0)deployedInTransit=true;
            if(gun.Path.Count==0)break;
        }
        check(gun!=null&&gun.Path.Count==0&&gun.Position.DistanceTo(factory.Rally)<.5f&&!deployedInTransit,
            "artillery rally: produced crawler travels without deploying and actually arrives");
        int gunId=gun!.Id,targetId=target.Id;
        sim=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));gun=sim.Get(gunId)!;target=sim.Get(targetId)!;
        for(int i=0;i<15;i++)sim.Tick(1f/30);
        check(sim.Shells.Count==0,"artillery rally: arrival still requires deployment time");
        bool launched=false;
        for(int i=0;i<120;i++){sim.Tick(1f/30);launched|=sim.Shells.Any(s=>s.Team==0);}
        GD.Print($"ARTILLERY_RALLY deployment={gun.Deployed:F2} action={gun.Action} source={gun.Source} targetHp={target.Hp:F1}");
        check(launched&&target.Hp<target.MaxHp&&gun.Source=="Rally", "artillery rally: saved stationary crawler deploys and damages visible target without another order");
    }
}
