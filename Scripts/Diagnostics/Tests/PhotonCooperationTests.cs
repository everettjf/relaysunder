// PhotonCooperationTests.cs — 回归验证光子协作的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证光子协作的正常路径与边界条件。</summary>
public static class PhotonCooperationTests
{
    /// <summary>回归验证光子协作的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        (Simulation sim,Unit tower,Unit target,Unit[] donors) Fixture()
        {
            var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            for(int i=0;i<4;i++)sim.Spawn(0,Kind.PowerPlant,new(2,i+12));
            var tower=sim.Spawn(0,Kind.PhotonArray,new(8,8));
            var donors=new[]{sim.Spawn(0,Kind.PhotonArray,new(6,8)),sim.Spawn(0,Kind.PhotonArray,new(8,5)),sim.Spawn(0,Kind.PhotonArray,new(5,7))};
            var target=sim.Spawn(1,Kind.Tank,new(12,8));sim.RefreshVision();return(sim,tower,target,donors);
        }
        var f=Fixture();float hp=f.target.Hp;f.sim.Tick(1);
        check(f.target.Hp==hp-160&&f.sim.Shots.Count(s=>s.PhotonLink)==2,"photon: at most two partners focus a double-strength shot");
        check(f.donors[0].Cooldown>1&&f.donors[1].Cooldown>1&&f.donors[2].Cooldown<=0,"photon: nearest contributors consume their firing opportunity only");
        int beams=f.sim.Shots.Count(s=>s.Photon&&!s.PhotonLink);f.sim.Tick(.1f);
        check(f.target.Hp==hp-160&&beams==1,"photon: consumed contributors do not duplicate damage");
        var blocked=Fixture();blocked.sim.Rocks.Add(new(7,8));blocked.donors[1].DisabledUntil=10;blocked.donors[2].Cooldown=10;blocked.sim.RefreshVision();hp=blocked.target.Hp;blocked.sim.Tick(1);
        check(blocked.target.Hp==hp-80&&!blocked.sim.Shots.Any(s=>s.PhotonLink),"photon: blocked, disabled and cooling towers cannot contribute");
        var unfinished=Fixture();foreach(var donor in unfinished.donors)donor.Construction=5;hp=unfinished.target.Hp;unfinished.sim.Tick(1);
        check(unfinished.target.Hp==hp-80,"photon: unfinished arrays cannot amplify beams");
    }
}
