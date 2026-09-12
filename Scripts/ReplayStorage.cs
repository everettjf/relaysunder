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
    public static PruneResult PruneUserFolders(int keepReplays=50,int keepSidecars=20)
    {
        var replays=Prune(ReplayIO.Directory,keepReplays);
        var diagnostics=Prune(ReplayDiagnostics.Directory,keepSidecars);
        var diffs=Prune(ReplayDiffIO.Directory,keepSidecars);
        var comparisons=Prune(ReplayComparisonIO.Directory,keepSidecars);
        return new PruneResult(replays.Deleted+diagnostics.Deleted+diffs.Deleted+comparisons.Deleted,
            replays.FreedBytes+diagnostics.FreedBytes+diffs.FreedBytes+comparisons.FreedBytes,
            replays.RemainingBytes+diagnostics.RemainingBytes+diffs.RemainingBytes+comparisons.RemainingBytes);
    }
    public static string Describe(PruneResult result)
        =>result.Deleted==0?$"nothing to prune ({result.RemainingBytes/1048576.0:F1} MB kept)"
        :$"pruned {result.Deleted} file(s), freed {result.FreedBytes/1048576.0:F1} MB, {result.RemainingBytes/1048576.0:F1} MB kept";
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
