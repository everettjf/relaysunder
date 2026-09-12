using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// Replay of a deterministic match: the log holds every input that came from outside the simulation plus
// a world hash every thirty ticks. Replaying means building the same starting world, feeding each
// recorded order back at the tick it arrived on, running the same rule layer, and comparing the hash
// stream. The first differing tick is reported, which turns "these two runs disagree" into a location.
public sealed class ReplayLog
{
    public int MapIndex;
    public int PlayerFaction;
    public int EnemyFaction;
    public OpponentDifficulty Difficulty=OpponentDifficulty.Standard;
    public int HashInterval=30;
    public List<ReplayEntry> Entries=new();
    public List<(int Tick,ulong Hash)> Hashes=new();
}
public static class ReplayRunner
{
    public const int TickStep=30;
    // Runs a match while recording, then replays it and reports the first divergent tick.
    public static (ReplayLog Log,string Report) RecordAndVerify(string name,Func<Simulation> create,int ticks,Action<Simulation,int> script,Action<Simulation> perTick)
    {
        var log=new ReplayLog();
        var live=create();
        live.Recording=true;
        var hashes=new List<(int Tick,ulong Hash)>();
        for(int tick=0;tick<ticks;tick++)
        {
            script(live,tick);
            perTick(live);
            live.Tick(1f/30);
            if(tick%TickStep==TickStep-1)hashes.Add((live.TickIndex,live.WorldHash()));
        }
        log.MapIndex=live.MapIndex;log.PlayerFaction=(int)live.Teams[0].Faction;log.EnemyFaction=(int)live.Teams[1].Faction;
        log.Difficulty=live.Difficulty;log.Entries=live.Replay.ToList();log.Hashes=hashes;
        var report=Verify(log,create,ticks,perTick);
        return (log,$"{name}: entries={log.Entries.Count} hashes={log.Hashes.Count} {report}");
    }
    // Replays a log against a freshly built world. orderOffset can be used by tests to inject a
    // deliberate divergence, and dropOrder removes a recorded input so the report can be checked.
    public static string Verify(ReplayLog log,Func<Simulation> create,int ticks,Action<Simulation> perTick,int orderOffset=0,bool dropOneOrder=false)
    {
        var sim=create();
        int applied=0,expected=0;
        bool dropped=false;
        for(int tick=0;tick<ticks;tick++)
        {
            for(int i=orderOffset;i<log.Entries.Count;i++)
            {
                var entry=log.Entries[i];
                if(entry.Tick>tick)break;
                if(entry.Tick<tick)continue;
                if(dropOneOrder&&!dropped){dropped=true;continue;}
                if(entry.Action.StartsWith("build:",StringComparison.Ordinal))
                {
                    sim.Build(entry.UnitId,(Kind)int.Parse(entry.Action["build:".Length..]),new(entry.GoalX,entry.GoalY),out _,external:true);
                    applied++;
                    continue;
                }
                if(entry.Action.StartsWith("enqueue:",StringComparison.Ordinal))
                {
                    sim.Enqueue(entry.UnitId,(Kind)int.Parse(entry.Action["enqueue:".Length..]),entry.Target,out _,external:true);
                    applied++;
                    continue;
                }
                var unit=sim.Get(entry.UnitId);
                if(unit==null||!unit.Alive)continue;
                sim.Order(unit,entry.Action,entry.Target,new(entry.GoalX,entry.GoalY),entry.Reason,true,entry.Queued);
                applied++;
            }
            perTick(sim);
            sim.Tick(1f/30);
            if(tick%TickStep==TickStep-1)
            {
                if(expected>=log.Hashes.Count)break;
                var recorded=log.Hashes[expected++];
                ulong actual=sim.WorldHash();
                if(actual!=recorded.Hash)
                    return $"REPLAY_DIVERGED tick={recorded.Tick} expected={recorded.Hash:x16} actual={actual:x16} appliedOrders={applied}";
            }
        }
        return $"REPLAY_MATCH_OK ticks={ticks} hashes={expected} appliedOrders={applied}";
    }
}

// Headless benchmark: record a real scripted skirmish slice, replay it and compare the hash streams,
// then prove that a deliberately dropped input is reported as a divergence at a tick instead of as a
// silent mismatch. Run with `--replay-benchmark`.
public static class ReplayBenchmark
{
    public static void Run(SceneTree tree)
    {
        int failures=0;
        foreach(int map in new[]{Maps.DefaultIndex,7,9})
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
            var broken=ReplayRunner.Verify(log,()=>Create(map),90*30,sim=>sim.TickHybridAi(),orderOffset:1);
            GD.Print($"REPLAY_{map}_DROPPED_FIRST_INPUT {broken}");
            if(!broken.StartsWith("REPLAY_DIVERGED",StringComparison.Ordinal))
            {
                GD.Print($"REPLAY_VERIFY_FAILED map={map}: dropping an input did not diverge");
                failures++;
            }
        }
        GD.Print(failures==0?"REPLAY_BENCHMARK_OK":"REPLAY_BENCHMARK_FAILED");
        tree.Quit(failures==0?0:1);
    }
    private static Simulation Create(int map)=>new Simulation(map,Faction.Bastion,Faction.Veil){Difficulty=OpponentDifficulty.Standard};
}
