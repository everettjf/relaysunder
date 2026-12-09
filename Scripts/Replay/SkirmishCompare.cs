// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SkirmishCompare.cs — 汇总两轮脚本对战的胜负、时间和录制差异。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Parse、RecordingLog、Recording、Build。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
// Comparing two `--skirmish-benchmark` runs is how a rules or AI change is judged at a glance: which of the
// twenty scripted matches kept the same winner, which only shifted timeline, and which actually changed
// outcome. Everything is derived from the two logs, so no simulation runs here.
public sealed class SkirmishComparison
{
    public string GeneratedUtc="";
    public string PathOld="",PathNew="";
    public int Compared,Same,TimelineMoved,OutcomeChanged,MissingOld,MissingNew,OrderCountsChanged,MatchesDiffering;
    public double LargestShiftSeconds;
    public string LargestShiftMatch="";
    public List<SkirmishComparisonRow> Rows=new();
    public string Summary()=>$"compared {Compared}: same {Same}, timeline moved {TimelineMoved}, outcome changed {OutcomeChanged}, order counts changed {OrderCountsChanged}, recorded runs differing {MatchesDiffering}, missing {MissingOld}+{MissingNew}"+
        (TimelineMoved>0?$", largest shift {LargestShiftSeconds:F1}s ({LargestShiftMatch})":"");
}
/// <summary>同一对战场景在两轮基准中的比较记录。</summary>
public sealed class SkirmishComparisonRow
{
    public string Difficulty="",Map="",Faction="",Status="";
    public int WinnerOld,WinnerNew;
    public double SecondsOld,SecondsNew,ShiftSeconds;
    public int InputsOld,InputsNew;
    public string ActionsOld="",ActionsNew="",DiffersAt="";
    // Set when both runs recorded the same match: the first hash sample that differed, and whether the two
    // recordings were identical for their whole length.
    public int FirstDifferentTick=-1;
}
/// <summary>汇总两轮脚本对战的胜负、时间和录制差异。</summary>
public static class SkirmishCompare
{
    private static readonly JsonSerializerOptions Options=new(){WriteIndented=true,IncludeFields=true,PropertyNameCaseInsensitive=true};

    /// <summary>遭遇战比较读取和汇总的结果数据。</summary>
    private sealed class Result
    {
        public string? type{get;set;}
        public string? difficulty{get;set;}
        public string? map{get;set;}
        public string? faction{get;set;}
        public double seconds{get;set;}
        public int winner{get;set;}
    }
    // The benchmark prints one JSON object per match; anything else in the log is ignored.
    public static Dictionary<string,(double Seconds,int Winner)> Parse(string path)
    {
        var results=new Dictionary<string,(double,int)>();
        foreach(var line in File.ReadLines(path))
        {
            if(!line.StartsWith("{\"type\":\"result\"",StringComparison.Ordinal)&&!line.Contains("\"type\":\"result\""))continue;
            Result? parsed;
            try{parsed=JsonSerializer.Deserialize<Result>(line);}
            catch(JsonException){continue;}
            if(parsed?.map==null||parsed.faction==null)continue;
            string key=Key(parsed.difficulty??"",parsed.map,parsed.faction);
            results[key]=(parsed.seconds,parsed.winner);
        }
        return results;
    }
    private static string Key(string difficulty,string map,string faction)=>$"{difficulty} / {map} / {faction}";
    // Per-match recordings are optional: when the directories are supplied, each row also reports how many
    // orders the match contained and the action mix, which is what makes a model or AI change legible.
    private static ReplayLog? RecordingLog(string? directory,SkirmishComparisonRow row)
    {
        if(directory==null)return null;
        string path=System.IO.Path.Combine(directory,RecordingName(row.Map,row.Faction,row.Difficulty));
        if(!File.Exists(path))return null;
        try{return ReplayIO.Load(path);}catch(Exception){return null;}
    }
    private static string RecordingName(string map,string faction,string difficulty)
        =>$"{map.Replace(' ','-')}-{faction}-{difficulty}.json";
    private static (int Inputs,string Mix)? Recording(string? directory,string map,string faction,string difficulty)
    {
        if(directory==null)return null;
        string path=System.IO.Path.Combine(directory,RecordingName(map,faction,difficulty));
        if(!File.Exists(path))return null;
        var log=ReplayIO.Load(path);
        var mix=new Dictionary<string,int>();
        foreach(var entry in log.Entries)
        {
            string kind=entry.Action.StartsWith("build:",StringComparison.Ordinal)?"build"
                :entry.Action.StartsWith("enqueue:",StringComparison.Ordinal)?"recruit":entry.Action;
            mix[kind]=mix.GetValueOrDefault(kind)+1;
        }
        return (log.Entries.Count,string.Join(" ",mix.OrderBy(pair=>pair.Key).Select(pair=>$"{pair.Key}:{pair.Value}")));
    }
    public static SkirmishComparison Build(string oldPath,string newPath,string? oldReplays=null,string? newReplays=null)
    {
        var oldResults=Parse(oldPath);var newResults=Parse(newPath);
        var comparison=new SkirmishComparison{GeneratedUtc=DateTime.UtcNow.ToString("O"),PathOld=oldPath,PathNew=newPath};
        foreach(var key in oldResults.Keys.Union(newResults.Keys).OrderBy(entry=>entry,StringComparer.Ordinal))
        {
            var parts=key.Split(" / ");
            var row=new SkirmishComparisonRow{Difficulty=parts[0],Map=parts[1],Faction=parts[2]};
            bool hasOld=oldResults.TryGetValue(key,out var old);bool hasNew=newResults.TryGetValue(key,out var fresh);
            if(hasOld)  {row.WinnerOld=old.Item2;row.SecondsOld=old.Item1;}
            if(hasNew)  {row.WinnerNew=fresh.Item2;row.SecondsNew=fresh.Item1;}
            row.ShiftSeconds=hasOld&&hasNew?Math.Round(fresh.Seconds-old.Seconds,2):0;
            var oldRecording=Recording(oldReplays,row.Map,row.Faction,row.Difficulty);
            var newRecording=Recording(newReplays,row.Map,row.Faction,row.Difficulty);
            if(oldRecording is { } left){row.InputsOld=left.Inputs;row.ActionsOld=left.Mix;}
            if(newRecording is { } right){row.InputsNew=right.Inputs;row.ActionsNew=right.Mix;}
            if(RecordingLog(oldReplays,row) is { } leftLog&&RecordingLog(newReplays,row) is { } rightLog)
            {
                var diff=ReplayDiff.Build(leftLog,rightLog);
                row.FirstDifferentTick=diff.FirstDifferentTick;
                row.DiffersAt=diff.FirstDifferentTick>=0?ReplayComparison.Time(diff.FirstDifferentTick):"identical";
                if(diff.FirstDifferentTick>=0)comparison.MatchesDiffering++;
            }
            row.Status=!hasOld?"missing-in-old":!hasNew?"missing-in-new":row.WinnerOld!=row.WinnerNew?"outcome-changed":row.ShiftSeconds!=0?"timeline-moved":"same";
            comparison.Compared+=hasOld&&hasNew?1:0;
            // Counted with a switch rather than a chain of else-ifs: the order-count line used to sit inside
            // the chain and silently swallowed the missing rows.
            switch(row.Status)
            {
                case "same":comparison.Same++;break;
                case "timeline-moved":
                    comparison.TimelineMoved++;
                    if(Math.Abs(row.ShiftSeconds)>Math.Abs(comparison.LargestShiftSeconds))
                    {
                        comparison.LargestShiftSeconds=row.ShiftSeconds;
                        comparison.LargestShiftMatch=$"{row.Map} {row.Faction}";
                    }
                    break;
                case "outcome-changed":comparison.OutcomeChanged++;break;
                case "missing-in-old":comparison.MissingOld++;break;
                default:comparison.MissingNew++;break;
            }
            if(hasOld&&hasNew&&row.InputsOld!=row.InputsNew)comparison.OrderCountsChanged++;
            comparison.Rows.Add(row);
        }
        return comparison;
    }
    public static string Write(SkirmishComparison comparison,string? path=null)
    {
        path??=System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://.build-cache"),"skirmish-compare.json");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path,JsonSerializer.Serialize(comparison,Options));
        return path;
    }
    public static SkirmishComparison Load(string path)
        =>JsonSerializer.Deserialize<SkirmishComparison>(File.ReadAllText(path),Options)
          ??throw new InvalidDataException("Skirmish comparison report is empty or unreadable.");
    public static int Run(Action<string> report,Action<string> fail)
    {
        var argument=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--skirmish-compare=",StringComparison.Ordinal));
        if(argument==null){fail("SKIRMISH_COMPARE_FAILED pass --skirmish-compare=<old log>,<new log>");return 1;}
        var paths=argument["--skirmish-compare=".Length..].Split(',');
        if(paths.Length!=2||!File.Exists(paths[0])||!File.Exists(paths[1]))
        {
            fail($"SKIRMISH_COMPARE_FAILED needs two readable logs, got '{argument}'");
            return 1;
        }
        try
        {
            var replayArgument=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--skirmish-replays=",StringComparison.Ordinal));
            string? oldReplays=null,newReplays=null;
            if(replayArgument!=null)
            {
                var directories=replayArgument["--skirmish-replays=".Length..].Split(',');
                if(directories.Length==2){oldReplays=directories[0];newReplays=directories[1];}
            }
            var comparison=Build(paths[0],paths[1],oldReplays,newReplays);
            foreach(var row in comparison.Rows.Where(entry=>entry.Status!="same"||entry.InputsOld!=entry.InputsNew))
                report($"SKIRMISH_COMPARE_ROW {row.Status} {row.Map} {row.Faction} winner {row.WinnerOld}->{row.WinnerNew} seconds {row.SecondsOld:F0}->{row.SecondsNew:F0} ({row.ShiftSeconds:+0.0;-0.0}) orders {row.InputsOld}->{row.InputsNew}"+
                    (row.DiffersAt.Length>0?$" first difference {row.DiffersAt}":"")+
                    (row.ActionsOld.Length>0?$" / old [{row.ActionsOld}]":"")+(row.ActionsNew.Length>0?$" / new [{row.ActionsNew}]":""));
            string output=System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://.build-cache"),"skirmish-compare.json");
            Write(comparison,output);
            report($"SKIRMISH_COMPARE_OK {comparison.Summary()}");
            report($"SKIRMISH_COMPARE_REPORT path={output}");
            return 0;
        }
        catch(Exception error){fail("SKIRMISH_COMPARE_FAILED "+error.Message);return 1;}
    }
}
