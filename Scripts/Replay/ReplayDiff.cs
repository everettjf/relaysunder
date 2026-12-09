// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayDiff.cs — 按哈希采样和输入窗口定位两份录制的首个差异。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：Summary、Build、Window。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>A comparison of stored samples. Input digest verification is independent of this comparison.</summary>
public sealed class ReplayDiff
{
    public string GeneratedUtc = "", PathA = "", PathB = "", MapA = "", MapB = "";
    public string FactionsA = "", FactionsB = "", ModelA = "", ModelB = "";
    public int SamplesA, SamplesB, SamplesCompared, IdenticalSamples;
    public bool Identical, LengthDiffer;
    public int LastIdenticalTick, FirstDifferentTick = -1, LongerTicks;
    public string HashA = "", HashB = "";
    public List<string> OrdersA = [], OrdersB = [];

    public string Summary()
    {
        if (FirstDifferentTick >= 0)
            return $"first difference at {ReplayComparison.Time(FirstDifferentTick)} after {IdenticalSamples} identical samples (A {HashA} vs B {HashB})";
        if (Identical)
            return $"identical for {IdenticalSamples} samples ({ReplayComparison.Time(LastIdenticalTick)})";
        return $"no sample ticks in common; lengths {ReplayComparison.Time(LongerTicks)} A={SamplesA} B={SamplesB}";
    }

    public static ReplayDiff Build(ReplayLog a, ReplayLog b, string pathA = "", string pathB = "")
    {
        var result = new ReplayDiff {
            GeneratedUtc = DateTime.UtcNow.ToString("O"), PathA = pathA, PathB = pathB,
            MapA = ReplayComparison.MapNameOf(a), MapB = ReplayComparison.MapNameOf(b),
            FactionsA = ReplayComparison.Factions(a), FactionsB = ReplayComparison.Factions(b),
            ModelA = ReplayComparison.ModelName(a), ModelB = ReplayComparison.ModelName(b),
            SamplesA = a.Hashes.Count, SamplesB = b.Hashes.Count, LengthDiffer = a.Hashes.Count != b.Hashes.Count
        };
        foreach (var (left,right) in a.Hashes.Zip(b.Hashes))
        {
            if (left.Tick != right.Tick) { result.LengthDiffer = true; break; }
            result.SamplesCompared++;
            if (left.Hash == right.Hash)
            {
                result.IdenticalSamples++;
                result.LastIdenticalTick = left.Tick;
                continue;
            }
            result.FirstDifferentTick = left.Tick;
            result.HashA = left.Hash.ToString("x16");
            result.HashB = right.Hash.ToString("x16");
            result.OrdersA = Window(a,left.Tick);
            result.OrdersB = Window(b,left.Tick);
            break;
        }
        result.Identical = !result.LengthDiffer && result.IdenticalSamples == result.SamplesA;
        return result;
    }

    private static List<string> Window(ReplayLog log, int tick) =>
        log.Entries.Where(order => Math.Abs((long)order.Tick - tick) <= 8 * 30)
            .Select(e => $"{ReplayComparison.Time(e.Tick)} {(e.Tick <= tick ? "before" : "after ")} {e.Action} unit {e.UnitId} -> ({e.GoalX:F0},{e.GoalY:F0})")
            .ToList();
}
