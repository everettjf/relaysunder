// MiningTrafficTests.cs — 回归验证采矿交通的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证采矿交通的正常路径与边界条件。</summary>
internal static class MiningTrafficTests
{
    /// <summary>回归验证采矿交通的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    internal static void Run(Action<bool,string> check)
    {
        foreach(var kind in new[]{Kind.Tank,Kind.Harvester,Kind.Tidebreaker})
        foreach(bool obstruction in new[]{false,true})
        {
            var crossing=new Simulation(2){ComputerEnabled=false};crossing.MutableUnits.RemoveAll(u=>!u.Building);crossing.Rocks.Clear();
            float row=kind==Kind.Tidebreaker?8:18;
            if(obstruction)crossing.Rocks.Add(new(22,(int)row));
            var left=new Vector2(20,row);var right=new Vector2(24,row);
            var a=crossing.Spawn(0,kind,left);var b=crossing.Spawn(0,kind,right);
            crossing.Order(a,"move",-1,right,"Player crossing order",true);crossing.Order(b,"move",-1,left,"Player crossing order",true);
            bool legal=true;
            for(int tick=0;tick<1200;tick++)
            {
                crossing.Tick(1f/30);
                legal&=crossing.CanMoveTo(a,a.Position)&&crossing.CanMoveTo(b,b.Position);
            }
            GD.Print($"SURFACE_CROSSING {kind} obstruction={obstruction} a={a.Position} path={a.Path.Count} b={b.Position} path={b.Path.Count}");
            check(legal&&a.Position.DistanceTo(right)<.25f&&b.Position.DistanceTo(left)<.25f&&a.Path.Count==0&&b.Path.Count==0,
                $"surface traffic {kind}/{obstruction}: opposing manual trips pass and arrive on legal terrain");
            check(a.Source=="Player"&&b.Source=="Player"&&a.Goal==right&&b.Goal==left,
                $"surface traffic {kind}/{obstruction}: passing preserves both player destinations and ownership");
        }
        var firing=new Simulation{ComputerEnabled=false};firing.MutableUnits.RemoveAll(u=>!u.Building);firing.Rocks.Clear();
        var batteryA=firing.Spawn(0,Kind.Artillery,new(20,18));var batteryB=firing.Spawn(0,Kind.Artillery,new(20.6f,18));
        firing.Spawn(1,Kind.Tank,new(24,18));
        firing.Order(batteryA,"advance",-1,new(22,18),"Advance until contact",true);
        firing.Order(batteryB,"advance",-1,new(19,18),"Advance until contact",true);
        batteryA.Deployed=batteryB.Deployed=2;firing.RefreshVision();firing.Tick(1f/30);
        check(firing.Shells.Count==2&&batteryA.Position.Y==18&&batteryB.Position.Y==18,
            "surface traffic: batteries stopped to fire are not treated as opposing moving traffic");
        // Reproduce the rejected coastal opening, without changing ore or refinery
        // geometry to hide the head-on traffic failure.
        foreach(int wall in new[]{0,-1,1})
        {
            var sim=new Simulation(2);
            if(wall!=0)for(int x=36;x<40;x++)sim.Rocks.Add(new(x,18+wall));
            sim.Ores[1].Position=new(40,19);
            var worker=sim.Units.Single(u=>u.Team==1&&u.Kind==Kind.Harvester);
            worker.Position=new(40,18);sim.Order(worker,"harvest",sim.Ores[1].Id,sim.Ores[1].Position,"Mining traffic regression",manual:true);
            sim.RefreshVision();
            bool valid=true;
            for(int i=0;i<4500;i++)
            {
                sim.TickHybridAi();sim.Tick(1f/30);
                valid&=sim.Units.Where(u=>u.Alive&&u.Kind==Kind.Harvester).All(u=>sim.Terrain(Simulation.Cell(u.Position)));
            }
            GD.Print($"MINING_TRAFFIC wall={wall} earned={sim.Teams[1].Earned} produced={sim.Teams[1].Produced}");
            check(sim.Teams[1].Earned>=1600&&sim.Teams[1].Produced>=8,
                $"mining traffic {wall}: original head-on coastal geometry sustains income and paid production");
            check(valid&&worker.Source=="Player"&&float.IsPositiveInfinity(worker.LockUntil)&&worker.Action=="harvest"&&worker.Target==sim.Ores[1].Id,
                $"mining traffic {wall}: stays on legal terrain and preserves manual mining assignment");
        }
    }
}
