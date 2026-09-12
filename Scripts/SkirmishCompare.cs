// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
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
    public int Compared,Same,TimelineMoved,OutcomeChanged,MissingOld,MissingNew;
    public double LargestShiftSeconds;
    public string LargestShiftMatch="";
    public List<SkirmishComparisonRow> Rows=new();
    public string Summary()=>$"compared {Compared}: same {Same}, timeline moved {TimelineMoved}, outcome changed {OutcomeChanged}, missing {MissingOld}+{MissingNew}"+
        (TimelineMoved>0?$", largest shift {LargestShiftSeconds:F1}s ({LargestShiftMatch})":"");
}
public sealed class SkirmishComparisonRow
{
    public string Difficulty="",Map="",Faction="",Status="";
    public int WinnerOld,WinnerNew;
    public double SecondsOld,SecondsNew,ShiftSeconds;
    public int InputsOld,InputsNew;
}
public static class SkirmishCompare
{
    private static readonly JsonSerializerOptions Options=new(){WriteIndented=true,IncludeFields=true,PropertyNameCaseInsensitive=true};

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
    public static SkirmishComparison Build(string oldPath,string newPath)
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
            row.Status=!hasOld?"missing-in-old":!hasNew?"missing-in-new":row.WinnerOld!=row.WinnerNew?"outcome-changed":row.ShiftSeconds!=0?"timeline-moved":"same";
            comparison.Compared+=hasOld&&hasNew?1:0;
            if(row.Status=="same")comparison.Same++;
            else if(row.Status=="timeline-moved")
            {
                comparison.TimelineMoved++;
                if(Math.Abs(row.ShiftSeconds)>Math.Abs(comparison.LargestShiftSeconds))
                {
                    comparison.LargestShiftSeconds=row.ShiftSeconds;
                    comparison.LargestShiftMatch=$"{row.Map} {row.Faction}";
                }
            }
            else if(row.Status=="outcome-changed")comparison.OutcomeChanged++;
            else if(row.Status=="missing-in-old")comparison.MissingOld++;
            else comparison.MissingNew++;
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
            var comparison=Build(paths[0],paths[1]);
            foreach(var row in comparison.Rows.Where(entry=>entry.Status!="same"))
                report($"SKIRMISH_COMPARE_ROW {row.Status} {row.Map} {row.Faction} winner {row.WinnerOld}->{row.WinnerNew} seconds {row.SecondsOld:F0}->{row.SecondsNew:F0} ({row.ShiftSeconds:+0.0;-0.0})");
            string output=System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://.build-cache"),"skirmish-compare.json");
            Write(comparison,output);
            report($"SKIRMISH_COMPARE_OK {comparison.Summary()}");
            report($"SKIRMISH_COMPARE_REPORT path={output}");
            return 0;
        }
        catch(Exception error){fail("SKIRMISH_COMPARE_FAILED "+error.Message);return 1;}
    }
}
