// CounterBenchmark.cs — 运行兵种克制与混合军队对照实验。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run、RunMixed。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

// Engagement measurements, not assertions about human balance or production timing.
public static class CounterBenchmark
{
    public static void Run(SceneTree tree)
    {
        try
        {
            int cases=0;
            foreach(var pair in new[]{(Kind.Infantry,Kind.Rocket),(Kind.Rocket,Kind.Tank),(Kind.Tank,Kind.Infantry),(Kind.Kestrel,Kind.Hornet)})
            foreach(bool reverse in new[]{false,true})
            foreach(var faction in new[]{Faction.Bastion,Faction.Veil})
            {
                var sim=new Simulation(0,faction,faction,expandedMap:false){ComputerEnabled=false};
                sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
                sim.Base(0).Position=new(1,1);sim.Base(1).Position=new(23,19);
                Kind left=reverse?pair.Item2:pair.Item1,right=reverse?pair.Item1:pair.Item2;
                var kinds=new[]{left,right};
                var fighters=new System.Collections.Generic.List<Unit>();
                for(int team=0;team<2;team++)
                {
                    int count=1320/Content.Get(kinds[team]).Cost;
                    for(int i=0;i<count;i++)
                    {
                        var unit=sim.Spawn(team,kinds[team],new Vector2(team==0?8-i/5*.7f:14+i/5*.7f,8+i%5*.8f));
                        unit.AiLevel=0;fighters.Add(unit);
                    }
                }
                sim.RefreshVision();
                int tick=0;
                for(;tick<3600&&fighters.Any(u=>u.Alive&&u.Team==0)&&fighters.Any(u=>u.Alive&&u.Team==1);tick++)
                {
                    if(tick%90==0)
                        foreach(var unit in fighters.Where(u=>u.Alive))
                        {
                            var target=fighters.Where(u=>u.Alive&&u.Team!=unit.Team&&Combat.CanTarget(unit,u)&&sim.CanSee(unit.Team,u))
                                .OrderBy(u=>unit.Position.DistanceSquaredTo(u.Position)).FirstOrDefault();
                            if(target!=null)sim.Order(unit,"attack",target.Id,target.Position,"Engagement benchmark",true);
                            else sim.Order(unit,"advance",-1,new Vector2(11,10),"Engagement benchmark",true);
                        }
                    sim.Tick(1f/30);
                }
                GD.Print(JsonSerializer.Serialize(new{type="counter",faction=faction.ToString(),reverse,seconds=tick/30f,
                    sides=Enumerable.Range(0,2).Select(team=>new{team,kind=kinds[team].ToString(),
                        count=fighters.Count(u=>u.Team==team),spent=fighters.Count(u=>u.Team==team)*Content.Get(kinds[team]).Cost,
                        survivors=fighters.Count(u=>u.Team==team&&u.Alive),hp=fighters.Where(u=>u.Team==team&&u.Alive).Sum(u=>u.Hp)})}));cases++;
            }
            RunMixed();
            GD.Print($"COUNTER_BENCHMARK_OK cases={cases} budget=1320 per side; basic direct orders, no production or model");tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
    private static void RunMixed()
    {
        var swarm=Enumerable.Repeat(Kind.Hornet,10).ToArray();
        var armor=Enumerable.Repeat(Kind.Tank,6).ToArray();
        var escort=Enumerable.Repeat(Kind.Tank,4).Concat(Enumerable.Repeat(Kind.Kestrel,2)).ToArray();
        int cases=0;
        foreach(var composition in new[]{armor,escort})
        foreach(bool reverse in new[]{false,true})
        foreach(var faction in new[]{Faction.Bastion,Faction.Veil})
        {
            var sim=new Simulation(0,faction,faction,expandedMap:false){ComputerEnabled=false};
            sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
            sim.Base(0).Position=new(1,1);sim.Base(1).Position=new(23,19);
            var rosters=reverse?new[]{composition,swarm}:new[]{swarm,composition};
            var fighters=new System.Collections.Generic.List<Unit>();
            for(int team=0;team<2;team++)
            {
                if(rosters[team].Sum(k=>Content.Get(k).Cost)>1500)throw new Exception("Mixed engagement exceeds its budget");
                for(int i=0;i<rosters[team].Length;i++)
                {
                    var u=sim.Spawn(team,rosters[team][i],new Vector2(team==0?8-i/5*.7f:14+i/5*.7f,8+i%5*.8f));
                    u.AiLevel=0;fighters.Add(u);
                }
            }
            sim.RefreshVision();int tick=0;
            for(;tick<3600&&fighters.Any(u=>u.Alive&&u.Team==0)&&fighters.Any(u=>u.Alive&&u.Team==1);tick++)
            {
                if(tick%90==0)foreach(var u in fighters.Where(u=>u.Alive))
                {
                    var target=fighters.Where(t=>t.Alive&&t.Team!=u.Team&&Combat.CanTarget(u,t)&&sim.CanSee(u.Team,t))
                        .OrderBy(t=>u.Position.DistanceSquaredTo(t.Position)).ThenBy(t=>t.Id).FirstOrDefault();
                    if(target!=null)sim.Order(u,"attack",target.Id,target.Position,"Mixed engagement",true);
                    else sim.Order(u,"advance",-1,new Vector2(11,10),"Mixed engagement",true);
                }
                sim.Tick(1f/30);
            }
            GD.Print(JsonSerializer.Serialize(new{type="mixed-counter",faction=faction.ToString(),reverse,
                escort=composition==escort,budget=1500,seconds=tick/30f,timedOut=tick==3600,
                sides=Enumerable.Range(0,2).Select(team=>new{team,spent=rosters[team].Sum(k=>Content.Get(k).Cost),
                    roster=rosters[team].GroupBy(k=>k).Select(g=>new{kind=g.Key.ToString(),count=g.Count()}),
                    survivors=fighters.Where(u=>u.Team==team&&u.Alive).GroupBy(u=>u.Kind)
                        .Select(g=>new{kind=g.Key.ToString(),count=g.Count(),hp=g.Sum(u=>u.Hp)})})}));
            cases++;
        }
        GD.Print($"MIXED_COUNTER_COMPLETE cases={cases} budget=1500; no production costs or human micro modeled");
    }

}
