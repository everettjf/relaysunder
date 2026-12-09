// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayFileTests.cs — 检验真实磁盘录制在开局及中盘的重建结果。
// 学习顺序：ReplayLog → ReplayIO → ReplaySession。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;

namespace SignalFront;

public static class ReplayFileTests
{
    public static void Run(Action<bool, string> check)
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        try
        {
            foreach (int start in new[] { 0, 75 })
            {
                Simulation Start()
                {
                    var sim = new Simulation(expandedMap: false) { ComputerEnabled = false };
                    for (int i = 0; i < start; i++) sim.Tick(1f / 30);
                    return sim;
                }
                var (original, verification) = ReplayRunner.RecordAndVerify("disk patrol", Start, 90, (sim, tick) =>
                {
                    if (tick != 12) return;
                    var soldier = sim.Units.First(u => u.Team == 0 && u.Kind == Kind.Infantry);
                    sim.Order(soldier, "move", -1, new Vector2(9, 9), "crossing patrol", true);
                }, _ => { }, hybridRuleLayer: false);

                check(verification.Contains("REPLAY_MATCH_OK"), $"recorded fixture from {start} reproduces before disk IO");
                ReplayIO.Save(original, path);
                var copy = ReplayIO.Load(path);
                check(copy.Entries.SequenceEqual(original.Entries) && copy.Entries.Single().Tick == start + 12,
                    $"disk replay from {start} preserves the timed patrol command");
                check(copy.InitialSnapshot == original.InitialSnapshot && copy.Hashes.SequenceEqual(original.Hashes)
                    && copy.DigestOk && !copy.HybridRuleLayer, $"disk replay from {start} preserves the sampled world and rule layer");
                var player = new ReplaySession(copy);
                check(player.Sim.TickIndex == start, $"disk replay begins on the saved tick {start}");
                player.Step(91);
                check(player.Finished && player.Verified && player.Sim.WorldHash() == copy.Hashes[^1].Hash,
                    $"disk replay from {start} reaches its recorded final state");

                player.SeekTo(start + 5);
                check(player.Verified && !player.Finished && player.NextEntryTick() == start + 12,
                    "seeking backward resets the world before the next input");
                player.SeekTo(start + 25);
                ulong halfway = player.Sim.WorldHash();
                check(player.PreviousEntryTick() == start + 12, "previous order points to the patrol after stepping past it");
                player.SeekTo(start + 10);
                player.SeekTo(start + 25);
                check(player.Verified && player.Sim.WorldHash() == halfway, "repeated seeks recover the same intermediate state");
                player.SeekTo(copy.FinalTicks);
                check(player.Verified && player.Sim.WorldHash() == copy.Hashes[^1].Hash, "rewind and seek forward verify all crossed hash samples");
                if (start == 0) CheckReports(check, path, copy);
                string json = File.ReadAllText(path).Replace(copy.InputDigest, new string('0', 64), StringComparison.Ordinal);
                File.WriteAllText(path, json);
                check(!ReplayIO.Load(path).DigestOk, "disk replay flags an altered input digest");
            }
        }
        finally { File.Delete(path); }
    }

    private static void CheckReports(Action<bool, string> check, string path, ReplayLog log)
    {
        string first = ReplayIO.Save(log);
        try
        {
            string second = ReplayIO.Save(log);
            try { check(first != second && File.Exists(first) && File.Exists(second), "adjacent saves retain both named recordings"); }
            finally { File.Delete(second); }
        }
        finally { File.Delete(first); }

        var comparison = ReplayComparison.Build(log, ReplayIO.Load(path), path, path);
        check(comparison.OrdersPerMinuteA.Sum() == log.Entries.Count && comparison.ActionMixA["move"] == 1
            && Math.Abs(comparison.FirstOrderSecondsA - .4) < .001, "comparison attributes the recorded order to its minute and action");
        string compared = ReplayComparisonIO.Write(comparison);
        try
        {
            var read = ReplayComparisonIO.Load(compared);
            check(read.InputsA == read.InputsB && read.FirstOrderSecondsA == read.FirstOrderSecondsB
                && read.ActionMixB["move"] == 1 && read.DiffSummary == comparison.DiffSummary, "serialized comparison preserves equal timelines");
        }
        finally { File.Delete(compared); }

        var broken = ReplayIO.Load(path);
        broken.Hashes[1] = (broken.Hashes[1].Tick, broken.Hashes[1].Hash ^ 1);
        var mismatch = new ReplaySession(broken);
        mismatch.Step(90);
        check(!mismatch.Verified && mismatch.DivergentTick == 60 && mismatch.DescribePrecedingOrder(60).Contains("move"),
            "a changed hash reports its sample tick and preceding order");
        string report = ReplayDiagnostics.Write(mismatch, "verification exercise", path);
        try
        {
            var bundle = ReplayDiagnosticsReader.Load(report);
            check(bundle.DivergentTick == 60 && bundle.ExpectedHash != bundle.ActualHash && bundle.Reason == "verification exercise",
                "diagnostics identify the divergent boundary and both compared hashes");
            check(bundle.PrecedingOrders.Any(e => e.Tick == 12 && e.Action == "move") && bundle.Units.Length > 0
                && bundle.Teams.Select(team => team.Team).SequenceEqual(new[] { 0, 1 }), "report includes both teams, live units and nearby commands");
            check(bundle.ReplaySha256 == ReplayIO.FileSha256(path) && bundle.ReplaySha256.Length == 64
                && bundle.InputDigestOk && bundle.Summary().Contains("00:02"), "shared recording checksum, digest status and readable split time survive serialization");
        }
        finally { File.Delete(report); }
    }
}
