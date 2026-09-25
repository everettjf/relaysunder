// MiningBenchmark.cs — 测量采矿流量与经济发展。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
/// <summary>测量采矿流量与经济发展。</summary>
public static class MiningBenchmark
{
    public static void Run(SceneTree tree)
    {
        try
        {
            for(int map=0;map<Maps.All.Length;map++)
            for(int team=0;team<2;team++)
            for(int miners=1;miners<=2;miners++)
            {
                var sim=new Simulation(map){ComputerEnabled=false};
                sim.MutableUnits.RemoveAll(u=>!u.Building&&u.Team!=team);
                var sites=from x in Enumerable.Range(0,sim.Width)
                          from y in Enumerable.Range(0,sim.Height)
                          let p=new Vector2(x,y)
                          orderby p.DistanceSquaredTo(sim.Ores[team].Position)
                          select p;
                foreach(var p in sites)if(sim.Build(team,Kind.Refinery,p,out _))break;
                var refinery=sim.Units.First(u=>u.Team==team&&u.Kind==Kind.Refinery);
                foreach(var p in sites.Reverse())if(sim.Build(team,Kind.PowerPlant,p,out _))break;
                float firstIncome=-1,paidBack=-1;bool queued=false;
                float previous=0;int nextSample=60;
                while(sim.Time<300)
                {
                    if(miners==2&&!queued&&refinery.Ready)
                        queued=sim.Enqueue(team,Kind.Harvester,refinery.Id,out _);
                    sim.Tick(1f/30);
                    float earned=sim.Teams[team].Earned;
                    if(earned>0&&firstIncome<0)firstIncome=sim.Time;
                    if(earned>=sim.Teams[team].Spent&&paidBack<0)paidBack=sim.Time;
                    if(sim.Time>=nextSample)
                    {
                        GD.Print(JsonSerializer.Serialize(new{map=Maps.All[map].Name,team,miners,
                            seconds=nextSample,earned,intervalIncome=earned-previous,
                            firstIncome=Math.Round(firstIncome,2),infrastructurePaidBack=Math.Round(paidBack,2),
                            spent=sim.Teams[team].Spent,refineryPosition=refinery.Position.ToString(),
                            activeMiners=sim.Units.Count(u=>u.Ready&&u.Team==team&&u.Kind==Kind.Harvester)}));
                        previous=earned;nextSample+=60;
                    }
                }
            }
            GD.Print("MINING_BENCHMARK_OK: legal builds, no enemy attacks, 300 seconds per scenario");tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
