// NavalRepairTests.cs — 回归验证海军维修的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
/// <summary>回归验证海军维修的正常路径与边界条件。</summary>
public static class NavalRepairTests
{
    /// <summary>回归验证海军维修的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(2,expandedMap:false){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);
        var yard=sim.Spawn(0,Kind.Shipyard,new(8,5));sim.Spawn(0,Kind.PowerPlant,new(8,8));
        var ship=sim.Spawn(0,Kind.Tidebreaker,new(8,4));ship.Hp=60;
        float funds=sim.Teams[0].Credits;sim.Tick(.5f);
        check(Math.Abs(ship.Hp-66)<.01f&&Math.Abs(sim.Teams[0].Credits-(funds-6))<.01f,"shipyard repairs vessel at 12 HP/sec and charges restored HP");
        yard.DisabledUntil=sim.Time+10;sim.Tick(.5f);check(ship.Hp==66,"disabled shipyard cannot repair vessels");yard.DisabledUntil=0;
        sim.Teams[0].Credits=0;sim.Tick(.5f);check(ship.Hp==66,"shipyard repairs stop when credits run out");sim.Teams[0].Credits=1200;
        ship.Position=new(14,3);ship.Goal=ship.Position;ship.Hp=30;ship.AiLevel=1;sim.TickHybridAi();
        check(ship.ServiceBay==yard.Id&&ship.Action=="retreat"&&ship.Path.Count>0,"critical tactical frigate returns to reachable shipyard");
        check(!sim.Apply(ship.Id,ship.Revision,"advance",-1,"Interrupt repairs",true)&&sim.AiReviewReason(ship)=="","model scheduling and application preserve active naval service");
        var loaded=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(loaded.Get(ship.Id)!.ServiceBay==yard.Id,"naval repair assignment survives validated save round trip");
        for(int i=0;i<1800;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(ship.Hp==ship.MaxHp&&ship.ServiceBay==-1&&sim.SeaWalkable(Simulation.Cell(ship.Position)),"frigate completes return and repairs without leaving sea");
        ship.Hp=30;sim.Order(ship,"hold",-1,ship.Position,"Player hold",true);sim.TickHybridAi();
        check(ship.ServiceBay==-1&&ship.Source=="Player","manual hold prevents automatic shipyard return");
    }
}
