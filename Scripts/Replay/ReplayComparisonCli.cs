// ReplayComparisonCli.cs — 为最近两份录制生成比较报告，并输出逐行摘要。
// 学习顺序：ReplayIO → ReplayComparison → ReplayComparisonIO → 本文件。
// 使用方式：由 --replay-compare 入口调用；成功返回 0，录制不足或读写失败返回 1。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.IO;
using System.Linq;

namespace SignalFront;

public static class ReplayComparisonCli
{
    public static int Run(Action<string> report, Action<string> fail)
    {
        try
        {
            var recordings = new DirectoryInfo(ReplayIO.Directory);
            if (!recordings.Exists)
            {
                fail("REPLAY_COMPARE_FAILED no recordings");
                return 1;
            }

            var latest = recordings.EnumerateFiles("*.json", SearchOption.TopDirectoryOnly)
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .ThenBy(file => file.Name, StringComparer.Ordinal)
                .Take(2).ToArray();
            if (latest.Length < 2)
            {
                fail("REPLAY_COMPARE_FAILED fewer than two recordings");
                return 1;
            }

            string older = latest[1].FullName;
            string newer = latest[0].FullName;
            var comparison = ReplayComparison.Build(ReplayIO.Load(older), ReplayIO.Load(newer), older, newer);
            string path = ReplayComparisonIO.Write(comparison);
            foreach (string line in comparison.Summary().Split('\n'))
                report("REPLAY_COMPARE " + line);
            report("REPLAY_COMPARE_REPORT path=" + path);
            return 0;
        }
        catch (Exception error)
        {
            fail("REPLAY_COMPARE_FAILED " + error.Message);
            return 1;
        }
    }
}
