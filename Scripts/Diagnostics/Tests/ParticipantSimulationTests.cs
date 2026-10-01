// ParticipantSimulationTests.cs — 回归验证：构造多参与者战场、出生布局与席位生命周期。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run、Benchmark。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;

namespace SignalFront;
/// <summary>回归验证：构造多参与者战场、出生布局与席位生命周期。</summary>
public static class ParticipantSimulationTests
{
    /// <summary>回归验证：构造多参与者战场、出生布局与席位生命周期；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        for(int count=2;count<=6;count++)
        {
            var coastal=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(count,false).Players,battlefield:ParticipantMap.TidalRing)){ComputerEnabled=false};
            var sea=new System.Collections.Generic.HashSet<Vector2I>(coastal.Water);
            var reached=new System.Collections.Generic.HashSet<Vector2I>();var queue=new System.Collections.Generic.Queue<Vector2I>();
            var first=sea.First();reached.Add(first);queue.Enqueue(first);
            while(queue.Count>0)
            {
                var cell=queue.Dequeue();foreach(var d in new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down})
                    if(sea.Contains(cell+d)&&reached.Add(cell+d))queue.Enqueue(cell+d);
            }
            check(reached.Count==sea.Count&&sea.Count>500,$"{count}-owner coast has one connected navigable sea");
            check(coastal.Ores.All(o=>coastal.Terrain(Simulation.Cell(o.Position)))&&coastal.Units.All(u=>coastal.Terrain(Simulation.Cell(u.Position))),$"{count}-owner coast starts and ore remain on land");
            foreach(var player in coastal.Participants!.Players)
                check(Enumerable.Range(0,64).Any(x=>Enumerable.Range(0,64).Any(y=>coastal.BuildSiteRequirement(player.Id,Kind.Shipyard,new(x,y))=="")),
                    $"{count}-owner coast seat {player.Id} has an accessible legal shipyard site");
            var savedCoast=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(coastal.Snapshot())));
            check(savedCoast.Participants!.Battlefield==ParticipantMap.TidalRing&&savedCoast.Water.SetEquals(coastal.Water)&&savedCoast.WorldHash()==coastal.WorldHash(),$"{count}-owner coastal save restores terrain and world hash");
        }
        // A two-owner match must be an exact mirror in the cell grid, not only in continuous
        // coordinates: placement, vision, occupancy and pathing all read cells. Cells come from
        // Cell(p)=round(p) and the continuous mirror is x -> Size-x, so the cell mirror is
        // Width-x. The two cores must occupy mirrored cells for either spawn slot to be equally
        // playable; the archived non-adaptive map is included because old saves restore it.
        for(int rotation=0;rotation<2;rotation++)
        foreach(bool adaptive in new[]{false,true})
        {
            var players=MatchParticipants.FreeForAll(2,false).Players.Select(p=>p with{SpawnSlot=(p.SpawnSlot+rotation)%2}).ToArray();
            var layout=new Simulation(participants:new MatchParticipants(players),adaptiveParticipantLayout:adaptive){ComputerEnabled=false};
            check(layout.HomeForward(0).DistanceTo(-layout.HomeForward(1))<1e-4f,
                $"mirror opening adaptive={adaptive} rotation {rotation}: the two owners face each other, not the same direction");
            Vector2I first=Simulation.Cell(layout.Base(0).Position),second=Simulation.Cell(layout.Base(1).Position);
            check(second.X==layout.Width-first.X&&second.Y==layout.Height-first.Y,
                $"mirror opening adaptive={adaptive} rotation {rotation}: cores occupy mirrored cells on {layout.Width}x{layout.Height}, got {first} and {second}");
        }
        for(int rotation=0;rotation<3;rotation++)
        {
            var players=MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with{SpawnSlot=(p.SpawnSlot+rotation)%3});
            var equal=new Simulation(participants:new MatchParticipants(players));
            foreach(var player in equal.Participants!.Players)
                check(equal.Participants.Players[equal.EnemyBase(player.Id).Team].SpawnSlot==(player.SpawnSlot+1)%3,
                    "equal-distance enemy selection rotates with spawn slots rather than owner IDs");
            equal.ParticipantRulesRevision=1;
            GD.Print($"ARCHIVED_ENEMY_SELECTION rotation={rotation} targets={string.Join(',',equal.Participants.Players.Select(p=>equal.EnemyBase(p.Id).Team))}");
        }
        var retarget=new Simulation(participants:MatchParticipants.FreeForAll(3,false)){ComputerEnabled=true,RadialBuildSites=true,Time=400};
        var oldCore=retarget.Base(1).Position;
        var rule=retarget.Spawn(0,Kind.Tank,new(20,20));var locked=retarget.Spawn(0,Kind.Tank,new(22,20));
        var modeled=retarget.Spawn(0,Kind.Tank,new(24,20));var unrelated=retarget.Spawn(0,Kind.Tank,new(26,20));
        foreach(var unit in new[]{rule,locked,modeled,unrelated})
        {retarget.Order(unit,"advance",-1,oldCore,"Test persistent mission");unit.Source="Rules";unit.LockUntil=0;}
        locked.LockUntil=500;modeled.Source="Model";unrelated.Goal=new(30,30);
        retarget.Surrender(1);
        check(rule.Goal==retarget.Base(2).Position&&rule.Action=="advance","eliminated core redirects persistent rule mission to surviving enemy");
        check(locked.Goal==oldCore&&modeled.Goal==oldCore,"elimination retarget preserves locked and model missions");
        check(unrelated.Goal==new Vector2(30,30),"elimination retarget preserves unrelated advance destinations");
        var modernSave=retarget.Snapshot();
        check(Simulation.Restore(SaveGame.Decode(SaveGame.Encode(modernSave))).RadialBuildSites,"new participant rules survive snapshot restore");
        var archivedJson=SaveGame.Encode(modernSave).Replace($"\"ParticipantRulesRevision\": {modernSave.ParticipantRulesRevision},", "");
        check(!Simulation.Restore(SaveGame.Decode(archivedJson)).RadialBuildSites,"missing participant rules revision restores archived behavior");
        modernSave.ParticipantRulesRevision=int.MaxValue;bool rejectedRevision=false;
        try{SaveGame.Decode(SaveGame.Encode(modernSave));}catch(System.IO.InvalidDataException){rejectedRevision=true;}
        check(rejectedRevision,"unknown participant rules revision is rejected");
        var config=MatchParticipants.OneAgainstComputers(2);
        var sim=new Simulation(participants:config){ComputerEnabled=false};
        check(sim.Teams.Length==3&&sim.Visible.GetLength(0)==3&&sim.Units.Count(u=>u.Kind==Kind.Base)==3,"three owners have independent economies, visibility and cores");
        sim.Teams[2].Credits=17;
        check(sim.Teams[0].Credits==1200&&sim.Teams[1].Credits==1200,"third owner spending never mutates another economy");
        var ally=sim.Spawn(1,Kind.Infantry,new(30,30));
        var attacker=sim.Spawn(2,Kind.Tank,new(31,30));
        sim.RefreshVision();
        sim.Tick(1f/30);
        check(ally.Hp==ally.MaxHp&&attacker.Hp==attacker.MaxHp,"adjacent allied computer armies do not auto-fire at each other");
        check(!sim.Apply(attacker.Id,attacker.Revision,"attack",ally.Id,"test",true),"model attack against a different allied owner is rejected");
        var enemy=sim.Spawn(0,Kind.Infantry,new(32,30));sim.RefreshVision();sim.Tick(1f/30);
        check(enemy.Hp<enemy.MaxHp&&sim.CombatDamage.ContainsKey((2,0)),"third owner attacks and damages a hostile owner");
        sim.Base(1).Hp=0;sim.Tick(1f/30);
        check(!sim.Finished&&!sim.Lifecycle!.IsActive(1)&&sim.Units.Where(u=>u.Team==1).All(u=>!u.Alive&&u.Queue.Count==0),"core loss eliminates only that owner and clears its assets");
        sim.Base(0).Hp=0;sim.Base(2).Hp=0;sim.Tick(1f/30);
        check(sim.Finished&&sim.Winner==3&&sim.Lifecycle!.Outcome==MatchOutcome.Draw,"three-owner final simultaneous core destruction is a draw");
        var ffa=new Simulation(participants:MatchParticipants.FreeForAll(3,false)){ComputerEnabled=false};
        var oldTarget=ffa.EnemyBase(0).Team;ffa.Surrender(oldTarget);
        check(!ffa.Finished&&ffa.EnemyBase(0).Team!=oldTarget&&ffa.EnemyBase(0).Team!=0,"strategic targeting switches to a surviving enemy after elimination");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(ffa.Snapshot())));
        check(restored.Teams.Length==3&&!restored.Lifecycle!.IsActive(oldTarget)&&!restored.Finished&&restored.WorldHash()==ffa.WorldHash(),
            "version 5 save restores three owners, elimination and director state");
        check(SaveGame.Decode(SaveGame.Encode(new Simulation().Snapshot())).Version==4,"classic saves retain version 4 compatibility");
        var shared=new Simulation(participants:new MatchParticipants(config.Players,true)){ComputerEnabled=false};
        check(shared.CanSee(1,shared.Base(2))&&!shared.CanSee(0,shared.Base(2)),"shared alliance vision stays isolated from enemies");
        sim=new Simulation(participants:config){ComputerEnabled=false};
        sim.Spawn(1,Kind.Infantry,sim.RelayPosition);sim.Spawn(2,Kind.Infantry,sim.RelayPosition+new Vector2(.7f,0));
        for(int i=0;i<250;i++)sim.Tick(1f/30);
        check(!sim.RelayContested&&sim.AreAllied(sim.RelayOwner,2)&&sim.InBuildArea(2,sim.RelayPosition),"allied owners cooperate on relay capture and share construction rights");
        var styles=new MatchParticipants(MatchParticipants.FreeForAll(4,false).Players.Select(p=>p with {RuleSet=(RuleSet)p.Id}));
        var styled=new Simulation(participants:styles){Time=100};
        foreach(var player in styles.Players)
        {
            var home=styled.Base(player.Id).Position;
            for(int i=0;i<8;i++)styled.Spawn(player.Id,Kind.Tank,home+new Vector2(2+i%2,i/2));
        }
        styled.TickGroundStandingOrders();
        check(styled.Units.Any(u=>u.Team==1&&u.Action=="advance")&&
            styled.Units.Where(u=>u.Team!=1&&!u.Building&&u.Armed).All(u=>u.Action!="advance"),
            "rush rules launch a real strike group before balanced, counterattack and expansion openings");
        var styledSave=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(styled.Snapshot())));
        check(styledSave.Participants!.Players.Select(p=>p.RuleSet).SequenceEqual(styles.Players.Select(p=>p.RuleSet)),
            "per-owner rule styles survive a multi-participant save");
        for(int count=2;count<=6;count++)
        {
            var world=new Simulation(participants:MatchParticipants.FreeForAll(count,false));
            check(world.Units.Where(u=>u.Kind==Kind.Base).All(u=>world.Terrain(Simulation.Cell(u.Position)))&&
                world.Ores.Count==count*2&&world.Teams.All(e=>e.Credits==1200),$"{count}-owner radial map supplies legal starts and equal opening resources");
            var loaded=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
            check(loaded.WorldHash()==world.WorldHash(),$"{count}-owner new match save round trip preserves world hash");
        }
    }

    public static void Benchmark(SceneTree tree)
    {
        try
        {
            int count=3;
            var arg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--participant-count="));
            if(arg!=null)count=int.Parse(arg.Split('=')[1]);
            bool mixed=OS.GetCmdlineUserArgs().Contains("--mixed-rules");
            bool threeFactions=OS.GetCmdlineUserArgs().Contains("--three-factions");
            var rotationArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--spawn-rotation="));
            int rotation=rotationArg==null?0:int.Parse(rotationArg.Split('=',2)[1]);
            if(rotation<0||rotation>=count)throw new ArgumentOutOfRangeException(nameof(rotation));
            var players=MatchParticipants.FreeForAll(count,false).Players.Select(p=>p with {SpawnSlot=(p.SpawnSlot+rotation)%count}).ToArray();
            if(threeFactions)players=players.Select(p=>p with{Faction=Factions.FromChoice(p.Id%3)}).ToArray();
            var factionArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--participant-factions="));
            if(factionArg!=null)
            {
                var selectedFactions=factionArg.Split('=',2)[1].Split(',').Select(name=>Enum.Parse<Faction>(name,true)).ToArray();
                if(selectedFactions.Length!=count||selectedFactions.Any(f=>!Factions.Playable.Contains(f)))throw new ArgumentException("Expected one playable faction per participant");
                players=players.Select(p=>p with{Faction=selectedFactions[p.Id]}).ToArray();
            }
            var allianceArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--participant-alliance="));
            string alliance=allianceArg?.Split('=',2)[1]??"ffa";
            if(alliance is not ("ffa" or "coalition" or "teams")||alliance=="teams"&&count!=6)throw new ArgumentException("Unsupported alliance fixture");
            if(alliance!="ffa")players=players.Select(p=>p with {AllianceId=alliance=="coalition"?(p.Id==0?0:1):p.Id/3}).ToArray();
            bool sharedVision=OS.GetCmdlineUserArgs().Contains("--shared-alliance-vision");
            bool coastal=OS.GetCmdlineUserArgs().Contains("--coastal-map");
            var ruleArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--participant-rule="));
            RuleSet? fixedRule=ruleArg==null?null:Enum.Parse<RuleSet>(ruleArg.Split('=',2)[1]);
            if(fixedRule!=null&&!Enum.IsDefined(fixedRule.Value))throw new ArgumentOutOfRangeException(nameof(fixedRule));
            var config=new MatchParticipants(fixedRule!=null?players.Select(p=>p with {RuleSet=fixedRule.Value}):mixed?players.Select(p=>p with {RuleSet=(RuleSet)(p.Id%4)}):players,
                sharedAllianceVision:sharedVision,battlefield:coastal?ParticipantMap.TidalRing:ParticipantMap.Convergence);
            bool radial=!OS.GetCmdlineUserArgs().Contains("--legacy-participant-rules");
            bool adaptive=!OS.GetCmdlineUserArgs().Contains("--legacy-participant-layout");
            var sim=new Simulation(participants:config,adaptiveParticipantLayout:adaptive){RadialBuildSites=radial};
            var revisionArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--participant-rules-revision="));
            if(revisionArg!=null)
            {
                int revision=int.Parse(revisionArg.Split('=',2)[1]);
                if(revision<0||revision>24)throw new ArgumentOutOfRangeException(nameof(revision));
                sim.ParticipantRulesRevision=revision;
            }
            string artifactPrefix=ProjectSettings.GlobalizePath($"res://.build-cache/participant-factions-{(threeFactions?3:2)}-{(coastal?"coastal":"ground")}-{count}-rotation-{rotation}-{alliance}-vision-{sharedVision}-rules-{(fixedRule?.ToString()??(mixed?"mixed":"default"))}-revision-{sim.ParticipantRulesRevision}-{Guid.NewGuid():N}");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(artifactPrefix)!);
            bool verifyReplay=OS.GetCmdlineUserArgs().Contains("--verify-participant-replay");
            var log=new ReplayLog{Version=2,CreatedUtc=DateTime.UtcNow.ToString("O"),InitialSnapshot=SaveGame.Encode(sim.Snapshot()),HybridRuleLayer=true};
            sim.Recording=verifyReplay;
            var yards=new System.Collections.Generic.HashSet<int>[count];var ships=new System.Collections.Generic.HashSet<int>[count];
            for(int owner=0;owner<count;owner++){yards[owner]=new();ships[owner]=new();}
            var navalShots=new System.Collections.Generic.HashSet<Shot>();
            var observedSupports=new System.Collections.Generic.HashSet<SupportStrike>();
            var activatedSupports=new System.Collections.Generic.HashSet<SupportStrike>();
            var signalSpires=new System.Collections.Generic.HashSet<int>[count];
            var maximumSignalCharge=new float[count];
            for(int owner=0;owner<count;owner++)signalSpires[owner]=new();
            double suppressedUnitSeconds=0;
            float? firstCombat=null;var firstOwnerCombat=new float?[count];
            float navalDiagnosticAt=0,supportDiagnosticAt=0,focusDiagnosticAt=0;
            bool supportDiagnostics=OS.GetCmdlineUserArgs().Contains("--support-diagnostics");
            float sample=120;
            while(!sim.Finished&&sim.Time<1200)
            {
                if(verifyReplay&&sim.TickIndex%30==0&&(log.Hashes.Count==0||log.Hashes[^1].Tick!=sim.TickIndex))log.Hashes.Add((sim.TickIndex,sim.WorldHash()));
                sim.TickHybridAi();sim.Tick(1f/30);
                if(supportDiagnostics&&sim.Time>=focusDiagnosticAt&&sim.Supports.Any(f=>f.Faction==Faction.Resonance))
                {
                    focusDiagnosticAt=sim.Time+1;
                    GD.Print(JsonSerializer.Serialize(new{result="focus-window",time=sim.Time,
                        fields=sim.Supports.Where(f=>f.Faction==Faction.Resonance).Select(f=>new{owner=f.Team,x=f.Target.X,y=f.Target.Y,f.Activates,operational=sim.SignalSourceOperational(f)}),
                        tanks=sim.Units.Where(t=>t.Alive&&t.Kind is Kind.Tank or Kind.Hornet&&t.Faction==Faction.Resonance).Select(t=>new{
                            kind=t.Kind.ToString(),t.Id,t.Team,t.Hp,t.Cooldown,t.Action,t.Target,x=t.Position.X,y=t.Position.Y,
                            eligible=sim.Units.Where(e=>e.Alive&&sim.CanSee(t.Team,e)&&sim.ResonanceFocusActive(t,e)).Select(e=>new{e.Id,distance=t.Position.DistanceTo(e.Position),line=sim.ClearWeaponLine(t,e)}),
                            inRange=sim.Units.Where(e=>e.Alive&&sim.AreHostile(t.Team,e.Team)&&Combat.CanTarget(t,e)&&sim.CanSee(t.Team,e)&&t.Position.DistanceSquaredTo(e.Position)<=t.Range*t.Range&&sim.ClearWeaponLine(t,e)).OrderBy(e=>t.Position.DistanceSquaredTo(e.Position)).Select(e=>new{e.Id,kind=e.Kind.ToString(),distance=t.Position.DistanceTo(e.Position),focused=sim.ResonanceFocusActive(t,e)})})}));
                }
                foreach(var damage in sim.CombatDamage.Where(d=>d.Value>0))
                {firstCombat??=sim.Time;firstOwnerCombat[damage.Key.Attacker]??=sim.Time;}
                if(supportDiagnostics&&sim.Time>=supportDiagnosticAt)
                {
                    supportDiagnosticAt=sim.Time+10;
                    GD.Print(JsonSerializer.Serialize(new{result="support-diagnostic",time=sim.Time,owners=Enumerable.Range(0,count).Select(owner=>new{
                        owner,faction=sim.Teams[owner].Faction.ToString(),credits=sim.Teams[owner].Credits,efficiency=sim.Efficiency(owner),
                        harvesters=sim.CountWithQueues(owner,Kind.Harvester),refinery=sim.Has(owner,Kind.Refinery),factory=sim.Has(owner,Kind.Factory),
                        mobile=sim.Units.Count(u=>u.Team==owner&&u.Ready&&!u.Building&&u.Armed),
                        composition=sim.Units.Where(u=>u.Team==owner&&u.Alive&&!u.Building).GroupBy(u=>u.Kind).ToDictionary(g=>g.Key.ToString(),g=>g.Count()),
                        vehicleChoice=sim.ComputerVehicleChoice(owner).ToString(),
                        queued=sim.Units.Where(u=>u.Team==owner&&u.Alive).SelectMany(u=>u.Queue).GroupBy(q=>q.Kind).ToDictionary(g=>g.Key.ToString(),g=>g.Count()),
                        target=sim.ComputerSupportTarget(owner)?.Id,
                        defensiveEligible=sim.DefensiveSuppression(owner,sim.ComputerSupportTarget(owner)),
                        supportReserve=sim.ComputerSupportReserve(owner,sim.ComputerSupportTarget(owner)),
                        targetBaseDistance=sim.ComputerSupportTarget(owner) is {} supportUnit?supportUnit.Position.DistanceTo(sim.Base(owner).Position):(float?)null,
                        technologyReserve=sim.ComputerTechnologyReserve(owner),
                        supportReady=sim.Teams[owner].SupportReadyAt,
                        visibleThreats=sim.Units.Count(u=>sim.AreHostile(u.Team,owner)&&u.Ready&&!u.Building&&!u.Airborne&&u.Armed&&sim.CanSee(owner,u))})}));
                }
                if(coastal&&sim.Time>=navalDiagnosticAt)
                {
                    GD.Print(JsonSerializer.Serialize(new{result="naval-diagnostic",time=sim.Time,owners=Enumerable.Range(0,count).Select(owner=>new{owner,credits=sim.Teams[owner].Credits,capacity=sim.NavalCapacityPlan(owner),ready=sim.NavalEconomyReady(owner),reserve=sim.ComputerTechnologyReserve(owner),mobile=sim.ReservedMobileCount(owner),ships=sim.Units.Where(u=>u.Team==owner&&u.Kind==Kind.Tidebreaker).Select(u=>new{u.Id,u.Alive,x=u.Position.X,y=u.Position.Y,u.Action,u.Source,u.Reason,goalX=u.Goal.X,goalY=u.Goal.Y,path=u.Path.Count}),yards=sim.Units.Where(u=>u.Team==owner&&u.Alive&&u.Kind==Kind.Shipyard).Select(u=>new{u.Id,u.Construction,efficiency=sim.BuildingEfficiency(u),queue=u.Queue.Select(q=>new{kind=q.Kind.ToString(),q.Remaining})})})}));
                    navalDiagnosticAt+=15;
                }
                foreach(var field in sim.Supports)
                {
                    observedSupports.Add(field);
                    if(sim.Time>=field.Activates)activatedSupports.Add(field);
                }
                if(sim.Supports.Count>0)
                    suppressedUnitSeconds+=sim.Units.Count(u=>u.Ready&&sim.WeaponRecoveryRate(u)<1)/30.0;
                foreach(var shot in sim.Shots.Where(s=>s.SourceKind==Kind.Tidebreaker))navalShots.Add(shot);
                foreach(var unit in sim.Units)
                {
                    if(unit.Kind==Kind.SignalSpire)
                    {signalSpires[unit.Team].Add(unit.Id);maximumSignalCharge[unit.Team]=Math.Max(maximumSignalCharge[unit.Team],unit.SignalCharge);}
                    if(unit.Kind==Kind.Shipyard&&unit.Ready)yards[unit.Team].Add(unit.Id);
                    if(unit.Kind==Kind.Tidebreaker)ships[unit.Team].Add(unit.Id);
                }
                if(sim.Time>=sample)
                {
                    GD.Print(JsonSerializer.Serialize(new{sample=(int)sample,coastal,mining=sim.Participants!.Players.Select(p=>new{owner=p.Id,slot=p.SpawnSlot,
                        home=new{x=sim.Base(p.Id).Position.X,y=sim.Base(p.Id).Position.Y},
                        ore=new{x=sim.Ores[p.SpawnSlot].Position.X,y=sim.Ores[p.SpawnSlot].Position.Y},
                        refineries=sim.Units.Where(u=>u.Team==p.Id&&u.Kind==Kind.Refinery).Select(u=>new{u.Id,x=u.Position.X,y=u.Position.Y,u.Ready,oreDistance=u.Position.DistanceTo(sim.Ores[p.SpawnSlot].Position)}),
                        miners=sim.Units.Where(u=>u.Team==p.Id&&u.Kind==Kind.Harvester).Select(u=>new{u.Id,x=u.Position.X,y=u.Position.Y,u.Cargo,u.Action,path=u.Path.Count,goalX=u.Goal.X,goalY=u.Goal.Y})}),navy=Enumerable.Range(0,count).Select(id=>new{id,yards=yards[id].Count,ships=ships[id].Count}),owners=sim.Teams.Select((e,id)=>new{id,e.Earned,e.Produced,credits=(int)e.Credits,alive=sim.Lifecycle!.IsActive(id),units=sim.MobileCount(id)}),damage=sim.CombatDamage.Select(p=>new{from=p.Key.Attacker,to=p.Key.Defender,amount=(int)p.Value})}));
                    sample+=120;
                }
            }
            if(!sim.Finished)
            {
                var diagnostic=new{scope="Unfinished participant benchmark; diagnostic snapshot, experimental settings explicit",rotation,radial,
                    snapshot=sim.Snapshot(),units=sim.Units.Where(u=>u.Alive).Select(u=>new{u.Id,u.Team,kind=u.Kind.ToString(),u.Hp,u.Action,u.Target,u.Source,u.Reason,
                        x=u.Position.X,y=u.Position.Y,goalX=u.Goal.X,goalY=u.Goal.Y,path=u.Path.Count,u.RepathAt,u.LockUntil}),
                    damage=sim.CombatDamage.Select(p=>new{from=p.Key.Attacker,to=p.Key.Defender,amount=p.Value})};
                string diagnosticPath=artifactPrefix+"-stall.json";
                System.IO.File.WriteAllText(diagnosticPath,JsonSerializer.Serialize(diagnostic,new JsonSerializerOptions(SaveGame.Options){IgnoreReadOnlyProperties=false}));
                GD.Print(JsonSerializer.Serialize(new{result="participant-stall",path=diagnosticPath}));
            }
            bool economies=sim.Teams.All(e=>e.Earned>0&&e.Produced>0);
            bool fighters=Enumerable.Range(0,count).All(id=>sim.CombatDamage.Any(p=>p.Key.Attacker==id&&p.Key.Defender!=id&&p.Value>0));
            bool noFriendlyDamage=sim.CombatDamage.All(p=>!sim.AreAllied(p.Key.Attacker,p.Key.Defender)||p.Value==0);
            bool allianceWinner=sim.Finished&&sim.Winner>=0&&sim.Winner<count&&sim.Lifecycle!.WinningAlliance==config.Players[sim.Winner].AllianceId;
            GD.Print(JsonSerializer.Serialize(new{result="multi-participant",stationaryArmor=sim.StationaryArmorEnabled,armorPrevented=sim.ArmorPreventedDamage,adaptive,width=sim.Width,height=sim.Height,firstCombat,firstOwnerCombat,count,mixed,threeFactions,factions=config.Players.Select(p=>p.Faction.ToString()),coastal,rotation,radial,alliance,sharedVision,noFriendlyDamage,allianceWinner,fixedRule=fixedRule?.ToString(),navalShots=navalShots.Count,navy=Enumerable.Range(0,count).Select(id=>new{id,yards=yards[id].Count,ships=ships[id].Count}),time=sim.Time,sim.Finished,sim.Winner,economies,fighters,hash=sim.WorldHash()}));
            GD.Print(JsonSerializer.Serialize(new{result="participant-abilities",engineeringResets=sim.EngineeringResets,suppressedUnitSeconds,focusShots=sim.SignalFocusShots,focusRawBonus=sim.SignalFocusRawBonus,raiderShots=sim.RaiderShots,raiderFocusShots=sim.RaiderFocusShots,raiderFocusRawBonus=sim.RaiderFocusRawBonus,fragmentHits=sim.FragmentHits,fragmentDamage=sim.FragmentDamage,orbitDistance=sim.OrbitDistance,mobileRepairDistance=sim.MobileRepairDistance,repairLinkHealing=sim.RepairLinkHealing,repairLinkCredits=sim.RepairLinkCredits,
                owners=config.Players.Select(p=>new{owner=p.Id,faction=p.Faction.ToString(),
                    supportCasts=observedSupports.Count(s=>s.Team==p.Id&&!s.Superweapon),
                    signalStorms=observedSupports.Count(s=>s.Team==p.Id&&s.Superweapon),
                    activatedSignalFields=activatedSupports.Count(s=>s.Team==p.Id&&s.Faction==Faction.Resonance),
                    spires=signalSpires[p.Id].Count,maxCharge=maximumSignalCharge[p.Id]})}));
            if(!noFriendlyDamage||!allianceWinner)throw new Exception("Alliance damage or winner invariant failed.");
            if(!economies||!fighters||!sim.Finished)throw new Exception("Multi-participant full-match acceptance failed; inspect economy, combat and completion.");
            if(coastal&&navalShots.Count==0)throw new Exception("Coastal match ended without observed naval weapon fire.");
            if(verifyReplay)
            {
                sim.Recording=false;
                if(log.Hashes.Count>0&&log.Hashes[^1].Tick==sim.TickIndex)log.Hashes.RemoveAt(log.Hashes.Count-1);
                log.Hashes.Add((sim.TickIndex,sim.WorldHash()));log.Entries=sim.Replay.ToList();
                log.MatchFinished=sim.Finished;log.Winner=sim.Winner;log.FinalTicks=sim.TickIndex;log.EndReason=sim.EndReason;
                string path=artifactPrefix+"-replay.json";
                ReplayIO.Save(log,path);var loaded=ReplayIO.Load(path);
                if(ReplayIO.MapName(loaded)!=sim.Map.Name)throw new Exception("Replay map name does not match the recorded battlefield");
                var replay=new ReplaySession(loaded);
                while(!replay.Finished)replay.Step();
                if(!replay.Verified||replay.Sim.WorldHash()!=sim.WorldHash()||replay.Sim.Winner!=sim.Winner||!replay.Sim.Water.SetEquals(sim.Water))
                    throw new Exception("Full participant replay mismatch: "+replay.Status);
                GD.Print(JsonSerializer.Serialize(new{result="participant-replay",count,coastal,samples=log.Hashes.Count,ticks=sim.TickIndex,hash=sim.WorldHash(),path}));
                GD.Print("PARTICIPANT_FULL_REPLAY_OK");
            }
            GD.Print("MULTI_PARTICIPANT_OK");tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
}
