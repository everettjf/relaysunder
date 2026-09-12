// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
using System;
using System.Linq;
using Godot;
namespace SignalFront;
// The replay file: a recording written to disk must load back, rebuild the same world and reproduce every
// hash sample, including a recording that starts from a save rather than from a fresh match.
public static class ReplayFileTests
{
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
        try{System.IO.File.Delete(path);}catch(Exception){}
    }
}
