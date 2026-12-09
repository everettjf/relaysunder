// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SkirmishCompareTests.cs — 检验跨日志对局配对、结果分类与报告序列化。
// 学习顺序：SkirmishBenchmark → SkirmishCompare。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

public static class SkirmishCompareTests
{
    public static void Run(Action<bool, string> check)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            string Log(string name, params (string map, double seconds, int winner)[] rows)
            {
                string path = Path.Combine(directory.FullName, name);
                File.WriteAllLines(path, rows.Select(r => JsonSerializer.Serialize(new
                {
                    type = "result", difficulty = "Standard", r.map, faction = "Veil", r.seconds, r.winner
                })));
                return path;
            }
            string first = Log("first.log", ("Port", 100, 0), ("Lake", 123, 1), ("Dam", 75, 1), ("Farm", 91, 0));
            string next = Log("next.log", ("Tower", 17, 0), ("Lake", 90, 1), ("Dam", 80, 0), ("Port", 100, 0));
            var comparison = SkirmishCompare.Build(first, next);
            check(comparison.Same == 1 && comparison.TimelineMoved == 1 && comparison.OutcomeChanged == 1,
                "comparison pairs shuffled results by match identity and separates winners from durations");
            check(comparison.MissingOld == 1 && comparison.MissingNew == 1, "each missing match belongs to the correct side");
            check(comparison.LargestShiftMatch.Contains("Lake") && comparison.LargestShiftSeconds == -33,
                "largest duration change keeps its sign and match identity");
            var changed = comparison.Rows.Single(row => row.Map == "Dam");
            check(changed.WinnerOld == 1 && changed.WinnerNew == 0 && changed.ShiftSeconds == 5,
                "outcome row retains both winner indices and the signed time delta");
            string older = directory.CreateSubdirectory("older").FullName;
            string newer = directory.CreateSubdirectory("newer").FullName;
            var clip = new ReplayLog();
            clip.Hashes.Add((30, 7));
            clip.Entries.Add(new(1, 3, "move", -1, 5, 5, "test", false));
            ReplayIO.Save(clip, Path.Combine(older, "Port-Veil-Standard.json"));
            clip.Entries.Add(new(10, 3, "guard", -1, 5, 5, "test", false));
            ReplayIO.Save(clip, Path.Combine(newer, "Port-Veil-Standard.json"));
            var recorded = SkirmishCompare.Build(first, next, older, newer);
            var port = recorded.Rows.Single(row => row.Map == "Port");
            check(recorded.OrderCountsChanged == 1 && port.InputsOld == 1 && port.InputsNew == 2,
                "only the paired recordings with a changed order count affect the input total");
            check(port.ActionsOld.Contains("move") && port.ActionsNew.Contains("guard"), "per-match action mix comes from each corresponding recording");
            string report = Path.Combine(directory.FullName, "report.json");
            SkirmishCompare.Write(comparison, report);
            var saved = SkirmishCompare.Load(report);
            check(saved.Rows.Count == comparison.Rows.Count && saved.LargestShiftMatch == comparison.LargestShiftMatch
                && saved.Rows.Single(row => row.Map == "Dam").WinnerNew == 0, "comparison rows survive file serialization");
        }
        finally { directory.Delete(true); }
    }
}
