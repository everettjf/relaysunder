// ParticipantReplayTests.cs — 回归验证多参与者回放的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.IO;
using System.Linq;

namespace SignalFront;
/// <summary>回归验证多参与者回放的正常路径与边界条件。</summary>
public static class ParticipantReplayTests
{
    /// <summary>回归验证多参与者回放的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        foreach(int count in new[]{3,6})
        {
            var config=new MatchParticipants(MatchParticipants.FreeForAll(count,false).Players.Select(p=>p with
                {RuleSet=(RuleSet)(p.Id%4),Model=new(){ProfileId="offline-recorded-model",Roles=ModelRole.Strategy|ModelRole.Tactics}}));
            Simulation Create()=>new(participants:config);
            var (log,report)=ReplayRunner.RecordAndVerify("participants-"+count,Create,1800,(world,tick)=>
            {
                if(tick==150)
                {
                    var human=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
                    world.Order(human,"hold",-1,human.Position,"Manual hold",true);
                }
                if(tick==300)world.ReturnToAutonomy(world.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry),"Release manual control");
                if(tick==0||tick==600)
                {
                    int owner=tick==0?1:2;
                    if(!world.ApplyStrategy(owner,(owner+1)%count,"siege",false))throw new Exception("Strategy fixture rejected");
                    var unit=world.Units.First(u=>u.Team==owner&&u.Kind==Kind.Infantry&&u.Ready);
                    if(!world.Apply(unit.Id,unit.Revision,"hold",-1,"Recorded model hold",true))throw new Exception("Tactical fixture rejected");
                }
                if(tick==900){using var runtime=new ParticipantModelRuntime(world,Array.Empty<IParticipantModel>());runtime.Disable(1);}
            },world=>world.TickHybridAi());
            check(log.Version==2&&log.Entries.Any(e=>e.ModelOrder)&&log.Entries.Any(e=>e.Strategy!=null)&&log.Entries.Any(e=>e.Usage?.Disabled==true),
                count+"-owner replay records strategy, model commands and model disable with origins");
            check(report.Contains("REPLAY_MATCH_OK"),count+"-owner mixed-rule replay reproduces recorded model decisions: "+report);
            var session=new ReplaySession(log);session.Step(1801);
            check(session.Finished&&session.Verified&&session.Sim.ModelUsage[1].Disabled&&session.Sim.Applied==2,
                count+"-owner replay preserves disabled model and accepted decision count without any providers");
            session.SeekTo(300);session.SeekTo(1800);session.Step();
            check(session.Finished&&session.Verified,count+"-owner replay seek restores and verifies the complete timeline");
            string path=Path.Combine(Path.GetTempPath(),"ra7-participant-replay-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                ReplayIO.Save(log,path);var loaded=ReplayIO.Load(path);
                check(loaded.DigestOk&&loaded.Version==2&&loaded.Entries.Any(e=>e.Strategy!=null),count+"-owner replay file retains decisions and verifies its digest");
                string digest=ReplayIO.ComputeDigest(loaded);int index=loaded.Entries.FindIndex(e=>e.Strategy!=null);
                var entry=loaded.Entries[index];loaded.Entries[index]=entry with{Strategy=entry.Strategy! with{Production="armor"}};
                check(ReplayIO.ComputeDigest(loaded)!=digest,"participant replay digest covers model strategy content");
                loaded.RulesVersion++;
                bool rejected=false;try{_=new ReplaySession(loaded);}catch(InvalidDataException){rejected=true;}
                check(rejected,"participant replay rejects unsupported rule versions before playback");
            }
            finally{File.Delete(path);}
            var broken=new ReplaySession(log){DropFirstEntry=true};broken.Step(1801);
            check(!broken.Verified&&broken.DivergentTick==0,"participant replay detects omitted opening strategy at the first boundary");
        }
        var ending=new Simulation(participants:MatchParticipants.FreeForAll(3,false)){ComputerEnabled=false};
        var terminal=new ReplayLog{Version=2,InitialSnapshot=SaveGame.Encode(ending.Snapshot()),HybridRuleLayer=false};
        terminal.Hashes.Add((0,ending.WorldHash()));ending.Recording=true;
        for(int i=0;i<20;i++)ending.Tick(1f/30);
        ending.Surrender(1);ending.Surrender(2);
        terminal.Entries=ending.Replay.ToList();terminal.FinalTicks=ending.TickIndex;terminal.MatchFinished=true;terminal.Winner=ending.Winner;
        terminal.Hashes.Add((ending.TickIndex,ending.WorldHash()));
        var finalSession=new ReplaySession(terminal);finalSession.SeekTo(terminal.FinalTicks);
        check(finalSession.Finished&&finalSession.Verified&&finalSession.Sim.Finished&&finalSession.Sim.Winner==0,
            "participant replay applies final-tick surrenders and verifies a finished match without advancing a frozen world");
        check(ReplayComparison.Outcome(terminal).StartsWith("alliance 1 won"),"participant replay outcome reports the winning alliance");
        Simulation SettingsWorld()
        {
            var world=new Simulation(participants:MatchParticipants.FreeForAll(3,true)){ComputerEnabled=false};
            world.Teams[0].Credits=5000;var home=world.Base(0);home.Hp-=20;
            world.Spawn(0,Kind.PowerPlant,home.Position+new Godot.Vector2(3,0));
            var barracks=world.Spawn(0,Kind.Barracks,home.Position+new Godot.Vector2(0,3));
            var building=world.Spawn(0,Kind.Refinery,home.Position+new Godot.Vector2(-3,0));building.Construction=20;
            if(!world.Enqueue(0,Kind.Infantry,barracks.Id,out _))throw new Exception("Cannot seed production cancellation fixture");
            return world;
        }
        var (settings,settingsReport)=ReplayRunner.RecordAndVerify("participant-player-settings",SettingsWorld,120,(world,tick)=>
        {
            if(tick!=0)return;
            var soldier=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
            world.SetPlayerAiLevel(soldier,0);world.SetPlayerRetreatPolicy(soldier,RetreatPolicy.Cautious);
            world.SetPlayerRepair(world.Base(0),true);
            var barracks=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Barracks);
            if(!world.SetPlayerRally(barracks,world.Base(0).Position+new Godot.Vector2(-1,5),out _))throw new Exception("Rally fixture rejected");
            if(!world.CancelPlayerProduction(barracks)||!world.CancelPlayerBuilding(world.Units.First(u=>u.Team==0&&u.Kind==Kind.Refinery),out _)||
                !world.SellPlayerBuilding(world.Units.First(u=>u.Team==0&&u.Kind==Kind.PowerPlant),out _))throw new Exception("Building control fixture rejected");
        },world=>world.TickHybridAi());
        check(settingsReport.Contains("REPLAY_MATCH_OK")&&settings.Entries.Count==7,"player AI, retreat, repair, rally, cancellation and sale replay exactly: "+settingsReport);
        var settingsReplay=new ReplaySession(settings);settingsReplay.Step(121);
        var restoredSoldier=settingsReplay.Sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
        check(restoredSoldier.AiLevel==0&&restoredSoldier.RetreatPolicy==RetreatPolicy.Cautious&&settingsReplay.Sim.Base(0).RepairEnabled,
            "player settings retain their values after participant replay");
        var guardWorld=SettingsWorld();
        var guardLog=new ReplayLog{Version=2,InitialSnapshot=SaveGame.Encode(guardWorld.Snapshot())};
        var guardReplayWorld=ReplayRunner.CreateWorld(guardLog);
        guardWorld.Recording=true;
        var guardUnit=guardWorld.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
        guardWorld.GuardPlayerUnit(guardUnit);
        foreach(var entry in guardWorld.Replay)ReplayRunner.ApplyEntry(guardReplayWorld,entry);
        check(guardWorld.Replay.Count==2&&guardReplayWorld.Get(guardUnit.Id)!.LockUntil==0&&
            guardReplayWorld.WorldHash()==guardWorld.WorldHash(),"participant guard replay preserves unlocked local reactions immediately after command");
        foreach(bool initiallyLoaded in new[]{false,true})
        {
            Simulation TransportWorld()
            {
                var world=new Simulation(participants:MatchParticipants.FreeForAll(3,true)){ComputerEnabled=false};
                var home=world.Base(0).Position;
                var lifter=world.Spawn(0,Kind.Lifter,home+new Godot.Vector2(5,5));lifter.Construction=0;
                var troops=world.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry).Take(2).ToArray();
                if(initiallyLoaded&&!world.LoadTransport(0,lifter,troops,out _))throw new Exception("Cannot seed loaded replay");
                return world;
            }
            var (transportLog,transportReport)=ReplayRunner.RecordAndVerify("participant-transport-"+initiallyLoaded,TransportWorld,120,(world,tick)=>
            {
                var carrier=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Lifter);
                if(tick==0&&!initiallyLoaded&&!world.LoadPlayerTransport(0,carrier,world.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry).Take(2).ToArray(),out _))
                    throw new Exception("Recorded boarding failed");
                if(tick==30&&!world.UnloadPlayerTransport(carrier,out _))throw new Exception("Recorded unloading failed");
            },world=>world.TickHybridAi());
            check(transportReport.Contains("REPLAY_MATCH_OK")&&transportLog.Entries.Count(e=>e.Action.StartsWith("transport-"))==(initiallyLoaded?1:2),
                "participant transport replay preserves cargo and revisions, initially loaded="+initiallyLoaded+": "+transportReport);
            string transportPath=Path.Combine(Path.GetTempPath(),"ra7-transport-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                ReplayIO.Save(transportLog,transportPath);var restored=ReplayIO.Load(transportPath);
                var playback=new ReplaySession(restored);playback.SeekTo(15);playback.SeekTo(120);
                check(restored.DigestOk&&playback.Verified&&playback.Finished&&playback.Sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Lifter).Passengers.Count==0,
                    "transport file roundtrip and seek preserve unload, initially loaded="+initiallyLoaded);
                if(!initiallyLoaded)
                {
                    var entry=restored.Entries.First(e=>e.Action=="transport-load");var world=TransportWorld();
                    bool rejected=false;
                    try{ReplayRunner.ApplyEntry(world,entry with{PassengerIds=new[]{world.Units.First(u=>u.Team==1&&u.Kind==Kind.Infantry).Id}});}
                    catch(InvalidDataException){rejected=true;}
                    check(rejected&&world.Units.First(u=>u.Team==0&&u.Kind==Kind.Lifter).Passengers.Count==0,"transport replay rejects foreign passengers without loading");
                    string digest=ReplayIO.ComputeDigest(restored);int index=restored.Entries.IndexOf(entry);
                    restored.Entries[index]=entry with{PassengerIds=entry.PassengerIds!.Reverse().ToArray()};
                    check(ReplayIO.ComputeDigest(restored)!=digest,"transport replay digest covers passenger identities");
                }
            }
            finally{File.Delete(transportPath);}
        }
        var fullConfig=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with{RuleSet=(RuleSet)(p.Id%4)}));
        var (full,fullReport)=ReplayRunner.RecordAndVerify("six-owner-full-rules",()=>new Simulation(participants:fullConfig),36000,(_,_)=>{},world=>world.TickHybridAi());
        check(full.MatchFinished&&fullReport.Contains("REPLAY_MATCH_OK"),"complete six-owner mixed-rule battle replays through natural elimination: "+fullReport);
    }
}
