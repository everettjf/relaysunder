// ReplayDiffIO.cs — 保存和读取回放分歧报告，并处理命令行指定的两份录制。
// 学习顺序：ReplayIO → ReplayDiff → 本文件 → ReplayDiffPanel。
// 使用方式：--replay-diff=<a>,<b> 输出首个不同采样的命令上下文；报告写入 replays/diffs。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

public static class ReplayDiffIO
{
    public static string Directory => Path.Combine(ReplayIO.Directory, "diffs");

    private static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static string Write(ReplayDiff diff)
    {
        string directory = Directory;
        System.IO.Directory.CreateDirectory(directory);
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        string stem = Path.Combine(directory, stamp + "-diff");
        string pending = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(pending, JsonSerializer.SerializeToUtf8Bytes(diff, Options));
            // Publish a complete report. If two writers choose the same second, each keeps its own file.
            for (int number = 1; ; number++)
            {
                string path = number == 1 ? stem + ".json" : $"{stem}-{number}.json";
                try
                {
                    File.Move(pending, path);
                    return path;
                }
                catch (IOException) when (File.Exists(path)) { }
            }
        }
        finally
        {
            File.Delete(pending);
        }
    }

    public static ReplayDiff Load(string path) =>
        JsonSerializer.Deserialize<ReplayDiff>(File.ReadAllText(path), Options)
        ?? throw new InvalidDataException("Replay diff file is empty or unreadable.");

    // A mismatched hash has exit code 2. Streams of different lengths can agree up to the last common sample.
    public static int Run(Action<string> report, Action<string> fail)
    {
        const string prefix = "--replay-diff=";
        try
        {
            var argument = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(prefix, StringComparison.Ordinal));
            if (argument == null)
            {
                fail("REPLAY_DIFF_FAILED pass --replay-diff=<a>,<b>");
                return 1;
            }
            string[] paths = argument[prefix.Length..].Split(',');
            if (paths.Length != 2 || !File.Exists(paths[0]) || !File.Exists(paths[1]))
            {
                fail($"REPLAY_DIFF_FAILED needs two readable recordings, got '{argument}'");
                return 1;
            }

            var diff = ReplayDiff.Build(ReplayIO.Load(paths[0]), ReplayIO.Load(paths[1]), paths[0], paths[1]);
            foreach (string order in diff.OrdersA) report("REPLAY_DIFF_ORDER A " + order);
            foreach (string order in diff.OrdersB) report("REPLAY_DIFF_ORDER B " + order);
            string path = Write(diff);
            bool diverged = diff.FirstDifferentTick >= 0;
            report((diverged ? "REPLAY_DIFF_DIVERGED " : "REPLAY_DIFF_OK ") + diff.Summary());
            report("REPLAY_DIFF_REPORT path=" + path);
            return diverged ? 2 : 0;
        }
        catch (Exception error)
        {
            fail("REPLAY_DIFF_FAILED " + error.Message);
            return 1;
        }
    }
}
