// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayStorage.cs — 预览并执行回放及诊断文件的显式保留策略。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：ApplyRetention、LoadPolicy、SavePolicy、Describe。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

public static class ReplayStorage
{
    private const long MiB = 1024L * 1024;
    private const string PolicyPath = "user://replay-storage.cfg";
    public readonly record struct Policy(int KeepReplays, int KeepSidecars, long MaxBytes, int KeepBenchmark = 200);
    public readonly record struct PruneResult(int Deleted, long FreedBytes, long RemainingBytes);

    private static FileInfo[] Inventory(string directory, bool recursive) => Directory.Exists(directory)
        ? new DirectoryInfo(directory).GetFiles("*",new EnumerationOptions {
            RecurseSubdirectories = recursive, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false
        }).OrderBy(f => f.LastWriteTimeUtc).ThenBy(f => f.FullName,StringComparer.Ordinal).ToArray()
        : [];

    /// <summary>Preview and cleanup select the same oldest files. The managed recording root and report directories have separate budgets.</summary>
    private static PruneResult ApplyRetention(string directory, int keepNewest, long maxBytes, bool delete, bool recursive = true)
    {
        var files = Inventory(directory,recursive);
        long total = files.Sum(f => f.Length), freed = 0;
        int removed = 0;
        foreach (var file in files)
        {
            if ((keepNewest <= 0 || files.Length - removed <= keepNewest) && (maxBytes <= 0 || total - freed <= maxBytes)) break;
            long size = file.Length;
            if (delete) file.Delete();
            removed++;
            freed += size;
        }
        return new(removed,freed,total - freed);
    }

    public static PruneResult Prune(string directory, int keepNewest = 0, long maxBytes = 0) => ApplyRetention(directory,keepNewest,maxBytes,true);
    public static PruneResult Preview(string directory, int keepNewest = 0, long maxBytes = 0) => ApplyRetention(directory,keepNewest,maxBytes,false);

    public static Policy LoadPolicy()
    {
        using var cfg = new ConfigFile();
        if (cfg.Load(PolicyPath) != Error.Ok) return new(50,20,0,200);
        int Count(string key,int fallback) => Math.Max(1,cfg.GetValue("storage",key,fallback).AsInt32());
        long budget = Math.Max(0,cfg.GetValue("storage","max_megabytes",0).AsInt32()) * MiB;
        return new(Count("keep_replays",50),Count("keep_sidecars",20),budget,Count("keep_benchmark",200));
    }

    public static void SavePolicy(Policy policy)
    {
        using var cfg = new ConfigFile();
        cfg.Load(PolicyPath);
        cfg.SetValue("storage","keep_replays",Math.Max(1,policy.KeepReplays));
        cfg.SetValue("storage","keep_sidecars",Math.Max(1,policy.KeepSidecars));
        cfg.SetValue("storage","max_megabytes",Math.Max(0,policy.MaxBytes) / MiB);
        cfg.SetValue("storage","keep_benchmark",Math.Max(1,policy.KeepBenchmark));
        if (cfg.Save(PolicyPath) != Error.Ok) throw new IOException("Could not save replay storage policy.");
    }

    public static string Describe(Policy policy) =>
        GameText.F("keep {0} recordings, {1} of each report kind and {2} benchmark files",policy.KeepReplays,policy.KeepSidecars,policy.KeepBenchmark) +
        (policy.MaxBytes > 0 ? GameText.F(", at most {0:F0} MB",policy.MaxBytes / (double)MiB) : GameText.T(", no size limit"));

    private static IEnumerable<(string Name,string Path)> Folders(string root) => new[] {
        ("recordings",root), ("diagnostics",Path.Combine(root,"diagnostics")),
        ("diffs",Path.Combine(root,"diffs")), ("comparisons",Path.Combine(root,"comparisons"))
    };

    internal static PruneResult UserFolders(Policy policy, bool delete, string root)
    {
        // Counting reports twice can preview or delete more files than the selected policy allows.
        var parts = Folders(root).Select(f => ApplyRetention(f.Path,
            f.Name == "recordings" ? policy.KeepReplays : Override(f.Name + "_keep",policy.KeepSidecars),
            policy.MaxBytes,delete,recursive: f.Name != "recordings")).ToArray();
        return new(parts.Sum(p => p.Deleted),parts.Sum(p => p.FreedBytes),parts.Sum(p => p.RemainingBytes));
    }

    public static PruneResult PreviewUserFolders() => UserFolders(LoadPolicy(),false,ReplayIO.Directory);

    public static PruneResult PruneUserFolders(int keepReplays = 0, int keepSidecars = 0)
    {
        var policy = LoadPolicy();
        if (keepReplays > 0) policy = policy with { KeepReplays = keepReplays };
        if (keepSidecars > 0) policy = policy with { KeepSidecars = keepSidecars };
        return UserFolders(policy,true,ReplayIO.Directory);
    }

    public static (int Files,long Bytes) Usage(string directory) => Usage(directory,true);

    private static (int Files,long Bytes) Usage(string directory, bool recursive)
    {
        var files = Inventory(directory,recursive);
        return (files.Length,files.Sum(f => f.Length));
    }

    public static object FolderUsage(string directory) => FolderUsage(directory,true);

    private static object FolderUsage(string directory, bool recursive)
    {
        var (files,bytes) = Usage(directory,recursive);
        return new { files,bytes };
    }

    public static int Override(string key, int fallback)
    {
        using var config = new ConfigFile();
        if (config.Load(PolicyPath) != Error.Ok) return fallback;
        return Math.Max(1,config.GetValue("storage",key,fallback).AsInt32());
    }

    public static string UsageLine()
    {
        var parts = Folders(ReplayIO.Directory).Select(f => {
            var (count,bytes) = Usage(f.Path,f.Name != "recordings");
            return GameText.F("{0} {1} ({2:F1} MB)",GameText.T(f.Name),count,bytes / (double)MiB);
        });
        var plan = PreviewUserFolders();
        string preview = plan.Deleted == 0 ? GameText.T("next cleanup removes nothing") :
            GameText.F("next cleanup removes {0} file(s), freeing {1:F1} MB",plan.Deleted,plan.FreedBytes / (double)MiB);
        return string.Join(" / ",parts.Append(Describe(LoadPolicy())).Append(preview));
    }

    public static string Describe(PruneResult result) => result.Deleted == 0
        ? GameText.F("nothing to prune ({0:F1} MB kept)",result.RemainingBytes / (double)MiB)
        : GameText.F("pruned {0} file(s), freed {1:F1} MB, {2:F1} MB kept",result.Deleted,result.FreedBytes / (double)MiB,result.RemainingBytes / (double)MiB);

    public static int RunStorage(Action<string> report, Action<string> fail)
    {
        try
        {
            var policy = LoadPolicy();
            var preview = PreviewUserFolders();
            report("REPLAY_STORAGE " + UsageLine());
            report("REPLAY_STORAGE_POLICY " + Describe(policy));
            report("REPLAY_STORAGE_JSON " + JsonSerializer.Serialize(new {
                keepReplays = policy.KeepReplays, keepSidecars = policy.KeepSidecars, keepBenchmark = policy.KeepBenchmark,
                maxMegabytes = policy.MaxBytes / MiB, recordings = FolderUsage(ReplayIO.Directory,false), diagnostics = FolderUsage(ReplayDiagnostics.Directory),
                diffs = FolderUsage(ReplayDiffIO.Directory), comparisons = FolderUsage(ReplayComparisonIO.Directory),
                nextCleanupFiles = preview.Deleted, nextCleanupBytes = preview.FreedBytes
            }));
            return 0;
        }
        catch (Exception error) { fail("REPLAY_STORAGE_FAILED " + error.Message); return 1; }
    }

    public static int Run(Action<string> report, Action<string> fail)
    {
        try
        {
            const string prefix = "--prune-recordings=";
            var args = OS.GetCmdlineUserArgs().First(a => a.StartsWith(prefix,StringComparison.Ordinal))[prefix.Length..].Split(',');
            var policy = LoadPolicy();
            int keep = args.Length > 1 && int.TryParse(args[1],out int n) ? n : policy.KeepReplays;
            long bytes = args.Length > 2 && int.TryParse(args[2],out int mb) ? mb * MiB : policy.MaxBytes;
            report("PRUNE_OK " + Describe(Prune(args[0],keep,bytes)));
            return 0;
        }
        catch (Exception error) { fail("PRUNE_FAILED " + error.Message); return 1; }
    }
}
