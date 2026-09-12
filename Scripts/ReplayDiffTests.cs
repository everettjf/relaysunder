// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace SignalFront;
// Tick-level comparison of two recordings, and the pruning that keeps their directories bounded.
public static class ReplayDiffTests
{
    private static ReplayLog Log(params (int Tick,ulong Hash)[] samples)
        =>new ReplayLog{MapIndex=0,PlayerFaction=(int)Faction.Bastion,EnemyFaction=(int)Faction.Veil,
            Entries=new List<ReplayEntry>{new(30,1,"move",-1,2,2,"fixture",false),new(90,1,"hold",-1,2,2,"fixture",false),new(150,1,"move",-1,3,3,"fixture",false)},
            Hashes=samples.ToList()};
    public static void Run(Action<bool,string> check)
    {
        var first=Log((30,1),(60,2),(90,3),(120,4));
        var same=Log((30,1),(60,2),(90,3),(120,4));
        var later=Log((30,1),(60,2),(90,9),(120,4));
        var identical=ReplayDiff.Build(first,same);
        check(identical.FirstDifferentTick<0&&identical.Identical&&identical.IdenticalSamples==4,
            "replay diff: identical recordings report every sample identical ("+identical.Summary()+")");
        var difference=ReplayDiff.Build(first,later);
        check(difference.FirstDifferentTick==90&&difference.IdenticalSamples==2&&difference.HashA=="0000000000000003"&&difference.HashB=="0000000000000009",
            "replay diff: the first differing sample is named with both hashes ("+difference.Summary()+")");
        check(difference.OrdersA.Count>0&&difference.OrdersA.Any(line=>line.Contains("before"))&&difference.OrdersA.Any(line=>line.Contains("after")),
            "replay diff: the divergent moment is shown with the orders around it on both sides");
        var shorter=Log((30,1),(60,2));
        var lengthDifference=ReplayDiff.Build(first,shorter);
        check(lengthDifference.LengthDiffer,"replay diff: recordings of different lengths are reported as such");
        string report=ReplayDiffIO.Write(difference);
        var reloaded=ReplayDiffIO.Load(report);
        check(reloaded.FirstDifferentTick==difference.FirstDifferentTick&&reloaded.Summary()==difference.Summary(),
            "replay diff: the report is written and read back with the same first difference");
        try{File.Delete(report);}catch(Exception){}

        // Pruning keeps the newest files and can stay under a size budget.
        string directory=Path.Combine(ProjectSettings.GlobalizePath("user://"),"prune-fixture");
        Directory.CreateDirectory(directory);
        for(int index=0;index<6;index++)
        {
            string path=Path.Combine(directory,$"file-{index}.json");
            File.WriteAllText(path,new string('x',1000+index));
            File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddMinutes(-index));
        }
        var kept=ReplayStorage.Prune(directory,keepNewest:3);
        check(kept.Deleted==3&&Directory.GetFiles(directory).Length==3&&kept.FreedBytes>0,
            $"replay storage: pruning keeps the newest files and reports what it freed ({ReplayStorage.Describe(kept)})");
        var budget=ReplayStorage.Prune(directory,maxBytes:1500);
        check(budget.Deleted>0&&budget.RemainingBytes<=1500,
            $"replay storage: pruning respects a size budget ({ReplayStorage.Describe(budget)})");
        foreach(var path in Directory.GetFiles(directory))try{File.Delete(path);}catch(Exception){}
        try{Directory.Delete(directory);}catch(Exception){}
    }
}
