// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SkirmishCompareTests.cs — 回归验证：汇总两轮脚本对战的胜负、时间和录制差异。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
namespace SignalFront;
// The benchmark comparison is a pure function of two logs, so its classification is pinned with a fixture
// that contains one row of every kind: unchanged, timeline moved, outcome changed and missing.
public static class SkirmishCompareTests
{
    /// <summary>回归验证：汇总两轮脚本对战的胜负、时间和录制差异；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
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
        // With per-match recordings supplied, a row also reports how many orders the match held and its
        // action mix, which is the point of recording the benchmark.
        string recordingsOld=Path.Combine(directory,"compare-replays-old");
        string recordingsNew=Path.Combine(directory,"compare-replays-new");
        Directory.CreateDirectory(recordingsOld);Directory.CreateDirectory(recordingsNew);
        void WriteRecording(string directory,string map,string faction,int moves,int builds)
        {
            var entries=new System.Collections.Generic.List<ReplayEntry>();
            for(int step=0;step<moves;step++)entries.Add(new ReplayEntry(step*30,1,"move",-1,1,1,"fixture",false));
            for(int step=0;step<builds;step++)entries.Add(new ReplayEntry(600+step*30,0,"build:1",0,2,2,"Build",false));
            var log=new ReplayLog{MapIndex=0,PlayerFaction=(int)Faction.Bastion,EnemyFaction=(int)Faction.Veil,Entries=entries,
                Hashes=new System.Collections.Generic.List<(int Tick,ulong Hash)>{(900,0x1234)}};
            ReplayIO.Save(log,Path.Combine(directory,$"{map.Replace(' ','-')}-{faction}-Standard.json"));
        }
        WriteRecording(recordingsOld,"Ashen Crossing","Bastion",3,1);
        WriteRecording(recordingsNew,"Ashen Crossing","Bastion",5,2);
        WriteRecording(recordingsOld,"Split Basin","Bastion",4,0);
        WriteRecording(recordingsNew,"Split Basin","Bastion",4,0);
        var withRecordings=SkirmishCompare.Build(oldPath,newPath,recordingsOld,recordingsNew);
        var ashen=withRecordings.Rows.Single(row=>row.Map=="Ashen Crossing");
        var split=withRecordings.Rows.Single(row=>row.Map=="Split Basin");
        check(ashen.InputsOld==4&&ashen.InputsNew==7&&ashen.ActionsOld.Contains("move:3")&&ashen.ActionsNew.Contains("build:2"),
            $"skirmish compare: per-match recordings add order counts and action mixes ({ashen.InputsOld}->{ashen.InputsNew})");
        check(withRecordings.OrderCountsChanged==1&&split.InputsOld==split.InputsNew,
            "skirmish compare: only matches whose order count actually changed are counted");
        foreach(var path in new[]{oldPath,newPath,report})try{File.Delete(path);}catch(Exception){}
        foreach(var directory2 in new[]{recordingsOld,recordingsNew})try{Directory.Delete(directory2,true);}catch(Exception){}
    }
}
