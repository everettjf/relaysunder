using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
namespace SignalFront;
// Replay of a deterministic match: the log holds every input that came from outside the simulation plus
// a world hash every thirty ticks. Replaying means building the same starting world, feeding each
// recorded order back at the tick it arrived on, running the same rule layer, and comparing the hash
// stream. The first differing tick is reported, which turns "these two runs disagree" into a location.
public sealed class ReplayLog
{
    public int Version=1;
    public int RulesVersion=RuleSets.Version;
    public string CreatedUtc="";
    public int MapIndex;
    public int PlayerFaction=(int)Faction.Bastion;
    public int EnemyFaction=(int)Faction.Veil;
    public OpponentDifficulty Difficulty=OpponentDifficulty.Standard;
    public string Model="";
    public bool Tactical=true;
    public float Gap=1;
    // The exact world the recording started from. A match begun from a loaded game cannot be rebuilt
    // from its map index alone, so the starting snapshot travels with the log.
    public string? InitialSnapshot;
    public int HashInterval=30;
    // Tutorials, drills and the developer fixtures skip the hybrid rule layer, so a recording has to say
    // whether the replay should run it; otherwise playback would diverge from an honest recording.
    public bool HybridRuleLayer=true;
    // SHA-256 over the starting snapshot, the inputs and the hash samples. A file without it (recorded by
    // an earlier build) is simply not digest-checked; a file whose digest does not match is marked damaged
    // rather than refused, so the browser can still show what it contains.
    public string InputDigest="";
    public bool DigestOk=true;
    // How the recorded match ended. A recording stopped early keeps the current state and MatchFinished is
    // false, which is what lets a comparison say "unfinished" instead of inventing a result.
    public bool MatchFinished;
    public int Winner=-1;
    public string EndReason="";
    public int FinalTicks;
    public List<ReplayEntry> Entries=new();
    public List<(int Tick,ulong Hash)> Hashes=new();
}
// One implementation of "how a replay is played", used by the headless verifier, the file verifier and
// the in-game player, so a recorded match cannot verify one way and play back another.
public sealed class ReplaySession
{
    public readonly ReplayLog Log;
    // Rebuilt from the log's starting snapshot on every restart, which is what makes seeking possible:
    // a replay is a snapshot plus inputs, so jumping anywhere means replaying to that point, not storing
    // intermediate states.
    public Simulation Sim{get;private set;}
    public bool Finished{get;private set;}
    public bool Verified{get;private set;}=true;
    public int DivergentTick{get;private set;}=-1;
    // The recorded order nearest before the divergence, so a broken replay points at a decision instead of
    // only at a tick.
    public string DivergenceContext{get;private set;}="";
    // The two hashes of the first mismatching sample, kept for the diagnostics bundle.
    public ulong ExpectedHash{get;private set;}
    public ulong ActualHash{get;private set;}
    public string Status{get;private set;}="";
    // Deliberate divergence injectors: the checks and the benchmark drop recorded inputs through these to
    // prove that the hash comparison actually bites instead of always reporting success.
    public int SkipEntries;
    public bool DropFirstEntry;
    private int entryCursor,hashCursor;
    public int DurationTicks=>Log.Hashes.Count==0?0:Log.Hashes[^1].Tick;
    public int ProgressPercent=>DurationTicks<=0?100:(int)Math.Clamp(Sim.TickIndex*100L/DurationTicks,0,100);
    public int AppliedEntries=>entryCursor;
    public ReplaySession(ReplayLog log)
    {
        Log=log;
        ReplayRunner.ValidateVersion(log);
        Sim=ReplayRunner.CreateWorld(log);
    }
    // Rewind to the beginning: the world is rebuilt from the recorded snapshot and the cursors reset, so
    // the hash comparison starts again from the first sample.
    public void Restart()
    {
        Sim=ReplayRunner.CreateWorld(Log);
        entryCursor=0;hashCursor=0;Finished=false;Verified=true;DivergentTick=-1;DivergenceContext="";Status="";
        ExpectedHash=0;ActualHash=0;
    }
    // Seek by replaying forward from the start. Every hash sample passed on the way is still compared, so a
    // jump cannot hide a divergence. Seeking backwards restarts first, which is exact rather than an
    // approximation of the earlier state.
    public void SeekTo(int tick)
    {
        if(tick<=0){Restart();return;}
        if(tick<Sim.TickIndex)Restart();
        long guard=(long)DurationTicks+600;
        while(!Finished&&Sim.TickIndex<tick&&Sim.TickIndex<guard)Step();
        if(Log.Version==2&&!Finished)ApplyParticipantBoundary();
    }
    public void SeekBy(int ticks)=>SeekTo(Math.Max(0,Sim.TickIndex+ticks));
    // The next and previous recorded order, for stepping through the decisions a match actually contains.
    public int NextEntryTick()
    {
        foreach(var entry in Log.Entries)if(entry.Tick>Sim.TickIndex)return entry.Tick;
        return DurationTicks;
    }
    public int PreviousEntryTick()
    {
        int previous=0;
        foreach(var entry in Log.Entries)
        {
            if(entry.Tick>=Sim.TickIndex)break;
            previous=entry.Tick;
        }
        return previous;
    }
    public void Step()
    {
        if(Finished)return;
        float timeBefore=Sim.Time;
        if(Log.Version==2){ApplyParticipantBoundary();if(Finished)return;}
        else ApplyInputs();
        if(Log.HybridRuleLayer)Sim.TickHybridAi();
        Sim.Tick(1f/30);
        if(Log.Version==2)
        {
            if(Sim.Time==timeBefore)throw new InvalidDataException("Replay ended before its recorded final tick.");
            return;
        }
        CheckHashes();
        if(entryCursor>=Log.Entries.Count&&Sim.TickIndex>=DurationTicks)Finish();
    }
    private void ApplyInputs()
    {
        int tick=Sim.TickIndex;
        while(entryCursor<Log.Entries.Count&&Log.Entries[entryCursor].Tick<=tick)
        {
            var entry=Log.Entries[entryCursor++];
            if(entryCursor<=SkipEntries)continue;
            if(DropFirstEntry){DropFirstEntry=false;continue;}
            ReplayRunner.ApplyEntry(Sim,entry);
        }
    }
    private void ApplyParticipantBoundary()
    {
        ApplyInputs();
        CheckHashes();
        if(entryCursor>=Log.Entries.Count&&Sim.TickIndex>=DurationTicks)Finish();
    }
    private void CheckHashes()
    {
        if(hashCursor<Log.Hashes.Count&&Sim.TickIndex>=Log.Hashes[hashCursor].Tick)
        {
            var expected=Log.Hashes[hashCursor++];
            ulong actual=Sim.WorldHash();
            if(actual!=expected.Hash)
            {
                Verified=false;
                if(DivergentTick<0)
                {
                    // Only the first mismatching sample is reported: every later sample of a broken replay
                    // also mismatches, and naming the last one made the message disagree with the
                    // diagnostics bundle's divergent tick.
                    DivergentTick=expected.Tick;
                    ExpectedHash=expected.Hash;ActualHash=actual;
                    DivergenceContext=DescribePrecedingOrder(expected.Tick);
                    Status=$"REPLAY_DIVERGED tick={expected.Tick} expected={expected.Hash:x16} actual={actual:x16}{DivergenceContext}";
                }
            }
        }
    }
    private void Finish()
    {
        Finished=true;
        if(Status.Length==0)Status=$"REPLAY_MATCH_OK ticks={Sim.TickIndex} hashes={hashCursor} appliedOrders={Log.Entries.Count}";
    }
    public void Step(int ticks){for(int i=0;i<ticks&&!Finished;i++)Step();}
    // " after 00:41 move unit 37 -> (24,18)" for the last recorded order at or before a tick.
    public string DescribePrecedingOrder(int tick)
    {
        bool found=false;ReplayEntry last=default;
        foreach(var entry in Log.Entries)
        {
            if(entry.Tick>tick)break;
            last=entry;found=true;
        }
        if(!found)return Log.Entries.Count==0?" (recording has no inputs)":" (no order before this tick)";
        var entry2=last;
        return $" after {(int)(entry2.Tick/30)/60:00}:{(int)(entry2.Tick/30)%60:00} {entry2.Action}{(entry2.Queued?" (queued)":"")} unit {entry2.UnitId} -> ({entry2.GoalX:F0},{entry2.GoalY:F0})";
    }
}
public static class ReplayRunner
{
    public const int TickStep=30;
    public static void ValidateVersion(ReplayLog log)
    {
        if(log.Version is not (1 or 2))throw new InvalidDataException("Unsupported replay version.");
        if(log.Version==2&&(log.RulesVersion!=RuleSets.Version||string.IsNullOrEmpty(log.InitialSnapshot)||SaveGame.Decode(log.InitialSnapshot).Participants==null))
            throw new InvalidDataException("This participant replay requires its original rules and starting snapshot.");
        if(log.Version==2)
        {
            if(log.Hashes.Count==0||log.Hashes[^1].Tick!=log.FinalTicks||log.Hashes.Any(h=>h.Tick<0)||
                log.Hashes.Zip(log.Hashes.Skip(1)).Any(pair=>pair.First.Tick>=pair.Second.Tick)||
                log.Entries.Any(e=>e.Tick<0||e.Tick>log.FinalTicks)||log.Entries.Zip(log.Entries.Skip(1)).Any(pair=>pair.First.Tick>pair.Second.Tick))
                throw new InvalidDataException("Invalid participant replay timeline.");
        }
    }
    public static Simulation CreateWorld(ReplayLog log)
    {
        if(!string.IsNullOrEmpty(log.InitialSnapshot))
        {
            var restored=Simulation.Restore(SaveGame.Decode(log.InitialSnapshot));
            // Save restore bumps revisions to invalidate live pending requests. Playback
            // has no providers and needs the recorded revision values exactly.
            if(log.Version==2)foreach(var unit in restored.Units)unit.Revision--;
            restored.ResetPathPlanning();
            return restored;
        }
        return new Simulation(log.MapIndex,(Faction)log.PlayerFaction,(Faction)log.EnemyFaction){Difficulty=log.Difficulty,ExpandingBuildArea=false,WideConstructionArea=false,VehicleFootprints=false,PrismTechnology=false};
    }
    public static void ApplyEntry(Simulation sim,ReplayEntry entry)
    {
        if(entry.Action=="cheat-fast")
        {
            if(entry.Owner!=entry.UnitId||entry.Target!=(sim.FastProduction?0:1)||!sim.ExecuteSuperCommand("/fast",entry.Owner))
                throw new InvalidDataException("Invalid recorded fast command.");
            return;
        }
        if(entry.Action=="cheat-money")
        {
            if(entry.Owner!=entry.UnitId||entry.Target!=Simulation.MoneyCommandAmount||!sim.ExecuteSuperCommand("/money",entry.Owner))
                throw new InvalidDataException("Invalid recorded money command.");
            return;
        }
        if(entry.Action=="guard-reactions")
        {
            if(sim.Participants==null||sim.Get(entry.UnitId) is not {} guard||!guard.Alive||guard.Team!=entry.Owner)
                throw new InvalidDataException("Invalid recorded guard owner.");
            guard.LockUntil=0;return;
        }
        if(entry.Action is "transport-load" or "transport-unload")
        {
            if(sim.Participants==null||sim.Get(entry.UnitId) is not {} carrier||carrier.Team!=entry.Owner)
                throw new InvalidDataException("Invalid recorded transport owner.");
            bool accepted;
            if(entry.Action=="transport-load")
            {
                var ids=entry.PassengerIds;
                if(ids==null||ids.Length is <1 or >Simulation.LifterCapacity||ids.Distinct().Count()!=ids.Length||
                    ids.Any(id=>sim.Get(id) is not {} rider||!rider.Alive||rider.Team!=entry.Owner||rider.Kind is not (Kind.Infantry or Kind.Rocket))||carrier.Passengers.Count+ids.Length>Simulation.LifterCapacity)
                    throw new InvalidDataException("Invalid recorded transport passengers.");
                accepted=sim.LoadPlayerTransport(entry.Owner,carrier,ids.Select(id=>sim.Get(id)!),out _);
            }
            else accepted=sim.UnloadPlayerTransport(carrier,out _);
            if(!accepted)throw new InvalidDataException("Recorded transport command could not be applied.");
            return;
        }
        if(entry.Action is "ai-level" or "retreat-policy" or "repair-setting" or "rally" or "cancel-building" or "cancel-production" or "sell-building")
        {
            if(sim.Participants==null||sim.Get(entry.UnitId) is not {} settingUnit||settingUnit.Team!=entry.Owner)throw new InvalidDataException("Invalid recorded player setting owner.");
            bool accepted=true;
            switch(entry.Action)
            {
                case "ai-level":sim.SetPlayerAiLevel(settingUnit,entry.Target);break;
                case "retreat-policy":sim.SetPlayerRetreatPolicy(settingUnit,(RetreatPolicy)entry.Target);break;
                case "repair-setting":sim.SetPlayerRepair(settingUnit,entry.Target==1);break;
                case "rally":accepted=sim.SetPlayerRally(settingUnit,new(entry.GoalX,entry.GoalY),out _);break;
                case "cancel-building":accepted=sim.CancelPlayerBuilding(settingUnit,out _);break;
                case "cancel-production":accepted=sim.CancelPlayerProduction(settingUnit);break;
                case "sell-building":accepted=sim.SellPlayerBuilding(settingUnit,out _);break;
            }
            if(!accepted)throw new InvalidDataException("Recorded player setting could not be applied.");
            return;
        }
        if(entry.Action=="release-control")
        {
            if(sim.Get(entry.UnitId) is not {} controlled||controlled.Team!=entry.Owner)throw new InvalidDataException("Invalid recorded control release.");
            sim.ReturnToAutonomy(controlled,entry.Reason);return;
        }
        if(entry.Action=="surrender")
        {
            if(sim.Participants==null||entry.Owner!=entry.UnitId||!sim.Surrender(entry.Owner))throw new InvalidDataException("Invalid recorded surrender.");
            return;
        }
        if(entry.Action=="model-strategy")
        {
            var plan=entry.Strategy;
            if(plan==null||plan.Owner!=entry.Owner||!sim.ApplyStrategy(plan.Owner,plan.Enemy,plan.Production,plan.Expand)||sim.ModelStrategies[plan.Owner].Until!=plan.Until)
                throw new InvalidDataException("Invalid recorded strategic decision.");
            return;
        }
        if(entry.Action=="model-usage")
        {
            var usage=entry.Usage;
            if(sim.Participants==null||usage==null||usage.Owner!=entry.Owner||usage.Owner<0||usage.Owner>=sim.Teams.Length||usage.Requests<0||usage.Tokens<0||usage.Failures<0)
                throw new InvalidDataException("Invalid recorded model state.");
            sim.ModelUsage[usage.Owner]=usage;
            if(usage.Disabled)sim.ModelStrategies.Remove(usage.Owner);
            return;
        }
        if(entry.ModelOrder)
        {
            if(sim.Participants==null||sim.Get(entry.UnitId) is not {} actor||actor.Team!=entry.Owner||
                !sim.Apply(entry.UnitId,entry.Revision,entry.Action,entry.Target,entry.Reason,true,out _))
                throw new InvalidDataException("Invalid recorded model order.");
            return;
        }
        if(entry.Action.StartsWith("build:",StringComparison.Ordinal))
        {
            sim.Build(entry.UnitId,(Kind)int.Parse(entry.Action["build:".Length..]),new(entry.GoalX,entry.GoalY),out _);
            return;
        }
        if(entry.Action.StartsWith("support:",StringComparison.Ordinal))
        {
            sim.CastSupport(entry.UnitId,new(entry.GoalX,entry.GoalY),out _);
            return;
        }
        if(entry.Action=="signal-storm:0")
        {sim.CastSignalStorm(entry.UnitId,new(entry.GoalX,entry.GoalY),out _);return;}
        if(entry.Action.StartsWith("storm:",StringComparison.Ordinal))
        {
            sim.CastStorm(entry.UnitId,new(entry.GoalX,entry.GoalY),out _);
            return;
        }
        if(entry.Action.StartsWith("nuke:",StringComparison.Ordinal))
        {
            sim.CastWarhead(entry.UnitId,new(entry.GoalX,entry.GoalY),out _);
            return;
        }
        if(entry.Action.StartsWith("chrono:",StringComparison.Ordinal))
        {
            sim.CastChrono(entry.UnitId,new(entry.GoalX,entry.GoalY),out _);
            return;
        }
        if(entry.Action.StartsWith("field:",StringComparison.Ordinal))
        {
            sim.CastField(entry.UnitId,new(entry.GoalX,entry.GoalY),out _);
            return;
        }
        if(entry.Action.StartsWith("enqueue:",StringComparison.Ordinal))
        {
            sim.Enqueue(entry.UnitId,(Kind)int.Parse(entry.Action["enqueue:".Length..]),entry.Target,out _);
            return;
        }
        var unit=sim.Get(entry.UnitId);
        if(unit==null||!unit.Alive)return;
        if(entry.Owner>=0&&unit.Team!=entry.Owner)throw new InvalidDataException("Recorded order has the wrong owner.");
        sim.Order(unit,entry.Action,entry.Target,new(entry.GoalX,entry.GoalY),entry.Reason,true,entry.Queued);
    }
    // Runs a match while recording, then replays it and reports the first divergent tick.
    public static (ReplayLog Log,string Report) RecordAndVerify(string name,Func<Simulation> create,int ticks,Action<Simulation,int> script,Action<Simulation> perTick,bool hybridRuleLayer=true)
    {
        var log=new ReplayLog();
        var live=create();
        log.Version=live.Participants==null?1:2;
        log.InitialSnapshot=SaveGame.Encode(live.Snapshot());
        live.Recording=true;
        var hashes=new List<(int Tick,ulong Hash)>();
        for(int tick=0;tick<ticks&&(log.Version==1||!live.Finished);tick++)
        {
            script(live,tick);
            if(log.Version==2&&live.TickIndex%TickStep==0&&(hashes.Count==0||hashes[^1].Tick!=live.TickIndex))hashes.Add((live.TickIndex,live.WorldHash()));
            perTick(live);
            live.Tick(1f/30);
            if(log.Version==1&&tick%TickStep==TickStep-1)hashes.Add((live.TickIndex,live.WorldHash()));
        }
        if(log.Version==2)
        {
            if(hashes.Count>0&&hashes[^1].Tick==live.TickIndex)hashes.RemoveAt(hashes.Count-1);
            hashes.Add((live.TickIndex,live.WorldHash()));
        }
        log.CreatedUtc=DateTime.UtcNow.ToString("O");
        log.HybridRuleLayer=hybridRuleLayer;
        log.MatchFinished=live.Finished;log.Winner=live.Winner;log.EndReason=live.EndReason;log.FinalTicks=live.TickIndex;
        log.MapIndex=live.MapIndex;log.PlayerFaction=(int)live.Teams[0].Faction;log.EnemyFaction=(int)live.Teams[1].Faction;
        log.Difficulty=live.Difficulty;log.Entries=live.Replay.ToList();log.Hashes=hashes;
        var report=Verify(log,create,ticks,perTick);
        return (log,$"{name}: entries={log.Entries.Count} hashes={log.Hashes.Count} {report}");
    }
    // Replays a log against a freshly built world. orderOffset can be used by tests to inject a
    // deliberate divergence, and dropOrder removes a recorded input so the report can be checked.
    public static string Verify(ReplayLog log,Func<Simulation> create,int ticks,Action<Simulation> perTick,int orderOffset=0,bool dropOneOrder=false)
    {
        // The verifier drives the same session the game plays back, so the only difference is where the
        // world comes from: here the caller's factory, in the game the recorded snapshot.
        if(create!=null&&log.InitialSnapshot==null)
        {
            // Fixtures that build their world through a factory verify against that world.
            return VerifyWith(log,create(),ticks,perTick,orderOffset,dropOneOrder);
        }
        var session=new ReplaySession(log){SkipEntries=orderOffset,DropFirstEntry=dropOneOrder};
        session.Step(ticks+(log.Version==2?1:0));
        return session.Status.Length>0?session.Status:$"REPLAY_MATCH_OK ticks={session.Sim.TickIndex} hashes={log.Hashes.Count}";
    }
    // Verification against an explicitly supplied world, used by the fixture checks.
    private static string VerifyWith(ReplayLog log,Simulation sim,int ticks,Action<Simulation> perTick,int orderOffset,bool dropOneOrder)
    {
        int applied=0,expected=0,entryCursor=0;bool dropped=false;
        while(sim.TickIndex<ticks)
        {
            int tick=sim.TickIndex;
            while(entryCursor<log.Entries.Count&&log.Entries[entryCursor].Tick<=tick)
            {
                var entry=log.Entries[entryCursor++];
                if(entry.Tick<tick)continue;
                if(dropOneOrder&&!dropped){dropped=true;continue;}
                ApplyEntry(sim,entry);applied++;
            }
            perTick(sim);
            sim.Tick(1f/30);
            if(expected<log.Hashes.Count&&sim.TickIndex>=log.Hashes[expected].Tick)
            {
                var recorded=log.Hashes[expected++];
                ulong actual=sim.WorldHash();
                if(actual!=recorded.Hash)
                    return $"REPLAY_DIVERGED tick={recorded.Tick} expected={recorded.Hash:x16} actual={actual:x16} appliedOrders={applied}";
            }
        }
        return $"REPLAY_MATCH_OK ticks={sim.TickIndex} hashes={expected} appliedOrders={applied}";
    }
}

// Headless benchmark: record a real scripted skirmish slice, replay it and compare the hash streams,
// then prove that a deliberately dropped input is reported as a divergence at a tick instead of as a
// silent mismatch. Run with `--replay-benchmark`.
public static class ReplayBenchmark
{
    public static int Run()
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
public static class ReplayIO
{
    public static string MapName(ReplayLog log)
    {
        if(log.Version!=2)return Maps.All[Math.Clamp(log.MapIndex,0,Maps.All.Length-1)].Name;
        if(string.IsNullOrEmpty(log.InitialSnapshot))return "Convergence";
        using var snapshot=JsonDocument.Parse(log.InitialSnapshot);
        return snapshot.RootElement.TryGetProperty("Battlefield",out var map)&&map.GetInt32()==(int)ParticipantMap.TidalRing?"Tidal Ring":"Convergence";
    }
    public static string Directory=>ProjectSettings.GlobalizePath("user://replays");
    public static string NewPath(ReplayLog log)
    {
        System.IO.Directory.CreateDirectory(Directory);
        string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string map=MapName(log).Replace(' ','-');
        // Two saves inside the same second (a manual stop plus the automatic one, say) must not overwrite
        // each other, so an existing name gets a numeric suffix instead.
        string path=System.IO.Path.Combine(Directory,$"{stamp}-{map}.json");
        for(int suffix=2;File.Exists(path);suffix++)path=System.IO.Path.Combine(Directory,$"{stamp}-{map}-{suffix}.json");
        return path;
    }
    public static string Save(ReplayLog log,string? path=null)
    {
        path??=NewPath(log);
        log.InputDigest=ComputeDigest(log);
        log.DigestOk=true;
        System.IO.File.WriteAllText(path,JsonSerializer.Serialize(log,SaveGame.Options));
        return path;
    }
    // The digest covers everything needed to reproduce the match: the starting world, the inputs and the
    // hash samples whose comparison defines a successful replay.
    public static string ComputeDigest(ReplayLog log)
    {
        var payload=new System.Text.StringBuilder();
        if(log.Version==2)
        {
            payload.Append(log.Version).Append('|').Append(log.RulesVersion).Append('|');
            payload.Append(JsonSerializer.Serialize(log.Entries,SaveGame.Options)).Append('|');
            payload.Append(log.FinalTicks).Append('|').Append(log.Winner).Append('|').Append(log.MatchFinished).Append('|');
        }
        payload.Append(log.InitialSnapshot).Append('|').Append(log.MapIndex).Append('|').Append(log.HybridRuleLayer).Append('|');
        foreach(var entry in log.Entries)
            payload.Append(entry.Tick).Append(',').Append(entry.UnitId).Append(',').Append(entry.Action).Append(',')
                   .Append(entry.Target).Append(',').Append(entry.GoalX.ToString("R")).Append(',').Append(entry.GoalY.ToString("R")).Append(';');
        payload.Append('|');
        foreach(var sample in log.Hashes)payload.Append(sample.Tick).Append(':').Append(sample.Hash.ToString("x16")).Append(';');
        using var sha=System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload.ToString()))).ToLowerInvariant();
    }
    public static string FileSha256(string path)
    {
        using var sha=System.Security.Cryptography.SHA256.Create();
        using var stream=System.IO.File.OpenRead(path);
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }
    public static ReplayLog Load(string path)
    {
        var log=JsonSerializer.Deserialize<ReplayLog>(System.IO.File.ReadAllText(path),SaveGame.Options)
            ??throw new InvalidDataException("Replay file is empty or unreadable.");
        if(log.Version is not (1 or 2)||log.HashInterval<=0||log.Hashes.Count==0||log.MapIndex<0||log.MapIndex>=Maps.All.Length)
            throw new InvalidDataException("Replay file is not a Signal Front replay.");
        ReplayRunner.ValidateVersion(log);
        log.DigestOk=log.InputDigest.Length==0||log.InputDigest==ComputeDigest(log);
        return log;
    }
    public static string? Newest()
    {
        if(!System.IO.Directory.Exists(Directory))return null;
        return new System.IO.DirectoryInfo(Directory).GetFiles("*.json")
            .OrderByDescending(file=>file.LastWriteTimeUtc).FirstOrDefault()?.FullName;
    }
}

// Headless verification of a replay file: rebuild the recorded world, play it through the shared session
// and report whether every hash sample matched. Used by `--replay-verify=<file>`.
public static class ReplayFileVerifier
{
    public static int Run(string path,Action<string> report,Action<string> fail)
    {
        try
        {
            var log=ReplayIO.Load(path);
            var session=new ReplaySession(log);
            long guard=30L*60*60;
            while(!session.Finished&&session.Sim.TickIndex<guard)session.Step();
            var summary=$"{System.IO.Path.GetFileName(path)} map={ReplayIO.MapName(log)} entries={log.Entries.Count} hashes={log.Hashes.Count} ticks={session.Sim.TickIndex}";
            report($"REPLAY_FILE {(session.Verified?"OK":"DIVERGED")} {summary} {session.Status}");
            if(!session.Verified)
            {
                string bundle=ReplayDiagnostics.Write(session,"replay-verify",path);
                report($"REPLAY_DIAGNOSTICS path={bundle}");
                var teams=Enumerable.Range(0,session.Sim.Teams.Length).Select(team=>$"team{team}=[{session.Sim.Teams[team].Faction} credits={session.Sim.Teams[team].Credits:F0} alive={session.Sim.MobileCount(team)}]").ToArray();
                report($"REPLAY_DIAGNOSTICS_SUMMARY divergentTick={session.DivergentTick} inputDigestOk={log.DigestOk} recordedEntries={log.Entries.Count} appliedEntries={session.AppliedEntries} {string.Join(" ",teams)}");
            }
            return session.Verified?0:1;
        }
        catch(Exception error){fail("REPLAY_FILE_FAILED "+error.Message);return 1;}
    }
}
