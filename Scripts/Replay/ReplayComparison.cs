// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayComparison.cs — 汇总两份回放的结果、动作构成和时间线差异。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Outcome、Build、LongestGap、PerMinute。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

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
