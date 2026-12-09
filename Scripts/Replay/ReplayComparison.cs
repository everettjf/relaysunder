// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayComparison.cs — 汇总两份回放的结果、动作构成和时间线差异。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Outcome、Build、LongestGap、PerMinute。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

/// <summary>Serializable measurements of two recordings; duration and input times are measured at 30 Hz.</summary>
public sealed class ReplayComparison
{
    public string GeneratedUtc = "", PathA = "", PathB = "", MapA = "", MapB = "";
    public string FactionsA = "", FactionsB = "", ModelA = "", ModelB = "";
    public int TicksA, TicksB, InputsA, InputsB, HashesA, HashesB;
    public bool DigestA, DigestB, FinishedA, FinishedB;
    public string OutcomeA = "", OutcomeB = "";
    public double FirstOrderSecondsA, FirstOrderSecondsB, LongestGapSecondsA, LongestGapSecondsB;
    public int[] OrdersPerMinuteA = [], OrdersPerMinuteB = [];
    public Dictionary<string,int> ActionMixA = new(), ActionMixB = new();
    public string[] Notes = [];
    public string DiffSummary = "";

    internal static int Duration(ReplayLog log) => log.FinalTicks > 0 ? log.FinalTicks : log.Hashes.LastOrDefault().Tick;
    internal static string MapNameOf(ReplayLog log) => ReplayIO.MapName(log);
    internal static string Factions(ReplayLog log) => $"{(Faction)log.PlayerFaction} vs {(Faction)log.EnemyFaction}";
    internal static string ModelName(ReplayLog log) => string.IsNullOrEmpty(log.Model) ? "(unknown)" : log.Model;
    public static string Time(int ticks) => ReplayDiagnosticsBundle.TimeText(ticks);

    public static string Outcome(ReplayLog log)
    {
        string result = !log.MatchFinished ? "unfinished" : log.Winner switch { 0 => "player won", 1 => "enemy won", _ => "nobody won" };
        if (log.MatchFinished && log.Version == 2)
        {
            result = "draw";
            if (log.InitialSnapshot is { Length: > 0 } snapshot)
            {
                using var document = JsonDocument.Parse(snapshot);
                if (document.RootElement.TryGetProperty("Participants",out var players) && players.ValueKind == JsonValueKind.Array)
                {
                    foreach (var player in players.EnumerateArray())
                    {
                        if (player.GetProperty("Id").GetInt32() != log.Winner) continue;
                        result = $"alliance {player.GetProperty("AllianceId").GetInt32() + 1} won";
                        break;
                    }
                }
            }
        }
        string reason = log.MatchFinished && log.Version != 2 ? $" ({log.EndReason})" : "";
        return $"{result} after {Time(Duration(log))}{reason}";
    }

    internal static string ActionKind(string wire) =>
        wire.StartsWith("build:", StringComparison.Ordinal) ? "build" :
        wire.StartsWith("enqueue:", StringComparison.Ordinal) ? "recruit" : wire;

    private static (double First, double Gap, int[] Minutes, Dictionary<string,int> Mix) Measure(ReplayLog log)
    {
        var minutes = new int[Math.Max(1, (int)Math.Ceiling(Duration(log) / 1800d))];
        var mix = new Dictionary<string,int>(StringComparer.Ordinal);
        int previous = log.Entries.FirstOrDefault()?.Tick ?? 0, first = previous, longest = 0;
        foreach (var order in log.Entries)
        {
            minutes[Math.Clamp(order.Tick / 1800, 0, minutes.Length - 1)]++;
            string kind = ActionKind(order.Action);
            mix[kind] = mix.GetValueOrDefault(kind) + 1;
            longest = Math.Max(longest, order.Tick - previous);
            previous = order.Tick;
        }
        return (first / 30d, longest / 30d, minutes, mix);
    }

    public static ReplayComparison Build(ReplayLog a, ReplayLog b, string pathA = "", string pathB = "")
    {
        var comparison = new ReplayComparison {
            GeneratedUtc = DateTime.UtcNow.ToString("O"), PathA = pathA, PathB = pathB,
            MapA = MapNameOf(a), MapB = MapNameOf(b), FactionsA = Factions(a), FactionsB = Factions(b),
            ModelA = ModelName(a), ModelB = ModelName(b), TicksA = Duration(a), TicksB = Duration(b),
            InputsA = a.Entries.Count, InputsB = b.Entries.Count, HashesA = a.Hashes.Count, HashesB = b.Hashes.Count,
            DigestA = a.DigestOk, DigestB = b.DigestOk, FinishedA = a.MatchFinished, FinishedB = b.MatchFinished,
            OutcomeA = Outcome(a), OutcomeB = Outcome(b), DiffSummary = ReplayDiff.Build(a,b,pathA,pathB).Summary()
        };
        (comparison.FirstOrderSecondsA, comparison.LongestGapSecondsA, comparison.OrdersPerMinuteA, comparison.ActionMixA) = Measure(a);
        (comparison.FirstOrderSecondsB, comparison.LongestGapSecondsB, comparison.OrdersPerMinuteB, comparison.ActionMixB) = Measure(b);
        comparison.Notes = comparison.Differences().ToArray();
        return comparison;
    }

    private IEnumerable<string> Differences()
    {
        if (MapA != MapB) yield return $"different maps: {MapA} vs {MapB}";
        if (FactionsA != FactionsB) yield return $"different factions: {FactionsA} vs {FactionsB}";
        if (ModelA != ModelB) yield return $"different model: {ModelA} vs {ModelB}";
        if (!DigestA || !DigestB) yield return $"input digest: A {(DigestA ? "ok" : "MISMATCH")}, B {(DigestB ? "ok" : "MISMATCH")}";
        if (InputsA != InputsB)
        {
            int delta = InputsB - InputsA;
            string percent = InputsA > 0 ? $", {delta * 100d / InputsA:+0.0;-0.0;0.0}%" : "";
            yield return $"recorded orders {InputsA} -> {InputsB} ({delta:+0;-0;0}{percent})";
        }
        if (OutcomeA != OutcomeB) yield return $"outcome changed: {OutcomeA} -> {OutcomeB}";
        if (FirstOrderSecondsA != FirstOrderSecondsB) yield return $"first order {FirstOrderSecondsA:F0}s vs {FirstOrderSecondsB:F0}s";
        foreach (string action in ActionMixA.Keys.Union(ActionMixB.Keys).Order(StringComparer.Ordinal))
        {
            int before = ActionMixA.GetValueOrDefault(action), after = ActionMixB.GetValueOrDefault(action);
            if (before != after) yield return $"{action}: {before} -> {after}";
        }
    }

    public string Summary() => string.Join("\n", new[] {
        $"A: {MapA} / {FactionsA} / model {ModelA} / {Time(TicksA)} / {InputsA} orders / {OutcomeA}",
        $"B: {MapB} / {FactionsB} / model {ModelB} / {Time(TicksB)} / {InputsB} orders / {OutcomeB}",
        $"orders per minute A {string.Join(",",OrdersPerMinuteA)}  B {string.Join(",",OrdersPerMinuteB)}",
        $"sample diff: {DiffSummary}"
    }.Concat(Notes.Select(note => "note: " + note)));

    public string OneLine() => $"{MapA}: {InputsA} orders, {OutcomeA} -> {InputsB} orders, {OutcomeB} / {DiffSummary}" +
        (Notes.Length == 0 ? "" : $" ({Notes.Length} note(s))");
}
