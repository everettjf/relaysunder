// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SkirmishCompare.cs — 汇总两轮脚本对战的胜负、时间和录制差异。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Parse、ReadRecording、DescribeInputs、Build。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

public sealed class SkirmishComparison
{
    public string GeneratedUtc = "", PathOld = "", PathNew = "";
    public int Compared, Same, TimelineMoved, OutcomeChanged, MissingOld, MissingNew, OrderCountsChanged, MatchesDiffering;
    public double LargestShiftSeconds;
    public string LargestShiftMatch = "";
    public List<SkirmishComparisonRow> Rows = [];

    public string Summary()
    {
        string summary = $"compared {Compared}: same {Same}, timeline moved {TimelineMoved}, outcome changed {OutcomeChanged}, order counts changed {OrderCountsChanged}, recorded runs differing {MatchesDiffering}, missing {MissingOld}+{MissingNew}";
        if (LargestShiftMatch.Length > 0)
            summary += $", largest shift {LargestShiftSeconds:F1}s ({LargestShiftMatch})";
        return summary;
    }
}

public sealed class SkirmishComparisonRow
{
    public string Difficulty = "", Map = "", Faction = "", Status = "";
    public int WinnerOld, WinnerNew;
    public double SecondsOld, SecondsNew, ShiftSeconds;
    public int InputsOld, InputsNew;
    public string ActionsOld = "", ActionsNew = "", DiffersAt = "";
    public int FirstDifferentTick = -1;
}

public static class SkirmishCompare
{
    private static readonly JsonSerializerOptions Options = new() { IncludeFields = true, WriteIndented = true, PropertyNameCaseInsensitive = true };

    /// <summary>Read only the benchmark's JSON result records. A later result for the same matchup supersedes an earlier one.</summary>
    public static Dictionary<string,(double Seconds,int Winner)> Parse(string path)
    {
        var result = new Dictionary<string,(double,int)>(StringComparer.Ordinal);
        foreach (string line in File.ReadLines(path))
        {
            if (!line.TrimStart().StartsWith('{')) continue;
            try
            {
                using var json = JsonDocument.Parse(line);
                var obj = json.RootElement;
                if (!obj.TryGetProperty("type",out var type) || type.GetString() != "result") continue;
                string key = string.Join(" / ", new[] { "difficulty","map","faction" }.Select(name => obj.GetProperty(name).GetString()));
                result[key] = (obj.GetProperty("seconds").GetDouble(),obj.GetProperty("winner").GetInt32());
            }
            catch (JsonException) { /* Ignore truncated log lines. */ }
        }
        return result;
    }

    public static SkirmishComparison Build(string oldPath, string newPath, string? oldReplays = null, string? newReplays = null)
    {
        var before = Parse(oldPath);
        var after = Parse(newPath);
        var report = new SkirmishComparison { GeneratedUtc = DateTime.UtcNow.ToString("O"), PathOld = oldPath, PathNew = newPath };
        foreach (string key in before.Keys.Union(after.Keys).Order(StringComparer.Ordinal))
        {
            var identity = key.Split(" / ");
            bool hasOld = before.TryGetValue(key,out var previous);
            bool hasNew = after.TryGetValue(key,out var current);
            var row = new SkirmishComparisonRow {
                Difficulty = identity[0], Map = identity[1], Faction = identity[2],
                SecondsOld = previous.Seconds, SecondsNew = current.Seconds, WinnerOld = previous.Winner, WinnerNew = current.Winner
            };
            report.Rows.Add(row);
            if (!hasOld) { row.Status = "missing-in-old"; report.MissingOld++; }
            else if (!hasNew) { row.Status = "missing-in-new"; report.MissingNew++; }
            else
            {
                report.Compared++;
                row.ShiftSeconds = current.Seconds - previous.Seconds;
                if (previous.Winner != current.Winner) { row.Status = "outcome-changed"; report.OutcomeChanged++; }
                else if (row.ShiftSeconds != 0) { row.Status = "timeline-moved"; report.TimelineMoved++; }
                else { row.Status = "same"; report.Same++; }
                if (Math.Abs(row.ShiftSeconds) > Math.Abs(report.LargestShiftSeconds))
                {
                    report.LargestShiftSeconds = row.ShiftSeconds;
                    report.LargestShiftMatch = $"{row.Map} {row.Faction}";
                }
            }

            string filename = $"{row.Map.Replace(' ','-')}-{row.Faction}-{row.Difficulty}.json";
            var left = ReadRecording(oldReplays,filename);
            var right = ReadRecording(newReplays,filename);
            if (left != null) (row.InputsOld,row.ActionsOld) = DescribeInputs(left);
            if (right != null) (row.InputsNew,row.ActionsNew) = DescribeInputs(right);
            if (left == null || right == null) continue;
            if (row.InputsOld != row.InputsNew) report.OrderCountsChanged++;
            var diff = ReplayDiff.Build(left,right);
            if (diff.FirstDifferentTick >= 0)
            {
                report.MatchesDiffering++;
                row.DiffersAt = ReplayComparison.Time(diff.FirstDifferentTick);
                row.FirstDifferentTick = diff.FirstDifferentTick;
            }
        }
        return report;
    }

    private static ReplayLog? ReadRecording(string? directory, string filename)
    {
        if (directory == null || Path.GetFileName(filename) != filename) return null;
        string path = Path.Combine(directory,filename);
        return File.Exists(path) ? ReplayIO.Load(path) : null;
    }

    private static (int,string) DescribeInputs(ReplayLog log) => (log.Entries.Count,
        string.Join(" ",log.Entries.GroupBy(e => ReplayComparison.ActionKind(e.Action)).OrderBy(g => g.Key,StringComparer.Ordinal).Select(g => $"{g.Key}:{g.Count()}")));

    public static string Write(SkirmishComparison comparison, string? path = null)
    {
        path ??= ProjectSettings.GlobalizePath("res://.build-cache/skirmish-compare.json");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path,JsonSerializer.Serialize(comparison,Options));
        return path;
    }

    public static SkirmishComparison Load(string path) =>
        JsonSerializer.Deserialize<SkirmishComparison>(File.ReadAllText(path),Options) ?? throw new InvalidDataException("Empty skirmish comparison.");

    public static int Run(Action<string> report, Action<string> fail)
    {
        try
        {
            string[] Pair(string prefix) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(prefix,StringComparison.Ordinal))?[prefix.Length..].Split(',') ?? [];
            var logs = Pair("--skirmish-compare=");
            var recordings = Pair("--skirmish-replays=");
            if (logs.Length != 2 || recordings.Length is not (0 or 2)) throw new ArgumentException("Expected a pair of paths.");
            var result = Build(logs[0],logs[1],recordings.ElementAtOrDefault(0),recordings.ElementAtOrDefault(1));
            foreach (var row in result.Rows.Where(r => r.Status != "same" || r.InputsOld != r.InputsNew || r.FirstDifferentTick >= 0))
            {
                report($"SKIRMISH_COMPARE_ROW {row.Status} {row.Map} {row.Faction} winner {row.WinnerOld}->{row.WinnerNew} seconds {row.SecondsOld}->{row.SecondsNew} ({row.ShiftSeconds:+0.0;-0.0;+0.0}) orders {row.InputsOld}->{row.InputsNew}");
                if (recordings.Length > 0) report($"  orders {row.InputsOld}->{row.InputsNew} / old [{row.ActionsOld}] / new [{row.ActionsNew}] {row.DiffersAt}");
            }
            report($"SKIRMISH_COMPARE_OK {result.Summary()}");
            report($"SKIRMISH_COMPARE_REPORT path={Write(result)}");
            return 0;
        }
        catch (Exception error) { fail($"SKIRMISH_COMPARE_FAILED {error.Message}"); return 1; }
    }
}
