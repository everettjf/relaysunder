// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
using Godot;
using System;
using System.IO;
using System.Linq;
namespace SignalFront;
// The benchmark comparison is a pure function of two logs, so its classification is pinned with a fixture
// that contains one row of every kind: unchanged, timeline moved, outcome changed and missing.
public static class SkirmishCompareTests
{
    public static void Run(Action<bool,string> check)
    {
        string directory=ProjectSettings.GlobalizePath("user://");
        string oldPath=Path.Combine(directory,"compare-old.log");
        string newPath=Path.Combine(directory,"compare-new.log");
        File.WriteAllLines(oldPath,new[]
        {
            "{\"type\":\"result\",\"difficulty\":\"Standard\",\"map\":\"Ashen Crossing\",\"faction\":\"Bastion\",\"seconds\":100,\"winner\":1}",
            "{\"type\":\"result\",\"difficulty\":\"Standard\",\"map\":\"Split Basin\",\"faction\":\"Bastion\",\"seconds\":200,\"winner\":1}",
            "{\"type\":\"result\",\"difficulty\":\"Standard\",\"map\":\"Tidal Reach\",\"faction\":\"Veil\",\"seconds\":300,\"winner\":0}",
            "{\"type\":\"result\",\"difficulty\":\"Standard\",\"map\":\"Frontier Expanse\",\"faction\":\"Veil\",\"seconds\":400,\"winner\":0}",
            "SKIRMISH_BENCHMARK_COMPLETE: ignored",
        });
        File.WriteAllLines(newPath,new[]
        {
            "{\"type\":\"result\",\"difficulty\":\"Standard\",\"map\":\"Ashen Crossing\",\"faction\":\"Bastion\",\"seconds\":100,\"winner\":1}",
            "{\"type\":\"result\",\"difficulty\":\"Standard\",\"map\":\"Split Basin\",\"faction\":\"Bastion\",\"seconds\":250,\"winner\":1}",
            "{\"type\":\"result\",\"difficulty\":\"Standard\",\"map\":\"Tidal Reach\",\"faction\":\"Veil\",\"seconds\":300,\"winner\":1}",
            "{\"type\":\"result\",\"difficulty\":\"Standard\",\"map\":\"Glacier Strait\",\"faction\":\"Veil\",\"seconds\":500,\"winner\":1}",
        });
        var comparison=SkirmishCompare.Build(oldPath,newPath);
        check(comparison.Compared==3&&comparison.Same==1&&comparison.TimelineMoved==1&&comparison.OutcomeChanged==1,
            $"skirmish compare: rows are classified as same/timeline/outcome ({comparison.Summary()})");
        check(comparison.MissingOld==1&&comparison.MissingNew==1,
            "skirmish compare: a match present in only one log is reported as missing rather than as a change");
        check(Math.Abs(comparison.LargestShiftSeconds-50)<0.01&&comparison.LargestShiftMatch.Contains("Split Basin"),
            "skirmish compare: the largest timeline shift is reported with its match");
        string report=Path.Combine(directory,"compare-report.json");
        SkirmishCompare.Write(comparison,report);
        var reloaded=SkirmishCompare.Load(report);
        check(reloaded.Compared==comparison.Compared&&reloaded.TimelineMoved==comparison.TimelineMoved&&
              reloaded.Rows.Count==comparison.Rows.Count&&reloaded.Summary()==comparison.Summary(),
            "skirmish compare: the report is written and read back with the same classification");
        foreach(var path in new[]{oldPath,newPath,report})try{File.Delete(path);}catch(Exception){}
    }
}
