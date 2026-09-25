// ParticipantStressAudit.cs — 运行多参与者模拟压力场景。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;
// CPU baseline only: rendering, providers and real-time frame pacing are deliberately
// outside this fixture. Protected units preserve a sustained six-owner population.
public static class ParticipantStressAudit
{
    public static void Run(SceneTree tree)
    {
        try
        {
            var results=new System.Collections.Generic.List<object>();
            foreach(int capacity in new[]{32,64})
            {
                var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with{RuleSet=(RuleSet)(p.Id%4)}));
                var sim=new Simulation(participants:config);
                sim.MutableUnits.RemoveAll(u=>!u.Building);
                Kind[] kinds={Kind.Infantry,Kind.Tank,Kind.Rocket,Kind.Artillery};
                for(int owner=0;owner<6;owner++)
                {
                    var home=sim.Base(owner).Position;
                    for(int i=0;i<capacity;i++)
                    {
                        var unit=sim.Spawn(owner,i<2?Kind.Harvester:kinds[i%kinds.Length],home+new Vector2(i%8-4,i/8-4));
                        unit.Construction=0;
                        if(unit.Kind!=Kind.Harvester)sim.Order(unit,"advance",-1,sim.RelayPosition,"Stress fixture",false);
                    }
                }
                var ms=new double[1800];var aiMs=new double[1800];var samples=new System.Collections.Generic.List<object>();
                int minimumMobile=int.MaxValue,maximumMobile=0;
                using var process=Process.GetCurrentProcess();
                long allocatedBefore=GC.GetTotalAllocatedBytes();
                for(int tick=0;tick<ms.Length+120;tick++)
                {
                    foreach(var unit in sim.Units)if(unit.Alive)unit.Hp=100000000;
                    long start=Stopwatch.GetTimestamp();sim.TickHybridAi();double aiElapsed=Stopwatch.GetElapsedTime(start).TotalMilliseconds;sim.Tick(1f/30);
                    double elapsed=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    if(tick>=120)
                    {
                        ms[tick-120]=elapsed;aiMs[tick-120]=aiElapsed;
                        int count=sim.Units.Count(u=>u.Alive&&!u.Building);minimumMobile=Math.Min(minimumMobile,count);maximumMobile=Math.Max(maximumMobile,count);
                    }
                    if(tick%300==0)
                    {
                        process.Refresh();
                        samples.Add(new{tick,gameSeconds=sim.Time,managedBytes=GC.GetTotalMemory(false),residentBytes=process.WorkingSet64,pendingPaths=sim.Units.Count(u=>sim.PathPending(u)),sim.PathSearches,sim.PathExpansions});
                    }
                    if(sim.Finished)throw new Exception("Protected stress fixture ended unexpectedly");
                }
                Array.Sort(ms);
                double Quantile(double q)=>ms[Math.Clamp((int)Math.Ceiling(q*ms.Length)-1,0,ms.Length-1)];
                var result=new{capacity,owners=6,measuredTicks=ms.Length,warmupTicks=120,minimumMobile,maximumMobile,
                    meanMs=ms.Average(),meanAiMs=aiMs.Average(),meanSimulationMs=ms.Average()-aiMs.Average(),p95Ms=Quantile(.95),p99Ms=Quantile(.99),maxMs=ms[^1],over33msPercent=100.0*ms.Count(value=>value>1000.0/30)/ms.Length,
                    allocatedBytes=GC.GetTotalAllocatedBytes()-allocatedBefore,memory=samples,damage=sim.CombatDamage.Values.Sum(),hash=sim.WorldHash()};
                results.Add(result);GD.Print(JsonSerializer.Serialize(result));
                if(minimumMobile<capacity*6)throw new Exception("Stress fixture lost required mobile population");
            }
            Directory.CreateDirectory(".build-cache");
            File.WriteAllText(".build-cache/participant-stress-results.json",JsonSerializer.Serialize(new{scope="Headless six-owner CPU baseline; protected mixed ground armies, no models or rendering",results},new JsonSerializerOptions{WriteIndented=true}));
            GD.Print("PARTICIPANT_STRESS_OK");tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
}
