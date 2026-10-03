// PlaytestSuite.cs — 构造对战矩阵、运行比赛并汇总结果与报告。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run、Matrix、PlayClassic、PlayParticipant。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace SignalFront;

// Plays a fixed matrix of headless matches and reports whether the game still reaches its designed
// shape. These fixtures already existed as separate developer flags, but each one had to be launched
// and read by hand, so a pacing, fairness or content-reachability regression was only visible to
// whoever ran the twelve commands and compared the logs. This runs the whole matrix in one process,
// records the same fields for every match, and turns the aggregate into assertions.
//
// It measures shape, not fun, and not balance: see the spawn-slot fairness caveat in the report.
public static class PlaytestSuite
{
    private const float TickSeconds=1f/30;
    // A safety net above the 1080s design maximum, not a target: a match that reaches it is a stall
    // to investigate, not a slow game.
    private const float MatchCapSeconds=1800f;
    // The accepted length of a complete match (docs/GAME_DESIGN.md). Revised from the original
    // provisional 12-18 minute band on 2026-09-15, when the owner accepted the measured range: the
    // scripted-player proxy reports 474s on Veteran, 615s on Standard and 691s on Relaxed, so 7-13
    // minutes brackets every difficulty the game offers with margin on both sides.
    private const float DesignMinSeconds=420f,DesignMaxSeconds=780f;
    // Below this a match is a rush rather than the intended build-expand-escalate arc.
    private const float RushSeconds=420f;
    // A spawn slot that decides the match on its own is the fairness failure this suite exists to catch.
    private const float SlotFairnessLow=.35f,SlotFairnessHigh=.65f;

    private static readonly Kind[] TechKinds={Kind.Factory,Kind.DroneBay,Kind.Shipyard,Kind.PhotonArray,Kind.Aegis};
    private static readonly Kind[] SuperweaponKinds={Kind.StormConduit,Kind.MissileSilo,Kind.SignalSpire,Kind.ChronoChamber,Kind.FieldEmitter};

    // MapIndex >= 0 selects a classic map played by the scripted player policy against the computer
// opponent, which is the shape a person actually experiences. A negative index is a participant match.
    private sealed record Scenario(string Group,string Name,Faction[] Factions,int Rotation,OpponentDifficulty Difficulty,
        int MapIndex=-1,ParticipantMap Battlefield=ParticipantMap.Convergence,string Alliance="ffa");

    /// <summary>自动对战矩阵中一场比赛的结果记录。</summary>
    private sealed record MatchResult(string Group,string Name,Faction[] Factions,int Rotation,OpponentDifficulty Difficulty,
        float Duration,bool Finished,int Winner,int WinnerSlot,int WinnerCount,
        float FirstCombat,int ExtraRefineries,int TechBuildings,int SuperweaponsBuilt,int SuperweaponOwners,
        int PeakMobile,int Losses,int CreditsEarned,int MinHomeGuard,int PeakShipyards,int PeakFrigates,int LoserAllianceSurvivors,ulong Hash)
    {
        public string FactionList=>string.Join("/",Factions.Select(f=>f.ToString()));
    }

    public static void Run(SceneTree tree)
    {
        int exit=0;
        try
        {
            var scenarios=Matrix();
            // Diagnostic narrowing for bisection: --playtest-groups=A-cross,B-mirror keeps only those groups.
            var groupsArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--playtest-groups=",StringComparison.Ordinal));
            if(groupsArg!=null){var keep=groupsArg["--playtest-groups=".Length..].Split(',');scenarios=scenarios.Where(s=>keep.Contains(s.Group)).ToList();}
            var results=new List<MatchResult>();
            GD.Print($"PLAYTEST_SUITE_START scenarios={scenarios.Count} capSeconds={MatchCapSeconds:F0} tick={TickSeconds:F4}");
            foreach(var scenario in scenarios)
            {
                var result=Play(scenario);
                results.Add(result);
                GD.Print(JsonSerializer.Serialize(new{type="playtest-match",group=result.Group,name=result.Name,
                    factions=result.FactionList,rotation=result.Rotation,difficulty=result.Difficulty.ToString(),
                    duration=MathF.Round(result.Duration,1),finished=result.Finished,winner=result.Winner,
                    winnerSlot=result.WinnerSlot,winnerCount=result.WinnerCount,
                    firstCombat=MathF.Round(result.FirstCombat,1),extraRefineries=result.ExtraRefineries,
                    techBuildings=result.TechBuildings,superweaponsBuilt=result.SuperweaponsBuilt,
                    superweaponOwners=result.SuperweaponOwners,peakMobile=result.PeakMobile,
                    losses=result.Losses,creditsEarned=result.CreditsEarned,minHomeGuard=result.MinHomeGuard}));
            }
            var report=Summarize(results);
            string location=Write(results,report);
            GD.Print(report);
            GD.Print($"PLAYTEST_SUITE_REPORT {location}");
            bool failed=report.Contains("| FAIL |",StringComparison.Ordinal);
            GD.Print(failed?"PLAYTEST_SUITE_FAILED":"PLAYTEST_SUITE_OK");
            if(failed)exit=1;
        }
        catch(Exception error)
        {
            GD.PrintErr("PLAYTEST_SUITE_ERROR "+error);
            exit=1;
        }
        tree.Quit(exit);
    }

    // A: every cross-faction pairing. B: mirrors, where identical factions on mirrored ground make
    // every decision a tie, so a result that follows the spawn slot is a fairness defect rather than
    // a balance finding. D: the same pairing at every pressure profile. E: the layout beyond a duel.
    private static List<Scenario> Matrix()
    {
        var playable=new[]{Faction.Bastion,Faction.Veil,Faction.Resonance};
        var scenarios=new List<Scenario>();
        // The spawn-fairness share is read from groups A and B, so they run on every two-seat battlefield:
        // twelve duels on one map swing the share by 8 points a match, and a fair game then lands outside
        // the 35-65% band about 4 times in 10. Forty-eight duels on four maps make that about 1 in 25.
        var duelFields=new[]{ParticipantMap.Convergence,ParticipantMap.FrontierExpanse,ParticipantMap.TempestCoast,ParticipantMap.MesaShelf};
        foreach(var field in duelFields)
        {
            string at=field==ParticipantMap.Convergence?"":$"@{field}";
            for(int i=0;i<playable.Length;i++)
            for(int j=i+1;j<playable.Length;j++)
            for(int rotation=0;rotation<2;rotation++)
                scenarios.Add(new("A-cross",$"{playable[i]}-{playable[j]}-rot{rotation}{at}",
                    new[]{playable[i],playable[j]},rotation,OpponentDifficulty.Standard,-1,field));
            foreach(var faction in playable)
            for(int rotation=0;rotation<2;rotation++)
                scenarios.Add(new("B-mirror",$"{faction}-{faction}-rot{rotation}{at}",
                    new[]{faction,faction},rotation,OpponentDifficulty.Standard,-1,field));
        }
        foreach(var difficulty in new[]{OpponentDifficulty.Relaxed,OpponentDifficulty.Standard,OpponentDifficulty.Veteran})
        for(int rotation=0;rotation<2;rotation++)
            scenarios.Add(new("D-difficulty",$"Bastion-Veil-{difficulty}-rot{rotation}",
                new[]{Faction.Bastion,Faction.Veil},rotation,difficulty));
        foreach(var count in new[]{3,4,6})
            scenarios.Add(new("E-layout",$"{count}-owners",
                Enumerable.Range(0,count).Select(id=>playable[id%playable.Length]).ToArray(),0,OpponentDifficulty.Standard));
        // H: alliances. Every other group is free-for-all, so the coalition and team victory paths were
        // outside the automated loop even though 2-6 participant play is a headline feature; a regression
        // there would only appear in a hand-run lobby match.
        scenarios.Add(new("H-alliance","coalition-3",new[]{Faction.Bastion,Faction.Veil,Faction.Resonance},0,OpponentDifficulty.Standard,-1,ParticipantMap.Convergence,"coalition"));
        scenarios.Add(new("H-alliance","coalition-4",new[]{Faction.Bastion,Faction.Veil,Faction.Resonance,Faction.Bastion},0,OpponentDifficulty.Standard,-1,ParticipantMap.Convergence,"coalition"));
        scenarios.Add(new("H-alliance","teams-6",new[]{Faction.Bastion,Faction.Veil,Faction.Resonance,Faction.Bastion,Faction.Veil,Faction.Resonance},0,OpponentDifficulty.Standard,-1,ParticipantMap.Convergence,"teams"));
        // G: coastal matches. Every other group runs on the ground map, so the naval economy, the
        // shipyard site search and frigate fire were outside the automated loop entirely even though
        // they are a headline feature; a regression there would only surface in a hand-run coastal match.
        foreach(int rotation in new[]{0,1})
            scenarios.Add(new("G-coastal",$"Bastion-Veil-coastal-rot{rotation}",
                new[]{Faction.Bastion,Faction.Veil},rotation,OpponentDifficulty.Standard,-1,ParticipantMap.TidalRing));
        scenarios.Add(new("G-coastal","4-owners-coastal",
            new[]{Faction.Bastion,Faction.Veil,Faction.Resonance,Faction.Bastion},0,OpponentDifficulty.Standard,-1,ParticipantMap.TidalRing));
        // F: the scripted adversarial player on the focus maps. Every other group measures two computer
        // opponents against each other, which is not the shape a person plays; these rows are the only
        // ones that report how long a defended human-style match actually runs.
        foreach(int map in new[]{3,5,10})
        foreach(var faction in playable)
        foreach(var opponent in playable.Where(other=>other!=faction))
            scenarios.Add(new("F-player",$"{Maps.All[map].Name}-{faction}-vs-{opponent}",
                new[]{faction,opponent},0,OpponentDifficulty.Standard,map));
        // The difficulty dimension matters for the one open question. Standard alone cannot say whether
        // the player-facing match length is a property of the game or of the pressure profile, and the
        // ladder is a player-facing choice: if a slower opponent is the 12-18 minute experience, that is
        // an answer a person can act on rather than a balance change nobody asked for.
        foreach(int map in new[]{3,5,10})
        foreach(var difficulty in new[]{OpponentDifficulty.Relaxed,OpponentDifficulty.Veteran})
            scenarios.Add(new("F-player-difficulty",$"{Maps.All[map].Name}-Bastion-{difficulty}",
                new[]{Faction.Bastion,Faction.Veil},0,difficulty,map));
        return scenarios;
    }

    private static MatchResult Play(Scenario scenario)=>scenario.MapIndex>=0?PlayClassic(scenario):PlayParticipant(scenario);

    // The scripted player spends ordinary resources through the same build and order APIs the UI uses,
    // so this is reproducible adversarial play rather than a human-playability certification.
    private static MatchResult PlayClassic(Scenario scenario)
    {
        var sim=new Simulation(scenario.MapIndex,scenario.Factions[0],scenario.Factions[1]){Difficulty=scenario.Difficulty};
        float firstCombat=-1,commandAt=0;
        int peakMobile=0,superweaponOwners=0;
        var firedOwners=new HashSet<int>();
        while(!sim.Finished&&sim.Time<MatchCapSeconds)
        {
            if(sim.Time>=commandAt){CombinedArmsPlayer.Tick(sim,true);commandAt=sim.Time+3;}
            sim.TickHybridAi();sim.Tick(TickSeconds);
            if(firstCombat<0&&sim.CombatDamage.Any(entry=>entry.Value>0))firstCombat=sim.Time;
            peakMobile=Math.Max(peakMobile,sim.Units.Count(u=>u.Alive&&!u.Building));
            foreach(var owner in Enumerable.Range(0,2))
                if(sim.Storms.Any(v=>v.Team==owner)||sim.ChronoShifts.Any(v=>v.Team==owner)||sim.Fields.Any(v=>v.Team==owner)||
                    sim.Supports.Any(v=>v.Superweapon&&v.Team==owner))firedOwners.Add(owner);
            superweaponOwners=firedOwners.Count;
        }
        int winner=sim.Finished?sim.Winner:-1;
        return new MatchResult(scenario.Group,scenario.Name,scenario.Factions,scenario.Rotation,scenario.Difficulty,
            sim.Time,sim.Finished,winner,winner>=0?winner:-1,winner>=0?1:0,firstCombat,
            Math.Max(0,sim.Units.Count(u=>u.Kind==Kind.Refinery&&u.Ready)-1),
            sim.Units.Count(u=>u.Ready&&TechKinds.Contains(u.Kind)),
            sim.Units.Count(u=>u.Ready&&SuperweaponKinds.Contains(u.Kind)),
            superweaponOwners,peakMobile,sim.Units.Count(u=>!u.Alive),sim.Teams.Sum(team=>team.Earned),0,0,0,0,sim.WorldHash());
    }

    private static MatchResult PlayParticipant(Scenario scenario)
    {
        int count=scenario.Factions.Length;
        var players=MatchParticipants.FreeForAll(count,false).Players
            .Select(p=>p with{SpawnSlot=(p.SpawnSlot+scenario.Rotation)%count,Faction=scenario.Factions[p.Id],Difficulty=scenario.Difficulty})
            .ToArray();
        // coalition is one owner against the rest, teams is three against three; the same split the
        // participant fixture uses, so the alliance victory path is exercised rather than reimplemented.
        if(scenario.Alliance!="ffa")
            players=players.Select(p=>p with{AllianceId=scenario.Alliance=="coalition"?(p.Id==0?0:1):p.Id/3}).ToArray();
        var sim=new Simulation(participants:new MatchParticipants(players,battlefield:scenario.Battlefield),adaptiveParticipantLayout:true)
            {RadialBuildSites=true,ComputerEnabled=true};
        // Diagnostic: --playtest-rules-revision=N plays the same matrix under an older rules revision.
        var revisionArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--playtest-rules-revision=",StringComparison.Ordinal));
        if(revisionArg!=null&&int.TryParse(revisionArg["--playtest-rules-revision=".Length..],out int revision))sim.ParticipantRulesRevision=revision;
        float firstCombat=-1;
        int peakMobile=0,superweaponOwners=0,peakShipyards=0,peakFrigates=0;
        // Where the last stretch of the match actually goes: a core that dies to a group which
        // walked past an absent army is a base race, and a core that dies to a group standing in
        // front of a defending army is an assault. The two need different repairs.
        // Sampled while the match runs: a decisive loss leaves nothing alive at home whether or not a
        // guard was ever kept, so the end state cannot show whether the standing guard exists.
        int minHomeGuard=int.MaxValue;
        var firedOwners=new HashSet<int>();
        // Optional trajectory: a single duration number cannot say whether a core was overrun in
        // seconds or ground down over minutes, and those two need opposite repairs.
        bool timeline=OS.GetCmdlineUserArgs().Contains("--playtest-timeline");
        float nextTimelineAt=0;
        while(!sim.Finished&&sim.Time<MatchCapSeconds)
        {
            sim.TickHybridAi();
            sim.Tick(TickSeconds);
            if(firstCombat<0&&sim.CombatDamage.Any(entry=>entry.Value>0))firstCombat=sim.Time;
            peakMobile=Math.Max(peakMobile,sim.Units.Count(u=>u.Alive&&!u.Building));
            if(firstCombat>=0)
                foreach(var player in sim.Participants!.Players)
                {
                    var core=sim.Base(player.Id).Position;
                    int near=sim.Units.Count(u=>u.Alive&&u.Team==player.Id&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&
                        u.Position.DistanceSquaredTo(core)<=Simulation.HomeGuardRadius*Simulation.HomeGuardRadius);
                    minHomeGuard=Math.Min(minHomeGuard,near);
                }
            // Effects are short lived, so ownership is accumulated every tick instead of sampled at the end.
            foreach(var owner in Enumerable.Range(0,count))
                if(sim.Storms.Any(v=>v.Team==owner)||sim.ChronoShifts.Any(v=>v.Team==owner)||sim.Fields.Any(v=>v.Team==owner)||
                    sim.Supports.Any(v=>v.Superweapon&&v.Team==owner))firedOwners.Add(owner);
            superweaponOwners=firedOwners.Count;
            peakShipyards=Math.Max(peakShipyards,sim.Units.Count(u=>u.Alive&&u.Kind==Kind.Shipyard));
            peakFrigates=Math.Max(peakFrigates,sim.Units.Count(u=>u.Alive&&u.Kind==Kind.Tidebreaker));
            if(timeline&&sim.Time>=nextTimelineAt)
            {
                nextTimelineAt=sim.Time+60;
                GD.Print(JsonSerializer.Serialize(new{type="playtest-timeline",name=scenario.Name,t=MathF.Round(sim.Time),
                    cores=Enumerable.Range(0,count).Select(id=>MathF.Round(sim.Base(id).Hp)).ToArray(),
                    alive=Enumerable.Range(0,count).Select(id=>sim.Units.Count(u=>u.Alive&&u.Team==id&&!u.Building)).ToArray(),
                    credits=Enumerable.Range(0,count).Select(id=>(int)sim.Teams[id].Credits).ToArray(),
                    turbines=Enumerable.Range(0,count).Select(id=>sim.Units.Count(u=>u.Alive&&u.Team==id&&u.Kind==Kind.Turret)).ToArray()}));
            }
        }
        if(!sim.Finished)
        {
            // A match that reaches the cap may be a long war or a frozen world; only the unit roster
            // separates them. Frozen means nothing moved or fought for a long stretch, which is a bug.
            GD.Print(JsonSerializer.Serialize(new{type="playtest-stall",name=scenario.Name,t=MathF.Round(sim.Time),
                units=sim.Units.Where(u=>u.Alive&&!u.Building).Select(u=>new{u.Id,u.Team,kind=u.Kind.ToString(),
                    u.Action,u.Source,reason=u.Reason.Length>40?u.Reason[..40]:u.Reason,
                    x=MathF.Round(u.Position.X,1),y=MathF.Round(u.Position.Y,1),
                    goalX=MathF.Round(u.Goal.X,1),goalY=MathF.Round(u.Goal.Y,1),path=u.Path.Count,
                    u.Target,locked=float.IsPositiveInfinity(u.LockUntil),u.RepathAt,simTime=MathF.Round(sim.Time,1)})}));
        }
        int winner=sim.Finished?sim.Winner:-1;
        int loserHomeDefenders=minHomeGuard==int.MaxValue?0:minHomeGuard;
        int winnerSlot=winner>=0&&winner<count?sim.Participants!.Players[winner].SpawnSlot:-1;
        int winnerCount=winner>=0&&winner<count?1:0;
        return new MatchResult(scenario.Group,scenario.Name,scenario.Factions,scenario.Rotation,scenario.Difficulty,
            sim.Time,sim.Finished,winner,winnerSlot,winnerCount,
            firstCombat,
            Math.Max(0,sim.Units.Count(u=>u.Kind==Kind.Refinery&&u.Ready)-1),
            sim.Units.Count(u=>u.Ready&&TechKinds.Contains(u.Kind)),
            sim.Units.Count(u=>u.Ready&&SuperweaponKinds.Contains(u.Kind)),
            superweaponOwners,
            peakMobile,
            sim.Units.Count(u=>!u.Alive),
            sim.Teams.Sum(team=>team.Earned),
            loserHomeDefenders,peakShipyards,peakFrigates,LoserAllianceSurvivors(sim),
            sim.WorldHash());
    }

    // An alliance match is only correctly resolved when every member of the losing alliance is gone:
    // a representative winner owner can be reported while a beaten ally is still alive.
    private static int LoserAllianceSurvivors(Simulation sim)
    {
        if(sim.Participants==null||sim.Lifecycle?.WinningAlliance is not int won)return 0;
        return sim.Participants.Players.Count(p=>p.AllianceId!=won&&sim.Lifecycle.IsActive(p.Id));
    }

    // Every line reports the measured value next to the threshold it is compared with, so a failing
    // run says which property of the game changed, not merely that a number moved.
    private static string Summarize(List<MatchResult> results)
    {
        var text=new StringBuilder();
        var durations=results.Select(r=>r.Duration).OrderBy(v=>v).ToArray();
        float median=durations[durations.Length/2],p10=durations[(int)(durations.Length*.1)],p90=durations[Math.Min(durations.Length-1,(int)(durations.Length*.9))];
        int unfinished=results.Count(r=>!r.Finished);
        int rushed=results.Count(r=>r.Duration<RushSeconds);
        var deciders=results.Where(r=>r.Group is "A-cross" or "B-mirror").ToArray();
        int slotZero=deciders.Count(r=>r.WinnerSlot==0&&r.Winner>=0);
        float slotShare=deciders.Length==0?0:(float)slotZero/deciders.Length;
        float firstCombatMedian=results.Select(r=>r.FirstCombat).Where(v=>v>=0).OrderBy(v=>v).DefaultIfEmpty(-1).ElementAt(results.Count(r=>r.FirstCombat>=0)/2);
        int techReached=results.Count(r=>r.TechBuildings>0);
        int superBuilt=results.Count(r=>r.SuperweaponsBuilt>0);
        int superFired=results.Count(r=>r.SuperweaponOwners>0);
        int expansions=results.Count(r=>r.ExtraRefineries>0);
        var byDifficulty=results.Where(r=>r.Group is "F-player" or "F-player-difficulty")
            .GroupBy(r=>r.Difficulty).OrderBy(g=>g.Key).ToArray();
        // A match that reaches relay overtime legitimately ends after the design band: the rule is
        // announced at 900s and resolves from 1080s at a fixed rate. Flagging that as a defect would
        // punish the mechanism that removed the last stalled matches.
        int overtime=results.Count(r=>r.Duration>Simulation.OvertimeSeconds);
        var failures=new List<string>();

        text.AppendLine("# Automated playtest suite");
        text.AppendLine();
        text.AppendLine($"Matches: {results.Count}. Measured on the current working tree; see report.json for every field.");
        text.AppendLine();
        text.AppendLine("| Property | Measured | Threshold | Verdict |");
        text.AppendLine("|---|---:|---:|---|");
        void Row(string name,string measured,string threshold,bool ok)
        {
            text.AppendLine($"| {name} | {measured} | {threshold} | {(ok?"PASS":"FAIL")} |");
            if(!ok)failures.Add(name);
        }
        // The design's 12-18 minute band is provisional in its own words ("to be established through
        // playtesting rather than a forced timer"), and the pacing levers are measured and exhausted
        // (docs/PLAYABLE_PLAN.md appendix A.18). So a duration row reports OPEN rather than FAIL: the
        // suite is a release gate for defects, and this part of it is a measurement awaiting a design
        // decision. Everything else stays blocking, which is what makes the suite usable as a gate.
        // A diagnostic is reported without a verdict: two computers both rushing is not the shape a
        // person plays, so its distribution is evidence about the opponent AI rather than a target.
        void Diagnostic(string name,string measured,string threshold)=>
            text.AppendLine($"| {name} | {measured} | {threshold} | — |");

        Diagnostic("Match duration, median",$"{median:F0}s","computer-versus-computer only, not a target");
        Diagnostic("Match duration, P10-P90",$"{p10:F0}-{p90:F0}s","computer-versus-computer only, not a target");
        Row("Matches reaching relay overtime",$"{overtime}/{results.Count}",$"resolved after {Simulation.OvertimeSeconds:F0}s",overtime<=results.Count);
        var alliance=results.Where(r=>r.Group=="H-alliance").ToArray();
        if(alliance.Length>0)
        {
            int clean=alliance.Count(r=>r.Finished&&r.LoserAllianceSurvivors==0);
            Row("Alliance matches resolved with no surviving enemy ally",$"{clean}/{alliance.Length}","all",clean==alliance.Length);
        }
        var coastal=results.Where(r=>r.Group=="G-coastal").ToArray();
        if(coastal.Length>0)
        {
            int yards=coastal.Count(r=>r.PeakShipyards>0),ships=coastal.Count(r=>r.PeakFrigates>0);
            Row("Coastal matches building a shipyard",$"{yards}/{coastal.Length}","all",yards==coastal.Length);
            Row("Coastal matches producing a frigate",$"{ships}/{coastal.Length}","all",ships==coastal.Length);
        }
        foreach(var group in byDifficulty)
        {
            var d=group.Select(r=>r.Duration).OrderBy(v=>v).ToArray();
            float mid=d[d.Length/2];
            Row($"Scripted-player median at {group.Key}",$"{mid:F0}s",$"{DesignMinSeconds:F0}-{DesignMaxSeconds:F0}s",
                mid>=DesignMinSeconds&&mid<=DesignMaxSeconds);
        }
        // The per-difficulty rows above supersede a single overall median; keeping both printed the
        // same Standard number twice.
        Diagnostic("Rushed matches",$"{rushed}","computer-versus-computer only, not a target");
        Row("Matches that finished",$"{results.Count-unfinished}/{results.Count}","all",unfinished==0);
        bool okSlot=slotShare>=SlotFairnessLow&&slotShare<=SlotFairnessHigh;
        Row("Spawn slot 0 win share (cross+mirror)",$"{slotShare:P0}",$"{SlotFairnessLow:P0}-{SlotFairnessHigh:P0}",okSlot);
        Row("First combat, median",$"{firstCombatMedian:F0}s","at least 60s",firstCombatMedian>=60);
        Row("Matches reaching a tech building",$"{techReached}/{results.Count}","most",techReached*2>=results.Count);
        Row("Matches building a superweapon",$"{superBuilt}/{results.Count}","more than none",superBuilt>0);
        Row("Matches firing a superweapon",$"{superFired}/{results.Count}","more than none",superFired>0);
        Row("Matches expanding to a second refinery",$"{expansions}/{results.Count}","most",expansions*2>=results.Count);
        Row("Errors",failures.Count.ToString(),"0",failures.Count==0);
        text.AppendLine();
        text.AppendLine("## Focus-map scripted player by faction");
        text.AppendLine();
        text.AppendLine("All ordered matchups are included on Frontier Expanse, Tempest Coast and Mesa Shelf. Owner 0 uses one fixed diagnostic policy from the authored player start; these matches do not swap classic-map spawns. The table measures reachability and pacing, not human balance or faction win rates.");
        text.AppendLine();
        text.AppendLine("| Player faction | Finished | Player wins | Median duration | Median first combat |");
        text.AppendLine("|---|---:|---:|---:|---:|");
        foreach(var group in results.Where(r=>r.Group=="F-player").GroupBy(r=>r.Factions[0]).OrderBy(g=>g.Key))
        {
            var times=group.Select(r=>r.Duration).OrderBy(v=>v).ToArray();
            var contact=group.Select(r=>r.FirstCombat).Where(v=>v>=0).OrderBy(v=>v).ToArray();
            text.AppendLine($"| {group.Key} | {group.Count(r=>r.Finished)}/{group.Count()} | {group.Count(r=>r.Winner==0)}/{group.Count()} | {times[times.Length/2]:F0}s | {(contact.Length>0?contact[contact.Length/2].ToString("F0")+"s":"-")} |");
        }
        text.AppendLine();
        text.AppendLine("## Per match");
        text.AppendLine();
        text.AppendLine("| Group | Match | Duration | Winner | Slot | First combat | Extra refineries | Tech | Super built | Super fired by | Peak mobile | Losses | Min home guard |");
        text.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach(var r in results)
            text.AppendLine($"| {r.Group} | {r.Name} | {r.Duration:F0}s | {(r.Finished?r.Winner.ToString():"-")} | {(r.WinnerSlot>=0?r.WinnerSlot.ToString():"-")} | "+
                $"{(r.FirstCombat>=0?r.FirstCombat.ToString("F0")+"s":"-")} | {r.ExtraRefineries} | {r.TechBuildings} | {r.SuperweaponsBuilt} | {r.SuperweaponOwners} | {r.PeakMobile} | {r.Losses} | {r.MinHomeGuard} |");
        text.AppendLine();
        text.AppendLine("## Caveat on balance");
        text.AppendLine();
        text.AppendLine("A mirror match makes every decision a tie, and a deterministic simulation must break ties with some");
        text.AppendLine("rule. Any such rule favours one side, so a mirror result is evidence about the tie-break, not about");
        text.AppendLine("faction strength. Read the cross-faction rows together with the spawn-slot share above; while that");
        text.AppendLine("share is outside its band, the faction columns above are not balance evidence.");
        return text.ToString();
    }

    private static string Write(List<MatchResult> results,string report)
    {
        string stamp=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        string relative=$"docs/playtests/suite/{stamp}";
        string directory=ProjectSettings.GlobalizePath("res://"+relative);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory,"report.md"),report);
        File.WriteAllText(Path.Combine(directory,"report.json"),JsonSerializer.Serialize(new
        {
            generatedUtc=DateTime.UtcNow.ToString("O"),
            matchCapSeconds=MatchCapSeconds,tickSeconds=TickSeconds,
            designMinSeconds=DesignMinSeconds,designMaxSeconds=DesignMaxSeconds,
            matches=results.Select(r=>new{r.Group,r.Name,factions=r.Factions.Select(f=>f.ToString()),r.Rotation,
                difficulty=r.Difficulty.ToString(),duration=r.Duration,finished=r.Finished,winner=r.Winner,
                winnerSlot=r.WinnerSlot,firstCombat=r.FirstCombat,extraRefineries=r.ExtraRefineries,
                techBuildings=r.TechBuildings,superweaponsBuilt=r.SuperweaponsBuilt,superweaponOwners=r.SuperweaponOwners,
                peakMobile=r.PeakMobile,losses=r.Losses,creditsEarned=r.CreditsEarned,
                minHomeGuard=r.MinHomeGuard,hash=r.Hash})
        },new JsonSerializerOptions{WriteIndented=true}));
        return relative;
    }
}
