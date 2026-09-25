// ReplaySession.cs — 维护回放游标、跳转、逐步推进和首次哈希分歧。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：ReplaySession 构造函数、Step、SeekTo、CheckHashes。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
namespace SignalFront;
/// <summary>维护回放游标、跳转、逐步推进和首次哈希分歧。</summary>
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
    /// <summary>推进回放一个 tick；版本 2 在输入边界校验哈希，旧协议在模拟推进后校验。</summary>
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
    /// <summary>比较到期哈希，保留首次分歧及其前置命令；后续分歧不覆盖最有用的定位信息。</summary>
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
    /// <summary>推进回放一个 tick；版本 2 在输入边界校验哈希，旧协议在模拟推进后校验。</summary>
    public void Step(int ticks){for(int i=0;i<ticks&&!Finished;i++)Step();}
    // " after 00:41 move unit 37 -> (24,18)" for the last recorded order at or before a tick.
    public string DescribePrecedingOrder(int tick)
    {
        ReplayEntry? last=null;
        foreach(var entry in Log.Entries)
        {
            if(entry.Tick>tick)break;
            last=entry;
        }
        if(last is null)return Log.Entries.Count==0?" (recording has no inputs)":" (no order before this tick)";
        var entry2=last;
        return $" after {(int)(entry2.Tick/30)/60:00}:{(int)(entry2.Tick/30)%60:00} {entry2.Action}{(entry2.Queued?" (queued)":"")} unit {entry2.UnitId} -> ({entry2.GoalX:F0},{entry2.GoalY:F0})";
    }
}
