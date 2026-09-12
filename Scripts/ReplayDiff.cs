// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
// Two recordings of the same match (the same map and factions, from two builds or two model settings) are
// directly comparable tick by tick: the hash samples say whether the matches were identical and, if not, from
// which sample they differed. This is the "when did the change start to matter" answer that a winner/timing
// table cannot give.
public sealed class ReplayDiff
{
    public string GeneratedUtc="";
    public string PathA="",PathB="";
    public string MapA="",MapB="";
    public string FactionsA="",FactionsB="";
    public string ModelA="",ModelB="";
    public int SamplesA,SamplesB,SamplesCompared,IdenticalSamples;
    public bool Identical;
    public int LastIdenticalTick,FirstDifferentTick=-1;
    public string HashA="",HashB="";
    public bool LengthDiffer;
    public int LongerTicks;
    public List<string> OrdersA=new(),OrdersB=new();
    public string Summary()
    {
        if(Identical)return $"identical for {IdenticalSamples} samples ({ReplayComparison.Time(LastIdenticalTick)})";
        if(LengthDiffer&&FirstDifferentTick<0)return $"no sample ticks in common; lengths {ReplayComparison.Time(SamplesA==0?0:0)} A={SamplesA} B={SamplesB}";
        return $"first difference at {ReplayComparison.Time(FirstDifferentTick)} after {IdenticalSamples} identical samples (A {HashA} vs B {HashB})";
    }
    public static ReplayDiff Build(ReplayLog a,ReplayLog b,string pathA="",string pathB="")
    {
        var diff=new ReplayDiff
        {
            GeneratedUtc=DateTime.UtcNow.ToString("O"),PathA=pathA,PathB=pathB,
            MapA=ReplayComparison.MapNameOf(a),MapB=ReplayComparison.MapNameOf(b),
            FactionsA=$"{(Faction)a.PlayerFaction} vs {(Faction)a.EnemyFaction}",FactionsB=$"{(Faction)b.PlayerFaction} vs {(Faction)b.EnemyFaction}",
            ModelA=a.Model.Length==0?"(unknown)":a.Model,ModelB=b.Model.Length==0?"(unknown)":b.Model,
            SamplesA=a.Hashes.Count,SamplesB=b.Hashes.Count,
        };
        // Compare sample by sample, matching on the tick: a recording that stopped earlier simply runs out.
        int index=0;
        while(index<a.Hashes.Count&&index<b.Hashes.Count)
        {
            var left=a.Hashes[index];var right=b.Hashes[index];
            if(left.Tick!=right.Tick){diff.LengthDiffer=true;break;}
            diff.SamplesCompared++;
            if(left.Hash!=right.Hash)
            {
                diff.FirstDifferentTick=left.Tick;diff.HashA=left.Hash.ToString("x16");diff.HashB=right.Hash.ToString("x16");
                break;
            }
            diff.IdenticalSamples++;diff.LastIdenticalTick=left.Tick;
            index++;
        }
        diff.Identical=diff.FirstDifferentTick<0&&!diff.LengthDiffer&&diff.SamplesA==diff.SamplesB;
        if(diff.SamplesA!=diff.SamplesB)diff.LengthDiffer=true;
        if(diff.FirstDifferentTick>=0)
        {
            int tick=diff.FirstDifferentTick;
            diff.OrdersA=Window(a,tick);diff.OrdersB=Window(b,tick);
        }
        return diff;
    }
    // The orders just before and after a tick, so the divergent moment has context on both sides.
    private static List<string> Window(ReplayLog log,int tick)
        =>log.Entries.Where(entry=>Math.Abs(entry.Tick-tick)<=8*30)
            .Select(entry=>$"{ReplayComparison.Time(entry.Tick)} {(entry.Tick<=tick?"before":"after ")} {entry.Action} unit {entry.UnitId} -> ({entry.GoalX:F0},{entry.GoalY:F0})")
            .ToList();
}
public static class ReplayDiffIO
{
    public static string Directory=>System.IO.Path.Combine(ReplayIO.Directory,"diffs");
    private static readonly JsonSerializerOptions Options=new(){WriteIndented=true,IncludeFields=true,PropertyNameCaseInsensitive=true};
    public static string Write(ReplayDiff diff)
    {
        System.IO.Directory.CreateDirectory(Directory);
        string path=System.IO.Path.Combine(Directory,$"{DateTime.Now:yyyyMMdd-HHmmss}-diff.json");
        for(int suffix=2;File.Exists(path);suffix++)
            path=System.IO.Path.Combine(Directory,$"{DateTime.Now:yyyyMMdd-HHmmss}-diff-{suffix}.json");
        File.WriteAllText(path,JsonSerializer.Serialize(diff,Options));
        return path;
    }
    public static ReplayDiff Load(string path)
        =>JsonSerializer.Deserialize<ReplayDiff>(File.ReadAllText(path),Options)
          ??throw new InvalidDataException("Replay diff file is empty or unreadable.");
    public static int Run(Action<string> report,Action<string> fail)
    {
        var argument=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--replay-diff=",StringComparison.Ordinal));
        if(argument==null){fail("REPLAY_DIFF_FAILED pass --replay-diff=<a>,<b>");return 1;}
        var paths=argument["--replay-diff=".Length..].Split(',');
        if(paths.Length!=2||!File.Exists(paths[0])||!File.Exists(paths[1])){fail($"REPLAY_DIFF_FAILED needs two readable recordings, got '{argument}'");return 1;}
        try
        {
            var diff=ReplayDiff.Build(ReplayIO.Load(paths[0]),ReplayIO.Load(paths[1]),paths[0],paths[1]);
            foreach(var line in diff.OrdersA)report($"REPLAY_DIFF_ORDER A {line}");
            foreach(var line in diff.OrdersB)report($"REPLAY_DIFF_ORDER B {line}");
            string path=ReplayDiffIO.Write(diff);
            report($"REPLAY_DIFF_{(diff.FirstDifferentTick>=0?"DIVERGED":"OK")} {diff.Summary()}");
            report($"REPLAY_DIFF_REPORT path={path}");
            return diff.FirstDifferentTick>=0?2:0;
        }
        catch(Exception error){fail("REPLAY_DIFF_FAILED "+error.Message);return 1;}
    }
}
