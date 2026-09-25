// CruiseMissileTests.cs — 回归验证巡航导弹的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证巡航导弹的正常路径与边界条件。</summary>
public static class CruiseMissileTests
{
    /// <summary>回归验证巡航导弹的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
        var launcher=sim.Spawn(0,Kind.Atlas,new(6,8));var target=sim.Spawn(1,Kind.Refinery,new(14,8));
        sim.Order(launcher,"hold",-1,launcher.Position,"Test",true);sim.RefreshVision();
        for(int i=0;i<75;i++)sim.Tick(1f/30);
        check(sim.Shells.Count==0,"cruise carrier cannot fire on unseen distant structure");
        sim.Spawn(0,Kind.Wisp,new(13,8));sim.Rocks.Add(new(10,8));sim.RefreshVision();float hp=target.Hp;
        sim.Tick(1f/30);
        check(sim.Shells.Count==1&&sim.Shells[0].CruiseMissile&&target.Hp==hp,"scout vision enables delayed conventional missile over terrain");
        var friendly=sim.Spawn(0,Kind.Harvester,new(14,8.7f));var air=sim.Spawn(1,Kind.Wisp,new(14,8));
        var dodger=sim.Spawn(1,Kind.Harvester,new(14.7f,8));sim.Order(dodger,"move",-1,new(17,9),"Dodge",true);
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(restored.Shells.Single().CruiseMissile&&restored.Shells.Single().Impact==sim.Shells.Single().Impact,"in-flight cruise payload and deadline survive save restore");
        launcher.Hp=0;restored.Get(launcher.Id)!.Hp=0;
        for(int i=0;i<95;i++){sim.Tick(1f/30);restored.Tick(1f/30);}
        check(target.Hp==hp-180&&restored.Get(target.Id)!.Hp==target.Hp,"missile delivers conventional building damage after launcher destroyed and restore");
        check(friendly.Hp==friendly.MaxHp&&air.Hp==air.MaxHp&&dodger.Hp==dodger.MaxHp,$"cruise impact spares friendlies and air while moving ground units can dodge (friendly={friendly.Hp}, air={air.Hp}, dodger={dodger.Hp}, position={dodger.Position})");
        check(Combat.Damage(new Unit{Kind=Kind.Atlas},air)==0&&new Unit{Kind=Kind.Atlas}.MinRange==4,"cruise launcher excludes aircraft and has close-range blind zone");
        var setup=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};setup.MutableUnits.RemoveAll(u=>!u.Building);setup.Rocks.Clear();
        var battery=setup.Spawn(0,Kind.Atlas,new(7,8));var close=setup.Spawn(1,Kind.Harvester,new(10,8));setup.RefreshVision();
        for(int i=0;i<90;i++)setup.Tick(1f/30);
        check(setup.Shells.Count==0,"missile carrier cannot launch inside minimum range");
        close.Position=new(12,8);battery.Deployed=0;setup.RefreshVision();
        for(int i=0;i<57;i++)setup.Tick(1f/30);
        check(setup.Shells.Count==0,"missile carrier waits for stationary deployment");
        for(int i=0;i<6;i++)setup.Tick(1f/30);
        check(setup.Shells.Count==1&&setup.Shells[0].CruiseMissile,"deployed missile carrier launches after two seconds");
        var production=new Simulation(expandedMap:false){ComputerEnabled=false};production.Teams[0].Credits=5000;
        production.Spawn(0,Kind.PowerPlant,new(3,13));var factory=production.Spawn(0,Kind.Factory,new(5,13));
        check(production.Enqueue(0,Kind.Atlas,factory.Id,out _),"cruise carrier enters factory queue");
        for(int i=0;i<750;i++)production.Tick(1f/30);
        check(production.Units.Any(u=>u.Kind==Kind.Atlas&&u.Ready),"factory completes cruise carrier production");
    }
}
