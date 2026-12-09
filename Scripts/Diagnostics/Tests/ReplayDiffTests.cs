// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayDiffTests.cs — 定位两段采样时间线的首个分歧，并检查清理录制的范围。
// 学习顺序：ReplayLog → ReplayDiff → ReplayStorage。
// 使用方式：从游戏线程调用；诊断运行使用独立场景并通过检查回调报告结果。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.IO;
using System.Linq;

namespace SignalFront;

public static class ReplayDiffTests
{
    public static void Run(Action<bool, string> check)
    {
        ReplayLog Recording(string action)
        {
            var log = new ReplayLog();
            log.Hashes.AddRange([(30, 7UL), (60, 29UL), (90, 41UL), (120, 55UL)]);
            log.Entries.Add(new(87, 9, action, -1, 3, 4, "near split", false));
            return log;
        }

        var left = Recording("move");
        var right = Recording("guard");
        var equal = ReplayDiff.Build(left, right);
        check(equal.Identical && equal.FirstDifferentTick < 0 && equal.IdenticalSamples == 4,
            "identical sampled worlds compare equal across different input streams");
        right.Hashes[2] = (90, 61);
        var diff = ReplayDiff.Build(left, right, "west", "east");
        check(!diff.Identical && diff.FirstDifferentTick == 90 && diff.LastIdenticalTick == 60 && diff.IdenticalSamples == 2,
            "difference begins at the first changed sample even if later samples agree");
        check(Convert.ToUInt64(diff.HashA, 16) == 41 && Convert.ToUInt64(diff.HashB, 16) == 61,
            "report retains each side's hash at the split");
        check(diff.OrdersA.Any(s => s.Contains("move")) && diff.OrdersB.Any(s => s.Contains("guard")),
            "divergence contains the two independent command histories");
        string report = ReplayDiffIO.Write(diff);
        try
        {
            var stored = ReplayDiffIO.Load(report);
            check(stored.PathA == "west" && stored.PathB == "east" && stored.FirstDifferentTick == 90
                && stored.OrdersA.SequenceEqual(diff.OrdersA), "saved difference report identifies the same input pair and order window");
        }
        finally { File.Delete(report); }
        right.Hashes.RemoveRange(2, 2);
        var shortRun = ReplayDiff.Build(left, right);
        check(shortRun.LengthDiffer && shortRun.IdenticalSamples == 2 && shortRun.SamplesA == 4 && shortRun.SamplesB == 2 && shortRun.LastIdenticalTick == 60,
            "unequal streams retain both sample counts and the last common boundary");

        CheckFolderOwnership(check);
        var before = ReplayStorage.LoadPolicy();
        try
        {
            var settings = new ReplayStorage.Policy(13, 7, 32L * 1024 * 1024, 19);
            ReplayStorage.SavePolicy(settings);
            check(ReplayStorage.LoadPolicy() == settings, "retention settings persist each independent limit");
        }
        finally { ReplayStorage.SavePolicy(before); }
        check(ReplayStorage.LoadPolicy() == before, "original retention settings restore exactly");

        var directory = Directory.CreateTempSubdirectory();
        try
        {
            string FileAt(int n) => Path.Combine(directory.FullName, $"recording-{n}.json");
            for (int n = 0; n < 4; n++)
            {
                File.WriteAllBytes(FileAt(n), new byte[12]);
                File.SetLastWriteTimeUtc(FileAt(n), DateTime.UnixEpoch.AddDays(n + 1));
            }
            // Sidecar directories count toward total usage. Keep their test separate from retention.
            string nested = Path.Combine(directory.CreateSubdirectory("reports").FullName, "notes.txt");
            File.WriteAllText(nested, "sidecar!");
            var usage = ReplayStorage.Usage(directory.FullName);
            check(usage.Files == 5 && usage.Bytes == 56, "recording folder usage includes nested reports and their bytes");
            File.Delete(nested);
            var countLimit = ReplayStorage.Preview(directory.FullName, 3);
            check(countLimit.Deleted == 1 && countLimit.FreedBytes == 12, "a count limit keeps exactly the newest three files");
            var estimate = ReplayStorage.Preview(directory.FullName, 0, 24);
            check(estimate.Deleted == 2 && estimate.FreedBytes == 24 && File.Exists(FileAt(0)), "size-budget preview accounts for the excess bytes without deleting");
            var actual = ReplayStorage.Prune(directory.FullName, 0, 24);
            check(actual == estimate && !File.Exists(FileAt(0)) && !File.Exists(FileAt(1))
                && File.Exists(FileAt(2)) && File.Exists(FileAt(3)), "retention removes exactly the oldest matching recordings");
        }
        finally { directory.Delete(true); }
    }

    private static void CheckFolderOwnership(Action<bool, string> check)
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            string older = Path.Combine(root.FullName, "older.json");
            string newer = Path.Combine(root.FullName, "newer.json");
            string sidecar = Path.Combine(root.CreateSubdirectory("diffs").FullName, "diff.json");
            File.WriteAllBytes(older, new byte[10]);
            File.WriteAllBytes(newer, new byte[20]);
            File.WriteAllBytes(sidecar, new byte[30]);
            File.SetLastWriteTimeUtc(older, DateTime.UnixEpoch.AddDays(1));
            File.SetLastWriteTimeUtc(newer, DateTime.UnixEpoch.AddDays(2));
            File.SetLastWriteTimeUtc(sidecar, DateTime.UnixEpoch.AddDays(3));
            var policy = new ReplayStorage.Policy(1, 4, 0);
            var preview = ReplayStorage.UserFolders(policy, false, root.FullName);
            check(preview.Deleted == 1 && preview.FreedBytes == 10 && preview.RemainingBytes == 50
                && File.Exists(older) && File.Exists(newer) && File.Exists(sidecar),
                "user-folder preview counts each recording and report exactly once and leaves them on disk");
            var actual = ReplayStorage.UserFolders(policy, true, root.FullName);
            check(actual == preview && !File.Exists(older) && File.Exists(newer) && File.Exists(sidecar),
                "the root recording limit removes its older recording and preserves the independently retained diff");
        }
        finally { root.Delete(true); }
    }
}
