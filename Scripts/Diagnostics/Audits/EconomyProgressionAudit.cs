// EconomyProgressionAudit.cs — 运行经济发展场景并检查资源与生产进展。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
/// <summary>运行经济发展场景并检查资源与生产进展。</summary>
public static class EconomyProgressionAudit
{
    // Isolates the computer director and local rules; not a model or full-match test.
    public static void Run(SceneTree tree)
    {
        try
        {
            bool defended=OS.GetCmdlineUserArgs().Contains("--defended-player");
            for(int map=0;map<Maps.All.Length;map++)
            foreach(var difficulty in Enum.GetValues<OpponentDifficulty>())
            {
                var sim=new Simulation(map,Faction.Bastion,Faction.Veil){Difficulty=difficulty};
                int sample=120;
                float buildAt=0;
                while(sim.Time<600&&!sim.Finished)
                {
                    if(defended&&sim.Time>=buildAt)
                    {
                        buildAt=sim.Time+1;
                        foreach(var kind in new[]{Kind.PowerPlant,Kind.Refinery,Kind.Barracks,Kind.Sentinel})
                        {
                            if(sim.Units.Any(u=>u.Team==0&&u.Alive&&u.Kind==kind))continue;
                            var anchor=sim.Base(0).Position+(kind==Kind.Sentinel?new Vector2(2,0):new Vector2(-1,1));
                            var sites=from x in Enumerable.Range(0,sim.Width)
                                      from y in Enumerable.Range(0,sim.Height)
                                      let point=new Vector2(x,y)
                                      orderby point.DistanceSquaredTo(anchor)
                                      select point;
                            foreach(var point in sites)if(sim.Build(0,kind,point,out _))break;
                            break;
                        }
                    }
                    sim.TickHybridAi();sim.Tick(1f/30);
                    if(sim.Time>=sample||sim.Finished)
                    {
                        var units=sim.Units.Where(u=>u.Team==1&&u.Alive).ToArray();
                        GD.Print(JsonSerializer.Serialize(new {
                            map=Maps.All[map].Name,difficulty=difficulty.ToString(),defended,seconds=Math.Round(sim.Time),
                            credits=Math.Round(sim.Teams[1].Credits),earned=sim.Teams[1].Earned,
                            produced=sim.Teams[1].Produced,reserved=sim.ReservedMobileCount(1),
                            buildings=units.Where(u=>u.Building).Select(u=>new{kind=u.Kind.ToString(),ready=u.Ready}),
                            army=units.Where(u=>!u.Building).GroupBy(u=>new{u.Kind,u.Action,u.Source}).Select(g=>new{kind=g.Key.Kind.ToString(),g.Key.Action,g.Key.Source,count=g.Count()}),
                            enemyCoreHp=sim.Base(0).Hp,sim.Finished,
                            playerCredits=Math.Round(sim.Teams[0].Credits),playerSpent=sim.Teams[0].Spent,
                            playerDefense=sim.Units.Where(u=>u.Team==0&&u.Kind==Kind.Sentinel).Select(u=>new{u.Id,u.Hp,u.Construction}),
                            hornetsLost=sim.Units.Count(u=>u.Team==1&&u.Kind==Kind.Hornet&&!u.Alive)
                        }));
                        sample+=120;
                    }
                }
            }
            GD.Print($"ECONOMY_PROGRESSION_COMPLETE: local-rules-only, defended={defended}, up to 600 simulated seconds per scenario");
            tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
