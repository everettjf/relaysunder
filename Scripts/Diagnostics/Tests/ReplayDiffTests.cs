// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayDiffTests.cs — 回归验证：按哈希采样和输入窗口定位两份录制的首个差异。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Log、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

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
    /// <summary>回归验证：按哈希采样和输入窗口定位两份录制的首个差异；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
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
        // A preview reports what a cleanup would remove and removes nothing.
        var preview=ReplayStorage.Preview(directory,keepNewest:2);
        check(preview.Deleted>0&&preview.FreedBytes>0&&Directory.GetFiles(directory).Length>2,
            $"replay storage: a preview reports what a cleanup would remove without deleting ({ReplayStorage.Describe(preview)})");
        var budgetPreview=ReplayStorage.Preview(directory,maxBytes:1500);
        var budget=ReplayStorage.Prune(directory,maxBytes:1500);
        check(budgetPreview==budget,
            "replay storage: a size-budget preview agrees with the completed cleanup");
        check(budget.Deleted>0&&budget.RemainingBytes<=1500,
            $"replay storage: pruning respects a size budget ({ReplayStorage.Describe(budget)})");
        // The retention policy is read from a config file, so it can be changed without a rebuild.
        var previous=ReplayStorage.LoadPolicy();
        ReplayStorage.SavePolicy(new ReplayStorage.Policy(7,3,64*1048576L,9));
        var loaded=ReplayStorage.LoadPolicy();
        check(loaded.KeepReplays==7&&loaded.KeepSidecars==3&&loaded.MaxBytes==64*1048576L&&loaded.KeepBenchmark==9,
            "replay storage: the retention policy round-trips through its config file ("+ReplayStorage.Describe(loaded)+")");
        ReplayStorage.SavePolicy(previous);
        check(ReplayStorage.LoadPolicy().KeepReplays==previous.KeepReplays,
            "replay storage: restoring the policy writes it back unchanged");
        var (usageFiles,usageBytes)=ReplayStorage.Usage(directory);
        check(usageFiles>0&&usageBytes>0,"replay storage: usage reports the file count and size of a folder");
        foreach(var path in Directory.GetFiles(directory))try{File.Delete(path);}catch(Exception){}
        try{Directory.Delete(directory);}catch(Exception){}
    }
}
