using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
public static class ReplayDiffIO
{
    public static string Directory=>System.IO.Path.Combine(ReplayIO.Directory,"diffs");
    private static readonly JsonSerializerOptions Options=new(){WriteIndented=true,IncludeFields=true,PropertyNameCaseInsensitive=true};
    public static string Write(ReplayDiff diff)
    {
        System.IO.Directory.CreateDirectory(Directory);
        string path=System.IO.Path.Combine(Directory,$"{DateTime.Now:yyyyMMdd-HHmmss}-diff.json");
        for(int suffix=2;File.Exists(path);suffix++)
            path=System.IO.Path.Combine(Directory,$"{DateTime.Now:yyyyMMdd-HHmmss}-diff-{suffix}.json");
        File.WriteAllText(path,JsonSerializer.Serialize(diff,Options));
        return path;
    }
    public static ReplayDiff Load(string path)
        =>JsonSerializer.Deserialize<ReplayDiff>(File.ReadAllText(path),Options)
          ??throw new InvalidDataException("Replay diff file is empty or unreadable.");
    public static int Run(Action<string> report,Action<string> fail)
    {
        var argument=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--replay-diff=",StringComparison.Ordinal));
        if(argument==null){fail("REPLAY_DIFF_FAILED pass --replay-diff=<a>,<b>");return 1;}
        var paths=argument["--replay-diff=".Length..].Split(',');
        if(paths.Length!=2||!File.Exists(paths[0])||!File.Exists(paths[1])){fail($"REPLAY_DIFF_FAILED needs two readable recordings, got '{argument}'");return 1;}
        try
        {
            var diff=ReplayDiff.Build(ReplayIO.Load(paths[0]),ReplayIO.Load(paths[1]),paths[0],paths[1]);
            foreach(var line in diff.OrdersA)report($"REPLAY_DIFF_ORDER A {line}");
            foreach(var line in diff.OrdersB)report($"REPLAY_DIFF_ORDER B {line}");
            string path=ReplayDiffIO.Write(diff);
            report($"REPLAY_DIFF_{(diff.FirstDifferentTick>=0?"DIVERGED":"OK")} {diff.Summary()}");
            report($"REPLAY_DIFF_REPORT path={path}");
            return diff.FirstDifferentTick>=0?2:0;
        }
        catch(Exception error){fail("REPLAY_DIFF_FAILED "+error.Message);return 1;}
    }
}
