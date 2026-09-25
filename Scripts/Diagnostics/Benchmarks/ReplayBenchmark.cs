// ReplayBenchmark.cs — 录制并验证多地图对局，同时故意丢弃输入检查分歧检测。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
namespace SignalFront;
/// <summary>录制并验证多地图对局，同时故意丢弃输入检查分歧检测。</summary>
public static class ReplayBenchmark
{
    public static int Run()
    {
        int failures=0;
        // Include the shipped highland and wetland theaters: their authored terrain must replay under
        // exactly the same movement and visibility rules as a live match.
        foreach(int map in new[]{Maps.DefaultIndex,7,9,10,11,12})
        {
            var (log,report)=ReplayRunner.RecordAndVerify($"map{map}",()=>Create(map),90*30,
                (sim,tick)=>
                {
                    if(tick>0&&tick%90==0)CombinedArmsPlayer.Tick(sim,true,false);
                    // The scripted player only acts after minute five, so the benchmark also orders a
                    // tank around the home sector to keep the recorded stream meaningful from the start.
                    if(tick>0&&tick%90==45)
                    {
                        var unit=sim.Units.Where(u=>u.Team==0&&u.Ready&&!u.Building).OrderBy(u=>u.Kind==Kind.Infantry?0:1).ThenBy(u=>u.Id).FirstOrDefault();
                        if(unit!=null)
                        {
                            float angle=tick*0.01f;
                            sim.Order(unit,"move",-1,unit.Position+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*2.5f,"Benchmark patrol",true);
                        }
                    }
                },
                sim=>sim.TickHybridAi());
            GD.Print($"REPLAY_{report}");
            if(!report.Contains("REPLAY_MATCH_OK"))failures++;
            if(map==Maps.DefaultIndex)
            {
                // Keep one recording on disk so `--replay-verify=<file>` and the in-game player have a
                // real artifact to work from.
                var path=ReplayIO.Save(log);
                GD.Print($"REPLAY_FILE_WRITTEN path={path} entries={log.Entries.Count} hashes={log.Hashes.Count}");
            }
            var broken=ReplayRunner.Verify(log,()=>Create(map),90*30,sim=>sim.TickHybridAi(),orderOffset:1);
            GD.Print($"REPLAY_{map}_DROPPED_FIRST_INPUT {broken}");
            if(!broken.StartsWith("REPLAY_DIVERGED",StringComparison.Ordinal))
            {
                GD.Print($"REPLAY_VERIFY_FAILED map={map}: dropping an input did not diverge");
                failures++;
            }
        }
        GD.Print(failures==0?"REPLAY_BENCHMARK_OK":"REPLAY_BENCHMARK_FAILED");
        return failures==0?0:1;
    }
    private static Simulation Create(int map)=>new Simulation(map,Faction.Bastion,Faction.Veil){Difficulty=OpponentDifficulty.Standard};
}

// Reading and writing replay files, and finding the newest one for the in-game player.
