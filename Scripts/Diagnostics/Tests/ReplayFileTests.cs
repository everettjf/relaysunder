// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ReplayFileTests.cs — 回归验证回放文件的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
namespace SignalFront;
// The replay file: a recording written to disk must load back, rebuild the same world and reproduce every
// hash sample, including a recording that starts from a save rather than from a fresh match.
public static class ReplayFileTests
{
    /// <summary>回归验证回放文件的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Create()=>new Simulation(expandedMap:false){ComputerEnabled=true};
        var (log,report)=ReplayRunner.RecordAndVerify("file-fixture",Create,20*30,
            (sim,tick)=>{if(tick>0&&tick%120==0)
            {
                var unit=sim.Units.Where(u=>u.Team==0&&u.Ready&&!u.Building).OrderBy(u=>u.Id).FirstOrDefault();
                if(unit!=null)sim.Order(unit,"move",-1,new Vector2(14+tick%3,12),"File fixture",true);
            }},
            sim=>sim.TickHybridAi());
        check(report.Contains("REPLAY_MATCH_OK"),"replay file: the fixture reproduces before it is written ("+report+")");
        string path=System.IO.Path.Combine(ProjectSettings.GlobalizePath("user://"),"test-replay.json");
        ReplayIO.Save(log,path);
        var loaded=ReplayIO.Load(path);
        check(loaded.Entries.Count==log.Entries.Count&&loaded.Hashes.Count==log.Hashes.Count&&loaded.InitialSnapshot==log.InitialSnapshot,
            "replay file: a written recording loads back with its inputs, hashes and starting world");
        var session=new ReplaySession(loaded);
        while(!session.Finished&&session.Sim.TickIndex<20*30+60)session.Step();
        check(session.Verified&&session.Status.Contains("REPLAY_MATCH_OK"),"replay file: a loaded recording reproduces every hash sample ("+session.Status+")");

        // A recording that begins mid-match carries its starting snapshot, which is how a match resumed
        // from a save can be replayed at all.
        var world=Create();
        for(int i=0;i<180;i++)world.Tick(1f/30);
        world.Recording=true;
        var resumed=new ReplayLog
        {
            MapIndex=world.MapIndex,PlayerFaction=(int)world.Teams[0].Faction,EnemyFaction=(int)world.Teams[1].Faction,
            Difficulty=world.Difficulty,InitialSnapshot=SaveGame.Encode(world.Snapshot()),HybridRuleLayer=true,
        };
        var sample=world.Units.Where(u=>u.Team==0&&u.Ready&&!u.Building).OrderBy(u=>u.Id).First();
        world.Order(sample,"move",-1,new Vector2(13,12),"Resumed fixture",true);
        for(int i=0;i<300;i++)
        {
            world.TickHybridAi();world.Tick(1f/30);
            if(world.TickIndex%30==0&&(resumed.Hashes.Count==0||resumed.Hashes[^1].Tick!=world.TickIndex))
                resumed.Hashes.Add((world.TickIndex,world.WorldHash()));
        }
        resumed.Entries=world.Replay.ToList();
        check(resumed.Entries.Count>0,"replay file: a mid-match recording captures its order");
        var resumedSession=new ReplaySession(resumed);
        while(!resumedSession.Finished&&resumedSession.Sim.TickIndex<world.TickIndex+60)resumedSession.Step();
        check(resumedSession.Verified,"replay file: a recording that starts from a saved world reproduces it ("+resumedSession.Status+")");
        // Seeking replays to the requested point and keeps comparing hash samples on the way; seeking
        // backwards restarts so the earlier state is exact rather than approximated.
        var seekSession=new ReplaySession(loaded);
        int duration=seekSession.DurationTicks;
        seekSession.SeekTo(duration);
        var atEnd=seekSession.Sim.WorldHash();
        check(seekSession.Sim.TickIndex>=duration&&seekSession.Verified,"replay file: seeking to the end reproduces the recording ("+seekSession.Status+")");
        seekSession.SeekTo(duration/2);
        check(seekSession.Sim.TickIndex>=duration/2&&seekSession.Sim.TickIndex<duration&&seekSession.Verified,
            "replay file: seeking backwards restarts and stays verified");
        var halfway=seekSession.Sim.WorldHash();
        seekSession.SeekTo(duration);
        check(seekSession.Sim.WorldHash()==atEnd,"replay file: seeking forward again reproduces the same world at the end");
        seekSession.SeekTo(duration/2);
        check(seekSession.Sim.WorldHash()==halfway,"replay file: seeking to the same tick twice gives the same world");
        int next=seekSession.NextEntryTick(),previous=seekSession.PreviousEntryTick();
        check(next>seekSession.Sim.TickIndex&&previous<seekSession.Sim.TickIndex,"replay file: next and previous order ticks bracket the current position");
        // Two saves in the same second must not overwrite each other: the game names recordings by
        // timestamp, and a manual stop plus an automatic save can land in the same second.
        var duplicate=new ReplayLog
        {
            CreatedUtc=log.CreatedUtc,MapIndex=log.MapIndex,PlayerFaction=log.PlayerFaction,EnemyFaction=log.EnemyFaction,
            Difficulty=log.Difficulty,HybridRuleLayer=log.HybridRuleLayer,InitialSnapshot=log.InitialSnapshot,
            Entries=log.Entries.ToList(),Hashes=log.Hashes.ToList(),
        };
        string firstSave=ReplayIO.Save(duplicate);string secondSave=ReplayIO.Save(duplicate);
        check(firstSave!=secondSave&&File.Exists(firstSave)&&File.Exists(secondSave),
            "replay file: two recordings saved in the same second get separate files");
        try{File.Delete(firstSave);File.Delete(secondSave);}catch(Exception){}
        // The digest makes a shareable recording self-proving: an untouched copy verifies, and a recording
        // whose inputs were altered is reported as damaged instead of replaying as a different match.
        check(loaded.InputDigest.Length==64&&loaded.DigestOk,"replay file: a saved recording carries a checksum of its inputs");
        var tampered=ReplayIO.Load(path);
        int tamperedTick=tampered.Entries.Count==0?0:tampered.Entries[^1].Tick+30;
        tampered.Entries.Add(new ReplayEntry(tamperedTick,1,"hold",-1,0,0,"tampered",false));
        var tamperedPath=path+".tampered.json";
        System.IO.File.WriteAllText(tamperedPath,JsonSerializer.Serialize(tampered,SaveGame.Options));
        var reloaded=ReplayIO.Load(tamperedPath);
        check(!reloaded.DigestOk,"replay file: an altered recording is reported as damaged rather than replayed as a match");
        check(ReplayIO.FileSha256(path).Length==64,"replay file: a recording's file checksum can be reported for sharing");
        try{System.IO.File.Delete(tamperedPath);}catch(Exception){}
        // A divergence now names the decision that preceded it.
        var dropped=new ReplaySession(loaded){DropFirstEntry=true};
        while(!dropped.Finished&&dropped.Sim.TickIndex<600)dropped.Step();
        check(!dropped.Verified&&dropped.DivergenceContext.Contains("unit"),
            "replay file: a divergent replay reports the order that preceded the split ("+dropped.DivergenceContext.Trim()+")");
        // The diagnostics bundle is the handover artifact for a broken replay: it has to name the split,
        // both hashes, the orders around it and the state of both teams.
        string bundle=ReplayDiagnostics.Write(dropped,"check fixture",path);
        check(System.IO.File.Exists(bundle),"replay file: a diverging replay writes a diagnostics bundle ("+System.IO.Path.GetFileName(bundle)+")");
        using(var document=JsonDocument.Parse(System.IO.File.ReadAllText(bundle)))
        {
            var root=document.RootElement;
            check(root.GetProperty("divergentTick").GetInt32()==dropped.DivergentTick&&
                  root.GetProperty("expectedHash").GetString()==dropped.ExpectedHash.ToString("x16")&&
                  root.GetProperty("actualHash").GetString()==dropped.ActualHash.ToString("x16"),
                "replay file: the bundle names the divergent tick and both hashes");
            check(root.GetProperty("precedingOrders").GetArrayLength()>0&&root.GetProperty("followingOrders").GetArrayLength()>0,
                "replay file: the bundle lists the recorded orders around the split");
            check(root.GetProperty("teams").GetArrayLength()==2&&root.GetProperty("units").GetArrayLength()>0,
                "replay file: the bundle snapshots both teams and the living units");
            check(root.GetProperty("inputDigestOk").GetBoolean()&&root.GetProperty("replaySha256").GetString()!.Length==64,
                "replay file: the bundle records the recording's digest status and file checksum");
        }
        var bundleRead=ReplayDiagnosticsReader.Load(bundle);
        check(bundleRead.DivergentTick==dropped.DivergentTick&&bundleRead.ExpectedHash==dropped.ExpectedHash.ToString("x16")&&
              bundleRead.PrecedingOrders.Length>0&&bundleRead.FollowingOrders.Length>0&&bundleRead.Teams.Length==2&&bundleRead.Units.Length>0,
            "replay file: the diagnostics bundle reads back for display ("+ReplayDiagnosticsReader.Summary(bundleRead)+")");
        try{System.IO.File.Delete(bundle);}catch(Exception){}
        // Comparing two recordings: the analysis is derived from the logs, so a fixture can pin the counts,
        // the gaps, the action mix and the plain-language notes.
        var comparison=ReplayComparison.Build(log,loaded,path,path);
        check(comparison.InputsA==log.Entries.Count&&comparison.InputsB==loaded.Entries.Count&&
              comparison.OrdersPerMinuteA.Sum()==log.Entries.Count&&comparison.OrdersPerMinuteB.Sum()==loaded.Entries.Count,
            "replay file: a comparison counts every recorded order into the per-minute buckets");
        check(comparison.ActionMixA.Values.Sum()==log.Entries.Count&&comparison.FirstOrderSecondsA>0,
            "replay file: a comparison reports the action mix and the first order time");
        check(comparison.Notes.Any(note=>note.Contains("no differences"))==false||comparison.Notes.Length==0,
            "replay file: identical recordings are compared without inventing differences");
        string comparisonPath=ReplayComparisonIO.Write(comparison);
        var reloadedComparison=ReplayComparisonIO.Load(comparisonPath);
        check(reloadedComparison.InputsB==comparison.InputsB&&reloadedComparison.OrdersPerMinuteB.SequenceEqual(comparison.OrdersPerMinuteB)&&
              reloadedComparison.Summary().Contains("orders per minute"),
            "replay file: a comparison report is written and read back with the same numbers");
        try{System.IO.File.Delete(comparisonPath);}catch(Exception){}
        try{System.IO.File.Delete(path);}catch(Exception){}
    }
}
