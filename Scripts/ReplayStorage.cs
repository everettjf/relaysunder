// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
using Godot;
using System;
using System.IO;
using System.Linq;
namespace SignalFront;
// Repeated benchmark runs and long sessions produce a lot of recordings, diagnostics and comparison reports.
// Pruning is always explicit (a command line flag, the replay list's cleanup button, or the benchmark's own
// output directory): nothing deletes a player's recordings behind their back.
public static class ReplayStorage
{
    public readonly record struct PruneResult(int Deleted,long FreedBytes,long RemainingBytes);
    // Keeps the newest `keepNewest` files and the newest files within `maxBytes`, deleting the oldest first.
    public static PruneResult Prune(string directory,int keepNewest=0,long maxBytes=0)
    {
        if(!Directory.Exists(directory))return new PruneResult(0,0,0);
        var files=new DirectoryInfo(directory).GetFiles("*",SearchOption.AllDirectories)
            .OrderByDescending(file=>file.LastWriteTimeUtc).ToArray();
        long total=files.Sum(file=>file.Length);
        int deleted=0;long freed=0;
        for(int index=0;index<files.Length;index++)
        {
            bool overCount=keepNewest>0&&index>=keepNewest;
            bool overSize=maxBytes>0&&total>maxBytes;
            if(!overCount&&!overSize)continue;
            try
            {
                long length=files[index].Length;
                files[index].Delete();
                deleted++;freed+=length;total-=length;
            }
            catch(IOException){}
        }
        return new PruneResult(deleted,freed,total);
    }
    // The retention policy lives in a small config file so it can be changed without a rebuild; the defaults
    // keep 50 recordings and 20 of each kind of side-car report.
    private const string PolicyPath="user://replay-storage.cfg";
    public readonly record struct Policy(int KeepReplays,int KeepSidecars,long MaxBytes,int KeepBenchmark=200);
    public static Policy LoadPolicy()
    {
        var policy=new Policy(50,20,0,200);
        try
        {
            var config=new ConfigFile();
            if(config.Load(PolicyPath)!=Error.Ok)return policy;
            return new Policy(
                Math.Max(1,config.GetValue("storage","keep_replays",policy.KeepReplays).AsInt32()),
                Math.Max(1,config.GetValue("storage","keep_sidecars",policy.KeepSidecars).AsInt32()),
                Math.Max(0,config.GetValue("storage","max_megabytes",0).AsInt64())*1048576L,
                Math.Max(1,config.GetValue("storage","keep_benchmark",policy.KeepBenchmark).AsInt32()));
        }
        catch(Exception){return policy;}
    }
    public static void SavePolicy(Policy policy)
    {
        var config=new ConfigFile();
        config.SetValue("storage","keep_replays",policy.KeepReplays);
        config.SetValue("storage","keep_sidecars",policy.KeepSidecars);
        config.SetValue("storage","max_megabytes",policy.MaxBytes/1048576L);
        config.SetValue("storage","keep_benchmark",policy.KeepBenchmark);
        config.Save(PolicyPath);
    }
    public static string Describe(Policy policy)
        =>Loc.F("keep {0} recordings, {1} of each report kind and {2} benchmark files",policy.KeepReplays,policy.KeepSidecars,policy.KeepBenchmark)
        +(policy.MaxBytes>0?Loc.F(", at most {0:F0} MB",policy.MaxBytes/1048576.0):Loc.T(", no size limit"));
    // What a cleanup would remove, without removing anything: "clean up" should never be a surprise.
    public static PruneResult Preview(string directory,int keepNewest=0,long maxBytes=0)
    {
        if(!Directory.Exists(directory))return new PruneResult(0,0,0);
        var files=new DirectoryInfo(directory).GetFiles("*",SearchOption.AllDirectories)
            .OrderByDescending(file=>file.LastWriteTimeUtc).ToArray();
        long total=files.Sum(file=>file.Length);
        int deleted=0;long freed=0;
        for(int index=0;index<files.Length;index++)
        {
            bool overCount=keepNewest>0&&index>=keepNewest;
            bool overSize=maxBytes>0&&total>maxBytes;
            if(!overCount&&!overSize)continue;
            deleted++;freed+=files[index].Length;total-=files[index].Length;
        }
        return new PruneResult(deleted,freed,total);
    }
    public static PruneResult PreviewUserFolders()
    {
        var policy=LoadPolicy();
        var replays=Preview(ReplayIO.Directory,policy.KeepReplays,policy.MaxBytes);
        var diagnostics=Preview(ReplayDiagnostics.Directory,Override("diagnostics_keep",policy.KeepSidecars),policy.MaxBytes);
        var diffs=Preview(ReplayDiffIO.Directory,Override("diffs_keep",policy.KeepSidecars),policy.MaxBytes);
        var comparisons=Preview(ReplayComparisonIO.Directory,Override("comparisons_keep",policy.KeepSidecars),policy.MaxBytes);
        return new PruneResult(replays.Deleted+diagnostics.Deleted+diffs.Deleted+comparisons.Deleted,
            replays.FreedBytes+diagnostics.FreedBytes+diffs.FreedBytes+comparisons.FreedBytes,
            replays.RemainingBytes+diagnostics.RemainingBytes+diffs.RemainingBytes+comparisons.RemainingBytes);
    }
    // Where the space went, for the replay list and for `--replay-storage`.
    public static (int Files,long Bytes) Usage(string directory)
    {
        if(!Directory.Exists(directory))return (0,0);
        var files=new DirectoryInfo(directory).GetFiles("*",SearchOption.AllDirectories);
        return (files.Length,files.Sum(file=>file.Length));
    }
    // A per-folder override in the same config file; missing values fall back to the shared side-car count.
    public static int Override(string key,int fallback)
    {
        try
        {
            var config=new ConfigFile();
            if(config.Load(PolicyPath)!=Error.Ok)return fallback;
            return Math.Max(1,config.GetValue("storage",key,fallback).AsInt32());
        }
        catch(Exception){return fallback;}
    }
    public static string UsageLine()
    {
        var policy=LoadPolicy();
        string Part(string label,string directory)
        {
            var (files,bytes)=Usage(directory);
            return Loc.F("{0} {1} ({2:F1} MB)",Loc.T(label),files,bytes/1048576.0);
        }
        var preview=PreviewUserFolders();
        string next=preview.Deleted==0?Loc.T("next cleanup removes nothing"):Loc.F("next cleanup removes {0} file(s), freeing {1:F1} MB",preview.Deleted,preview.FreedBytes/1048576.0);
        return $"{Part("recordings",ReplayIO.Directory)} / {Part("diagnostics",ReplayDiagnostics.Directory)} / {Part("diffs",ReplayDiffIO.Directory)} / {Part("comparisons",ReplayComparisonIO.Directory)} / {Describe(policy)} / {next}";
    }
    public static object FolderUsage(string directory)
    {
        var (files,bytes)=Usage(directory);
        return new{files,bytes};
    }
    public static int RunStorage(Action<string> report,Action<string> fail)
    {
        try
        {
            var policy=LoadPolicy();
            report($"REPLAY_STORAGE {UsageLine()}");
            report($"REPLAY_STORAGE_POLICY {Describe(policy)}");
            var preview=PreviewUserFolders();
            report($"REPLAY_STORAGE_JSON {System.Text.Json.JsonSerializer.Serialize(new{
                keepReplays=policy.KeepReplays,keepSidecars=policy.KeepSidecars,keepBenchmark=policy.KeepBenchmark,maxMegabytes=policy.MaxBytes/1048576L,
                recordings=FolderUsage(ReplayIO.Directory),diagnostics=FolderUsage(ReplayDiagnostics.Directory),
                diffs=FolderUsage(ReplayDiffIO.Directory),comparisons=FolderUsage(ReplayComparisonIO.Directory),
                nextCleanupFiles=preview.Deleted,nextCleanupBytes=preview.FreedBytes})}");
            return 0;
        }
        catch(Exception error){fail("REPLAY_STORAGE_FAILED "+error.Message);return 1;}
    }
    public static PruneResult PruneUserFolders(int keepReplays=0,int keepSidecars=0)
    {
        var policy=LoadPolicy();
        if(keepReplays<=0)keepReplays=policy.KeepReplays;
        if(keepSidecars<=0)keepSidecars=policy.KeepSidecars;
        // The size budget covers the side-car folders too, and each folder's own keep count is configurable.
        var replays=Prune(ReplayIO.Directory,keepReplays,policy.MaxBytes);
        var diagnostics=Prune(ReplayDiagnostics.Directory,Override("diagnostics_keep",keepSidecars),policy.MaxBytes);
        var diffs=Prune(ReplayDiffIO.Directory,Override("diffs_keep",keepSidecars),policy.MaxBytes);
        var comparisons=Prune(ReplayComparisonIO.Directory,Override("comparisons_keep",keepSidecars),policy.MaxBytes);
        return new PruneResult(replays.Deleted+diagnostics.Deleted+diffs.Deleted+comparisons.Deleted,
            replays.FreedBytes+diagnostics.FreedBytes+diffs.FreedBytes+comparisons.FreedBytes,
            replays.RemainingBytes+diagnostics.RemainingBytes+diffs.RemainingBytes+comparisons.RemainingBytes);
    }
    public static string Describe(PruneResult result)
        =>result.Deleted==0?Loc.F("nothing to prune ({0:F1} MB kept)",result.RemainingBytes/1048576.0)
        :Loc.F("pruned {0} file(s), freed {1:F1} MB, {2:F1} MB kept",result.Deleted,result.FreedBytes/1048576.0,result.RemainingBytes/1048576.0);
    // `--prune-recordings=<dir>[,keep[,maxMB]]` for the shell; the benchmark uses the same helper.
    public static int Run(Action<string> report,Action<string> fail)
    {
        var argument=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--prune-recordings=",StringComparison.Ordinal));
        if(argument==null){fail("PRUNE_FAILED pass --prune-recordings=<dir>[,keep[,maxMB]]");return 1;}
        var parts=argument["--prune-recordings=".Length..].Split(',');
        string directory=parts[0];
        int keep=parts.Length>1&&int.TryParse(parts[1],out var parsedKeep)?parsedKeep:50;
        long maxBytes=parts.Length>2&&long.TryParse(parts[2],out var parsedMegabytes)?parsedMegabytes*1048576L:0;
        try
        {
            var result=Prune(directory,keep,maxBytes);
            report($"PRUNE_OK {Describe(result)}");
            return 0;
        }
        catch(Exception error){fail("PRUNE_FAILED "+error.Message);return 1;}
    }
}
