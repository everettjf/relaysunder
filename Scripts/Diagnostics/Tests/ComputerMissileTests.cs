// ComputerMissileTests.cs — 回归验证电脑导弹运用的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证电脑导弹运用的正常路径与边界条件。</summary>
public static class ComputerMissileTests
{
    /// <summary>回归验证电脑导弹运用的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){Time=240};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();sim.Teams[1].Credits=0;
        var carrier=sim.Spawn(1,Kind.Atlas,new(17,10));var scout=sim.Spawn(1,Kind.Wisp,new(7,10));
        sim.Order(scout,"hold",-1,scout.Position,"Test spotter",true);sim.RefreshVision();
        Array.Clear(sim.Explored);sim.TickHybridAi();
        check(carrier.Action=="hold","computer missile battery refuses unscouted route");
        for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Explored[1,x,y]=true;
        sim.Time+=4;sim.TickHybridAi();
        check(carrier.Source=="Rules"&&carrier.Action=="move"&&carrier.Goal.X<17,"computer missile battery advances along explored route toward visible structure");
        sim.Order(carrier,"hold",-1,carrier.Position,"Reassess");carrier.Source="Pending";sim.Time+=2;
        var defense=sim.Spawn(0,Kind.Turret,new(15,10));sim.RefreshVision();sim.TickHybridAi();
        check(carrier.Action=="hold","computer missile battery rejects route through observed turret coverage");
        defense.Hp=0;carrier.RepathAt=0;sim.TickHybridAi();
        for(int i=0;i<1200;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(sim.Base(0).Hp<sim.Base(0).MaxHp&&carrier.Position.DistanceTo(sim.Base(0).Position)>=carrier.MinRange,"computer battery relocates, deploys and damages core from stand-off range");
        var player=new Simulation(expandedMap:false){ComputerEnabled=false};player.MutableUnits.RemoveAll(u=>!u.Building);player.Rocks.Clear();
        var playerCarrier=player.Spawn(0,Kind.Atlas,new(5,10));playerCarrier.AiLevel=1;
        player.Spawn(0,Kind.Wisp,new(18,10));player.RefreshVision();Array.Clear(player.Explored);
        player.TickHybridAi();check(playerCarrier.Action=="hold","player Tactical missile refuses an unexplored route");
        for(int x=0;x<player.Width;x++)for(int y=0;y<player.Height;y++)player.Explored[0,x,y]=true;
        player.Time+=4;player.TickHybridAi();
        check(playerCarrier.Source=="Rules"&&playerCarrier.Action=="move"&&playerCarrier.Goal.X>5,"player Tactical missile advances toward observed building with computer disabled");
        player.Order(playerCarrier,"hold",-1,playerCarrier.Position,"Player holds battery",true);playerCarrier.LockUntil=float.PositiveInfinity;
        player.Time+=4;player.TickHybridAi();
        check(playerCarrier.Source=="Player"&&playerCarrier.Action=="hold","player manual battery hold overrides automatic positioning");
        playerCarrier.AiLevel=0;playerCarrier.LockUntil=0;playerCarrier.Source="Pending";player.Time+=4;player.TickHybridAi();
        check(playerCarrier.Action=="hold","Basic player missile retains stationary acquisition behavior");
        var economy=new Simulation(expandedMap:false){Time=240};economy.Teams[1].Credits=10000;
        economy.Spawn(1,Kind.PowerPlant,new(20,13));economy.Spawn(1,Kind.PowerPlant,new(22,13));economy.Spawn(1,Kind.PowerPlant,new(22,16));
        economy.Spawn(1,Kind.Refinery,new(18,13));economy.Spawn(1,Kind.Barracks,new(18,10));economy.Spawn(1,Kind.Factory,new(21,7));economy.Spawn(1,Kind.Harvester,new(20,11));
        var target=economy.Spawn(0,Kind.Refinery,new(2,2));economy.RefreshVision();economy.Tick(.1f);
        check(economy.CountWithQueues(1,Kind.Atlas)==0,"computer does not procure missiles from hidden structure knowledge");
        target.Position=new(18,5);target.Hp=10000;economy.RefreshVision();
        for(int i=0;i<1200;i++)economy.Tick(1f/30);
        check(economy.CountWithQueues(1,Kind.Atlas)==1,"computer funds exactly one carrier including queued production");
        check(economy.ReservedMobileCount(1)<=Difficulties.Get(economy.Difficulty).ArmyTarget,"missile procurement respects computer army cap");
    }
}
