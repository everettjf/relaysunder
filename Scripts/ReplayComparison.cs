// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
// Comparing two recordings is the fastest way to answer "did that change anything?" while tuning the model or
// the rules: same map and factions, so the order counts, the action mix and the outcome are directly
// comparable. Everything here is derived from the logs, so a comparison needs no simulation.
public sealed class ReplayComparison
{
    public string GeneratedUtc="";
    public string PathA="",PathB="";
    public string MapA="",MapB="";
    public string FactionsA="",FactionsB="",ModelA="",ModelB="";
    public int TicksA,TicksB,InputsA,InputsB,HashesA,HashesB;
    public bool DigestA,DigestB,FinishedA,FinishedB;
    public string OutcomeA="",OutcomeB="";
    public double FirstOrderSecondsA,FirstOrderSecondsB,LongestGapSecondsA,LongestGapSecondsB;
    public int[] OrdersPerMinuteA=Array.Empty<int>(),OrdersPerMinuteB=Array.Empty<int>();
    public Dictionary<string,int> ActionMixA=new(),ActionMixB=new();
    public string[] Notes=Array.Empty<string>();
    // The tick-level answer for the same pair: identical for the whole recording, or the first sample that
    // differed. Two runs of the same match from different builds are what this is for.
    public string DiffSummary="";

    public static string Outcome(ReplayLog log)
    {
        // A recording made before the outcome was written has FinalTicks zero, so the last hash sample is the
        // best available length rather than "00:00".
        int ticks=log.FinalTicks>0?log.FinalTicks:log.Hashes.Count==0?0:log.Hashes[^1].Tick;
        if(log.Version==2&&log.MatchFinished)
        {
            var players=SaveGame.Decode(log.InitialSnapshot!).Participants!;
            return log.Winner>=0&&log.Winner<players.Length?$"alliance {players[log.Winner].AllianceId+1} won after {Time(ticks)}":$"draw after {Time(ticks)}";
        }
        return !log.MatchFinished?$"unfinished after {Time(ticks)}":$"{(log.Winner==0?"player":log.Winner==1?"enemy":"nobody")} won after {Time(ticks)} ({log.EndReason})";
    }
    public static string Time(int ticks)=>$"{(int)(ticks/30)/60:00}:{(int)(ticks/30)%60:00}";
    private static double Seconds(int ticks)=>ticks/30.0;
    public static ReplayComparison Build(ReplayLog a,ReplayLog b,string pathA="",string pathB="")
    {
        var comparison=new ReplayComparison
        {
            GeneratedUtc=DateTime.UtcNow.ToString("O"),PathA=pathA,PathB=pathB,
            MapA=MapName(a),MapB=MapName(b),
            FactionsA=$"{(Faction)a.PlayerFaction} vs {(Faction)a.EnemyFaction}",FactionsB=$"{(Faction)b.PlayerFaction} vs {(Faction)b.EnemyFaction}",
            ModelA=a.Model.Length==0?"(unknown)":a.Model,ModelB=b.Model.Length==0?"(unknown)":b.Model,
            TicksA=a.FinalTicks>0?a.FinalTicks:a.Hashes.Count==0?0:a.Hashes[^1].Tick,
            TicksB=b.FinalTicks>0?b.FinalTicks:b.Hashes.Count==0?0:b.Hashes[^1].Tick,
            InputsA=a.Entries.Count,InputsB=b.Entries.Count,HashesA=a.Hashes.Count,HashesB=b.Hashes.Count,
            DigestA=a.DigestOk,DigestB=b.DigestOk,FinishedA=a.MatchFinished,FinishedB=b.MatchFinished,
            OutcomeA=Outcome(a),OutcomeB=Outcome(b),
            FirstOrderSecondsA=FirstOrder(a),FirstOrderSecondsB=FirstOrder(b),
            LongestGapSecondsA=LongestGap(a),LongestGapSecondsB=LongestGap(b),
            OrdersPerMinuteA=Array.Empty<int>(),
            OrdersPerMinuteB=Array.Empty<int>(),
            ActionMixA=Mix(a),ActionMixB=Mix(b),
        };
        // The buckets need the spans, which are only known once the object exists.
        comparison.OrdersPerMinuteA=PerMinute(a,Math.Max(1,(int)Math.Ceiling(Seconds(comparison.TicksA)/60.0)));
        comparison.OrdersPerMinuteB=PerMinute(b,Math.Max(1,(int)Math.Ceiling(Seconds(comparison.TicksB)/60.0)));
        comparison.DiffSummary=ReplayDiff.Build(a,b,pathA,pathB).Summary();
        var notes=new List<string>();
        if(comparison.MapA!=comparison.MapB)notes.Add($"different maps: {comparison.MapA} vs {comparison.MapB}");
        if(comparison.FactionsA!=comparison.FactionsB)notes.Add($"different factions: {comparison.FactionsA} vs {comparison.FactionsB}");
        if(comparison.ModelA!=comparison.ModelB)notes.Add($"different model: {comparison.ModelA} vs {comparison.ModelB}");
        if(comparison.InputsA!=comparison.InputsB)
        {
            int delta=comparison.InputsB-comparison.InputsA;
            notes.Add($"recorded orders {comparison.InputsA} -> {comparison.InputsB} ({(delta>0?"+":"")}{delta}, {(comparison.InputsA==0?"n/a":$"{100.0*delta/comparison.InputsA:+0.0;-0.0}%")})");
        }
        if(comparison.OutcomeA!=comparison.OutcomeB)notes.Add($"outcome changed: {comparison.OutcomeA} -> {comparison.OutcomeB}");
        if(Math.Abs(comparison.FirstOrderSecondsA-comparison.FirstOrderSecondsB)>=1)
            notes.Add($"first order {comparison.FirstOrderSecondsA:F0}s vs {comparison.FirstOrderSecondsB:F0}s");
        if(Math.Abs(comparison.LongestGapSecondsA-comparison.LongestGapSecondsB)>=15)
            notes.Add($"longest gap between orders {comparison.LongestGapSecondsA:F0}s vs {comparison.LongestGapSecondsB:F0}s");
        foreach(var kind in comparison.ActionMixA.Keys.Union(comparison.ActionMixB.Keys).OrderBy(key=>key))
        {
            int left=comparison.ActionMixA.GetValueOrDefault(kind),right=comparison.ActionMixB.GetValueOrDefault(kind);
            if(left!=right)notes.Add($"{kind}: {left} -> {right}");
        }
        if(!comparison.DigestA||!comparison.DigestB)notes.Add("at least one recording reports a damaged input digest");
        comparison.Notes=notes.ToArray();
        return comparison;
    }
    internal static string MapNameOf(ReplayLog log)=>ReplayIO.MapName(log);
    private static string MapName(ReplayLog log)=>MapNameOf(log);
    private static double FirstOrder(ReplayLog log)=>log.Entries.Count==0?0:Seconds(log.Entries.Min(entry=>entry.Tick));
    private static double LongestGap(ReplayLog log)
    {
        if(log.Entries.Count<2)return 0;
        int previous=log.Entries[0].Tick;double longest=0;
        foreach(var entry in log.Entries.Skip(1)){longest=Math.Max(longest,Seconds(entry.Tick-previous));previous=entry.Tick;}
        return longest;
    }
    private static int[] PerMinute(ReplayLog log,int minutes)
    {
        var buckets=new int[Math.Max(1,minutes)];
        foreach(var entry in log.Entries)
        {
            int minute=Math.Clamp((int)(Seconds(entry.Tick)/60),0,buckets.Length-1);
            buckets[minute]++;
        }
        return buckets;
    }
    private static Dictionary<string,int> Mix(ReplayLog log)
    {
        var mix=new Dictionary<string,int>();
        foreach(var entry in log.Entries)
        {
            string kind=entry.Action.StartsWith("build:",StringComparison.Ordinal)?"build"
                :entry.Action.StartsWith("enqueue:",StringComparison.Ordinal)?"recruit"
                :entry.Action;
            mix[kind]=mix.GetValueOrDefault(kind)+1;
        }
        return mix;
    }
    public string Summary()
    {
        var lines=new List<string>
        {
            $"A: {MapA} / {FactionsA} / model {ModelA} / {Time(TicksA)} / {InputsA} orders / {OutcomeA}",
            $"B: {MapB} / {FactionsB} / model {ModelB} / {Time(TicksB)} / {InputsB} orders / {OutcomeB}",
            $"orders per minute A {string.Join(",",OrdersPerMinuteA)}  B {string.Join(",",OrdersPerMinuteB)}",
            "sample diff: "+DiffSummary,
        };
        lines.AddRange(Notes.Select(note=>"note: "+note));
        return string.Join("\n",lines);
    }
    public string OneLine()=>$"{MapA}: {InputsA} orders, {OutcomeA} -> {InputsB} orders, {OutcomeB} / {DiffSummary}"+(Notes.Length==0?"":" ("+Notes.Length+" note(s))");
}
public static class ReplayComparisonIO
{
    public static string Directory=>System.IO.Path.Combine(ReplayIO.Directory,"comparisons");
    // IncludeFields matters: the comparison type exposes its numbers as fields, and without it the report
    // would serialise to an empty object and read back as zeros.
    private static readonly JsonSerializerOptions Options=new(){WriteIndented=true,PropertyNameCaseInsensitive=true,IncludeFields=true};
    public static string Write(ReplayComparison comparison)
    {
        System.IO.Directory.CreateDirectory(Directory);
        string name=$"{DateTime.Now:yyyyMMdd-HHmmss}-comparison.json";
        string path=System.IO.Path.Combine(Directory,name);
        for(int suffix=2;File.Exists(path);suffix++)path=System.IO.Path.Combine(Directory,$"{DateTime.Now:yyyyMMdd-HHmmss}-comparison-{suffix}.json");
        File.WriteAllText(path,JsonSerializer.Serialize(comparison,Options));
        return path;
    }
    public static ReplayComparison Load(string path)
        =>JsonSerializer.Deserialize<ReplayComparison>(File.ReadAllText(path),Options)
          ??throw new InvalidDataException("Comparison file is empty or unreadable.");
    public static string? Newest()
    {
        if(!System.IO.Directory.Exists(Directory))return null;
        return new DirectoryInfo(Directory).GetFiles("*.json").OrderByDescending(file=>file.LastWriteTimeUtc).FirstOrDefault()?.FullName;
    }
}

// Command-line comparison of the two newest recordings, for tuning runs: run a match or two, then compare.
public static class ReplayComparisonCli
{
    public static int Run(Action<string> report,Action<string> fail)
    {
        try
        {
            var directory=new DirectoryInfo(ReplayIO.Directory);
            if(!directory.Exists){fail("REPLAY_COMPARE_FAILED no recordings");return 1;}
            var files=directory.GetFiles("*.json").OrderByDescending(file=>file.LastWriteTimeUtc).Take(2).ToArray();
            if(files.Length<2){fail("REPLAY_COMPARE_FAILED fewer than two recordings");return 1;}
            var newer=ReplayIO.Load(files[0].FullName);var older=ReplayIO.Load(files[1].FullName);
            var comparison=ReplayComparison.Build(older,newer,files[1].FullName,files[0].FullName);
            string path=ReplayComparisonIO.Write(comparison);
            foreach(var line in comparison.Summary().Split('\n'))report("REPLAY_COMPARE "+line);
            report($"REPLAY_COMPARE_REPORT path={path}");
            return 0;
        }
        catch(Exception error){fail("REPLAY_COMPARE_FAILED "+error.Message);return 1;}
    }
}
