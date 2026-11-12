// Tests.cs — 汇集规则回归测试并输出成功数量与失败状态。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>开发自检总入口；依次运行套件并把断言失败转成进程退出结果。</summary>
public static class Tests
{
    /// <summary>依次运行登记的回归套件，统计断言结果并设置场景树退出状态；live 控制额外的真实服务检查。</summary>
    public static async Task Run(SceneTree tree,bool live)
    {
        int count=0,failures=0;
        // --collect-failures reports every failing check and aborted suite instead of stopping at the first one,
        // for changes that are expected to move many assertions at once. The run still exits non-zero.
        bool collect=OS.GetCmdlineUserArgs().Contains("--collect-failures");
        void Check(bool ok,string name){if(!ok){if(!collect)throw new Exception(name);failures++;GD.Print("FAILCHECK "+name);return;}count++;GD.Print("PASS "+name);}
        void Suite(string name,Action run){if(!collect){run();return;}try{run();}catch(Exception error){failures++;GD.Print($"SUITE_ABORT {name}: {error.Message.Split('\n')[0]} @ {error.StackTrace?.Split('\n').FirstOrDefault(l=>l.Contains("Tests.cs")||l.Contains("Tests/"))?.Trim()}");}}
        async Task SuiteAsync(string name,Func<Task> run){if(!collect){await run();return;}try{await run();}catch(Exception error){failures++;GD.Print($"SUITE_ABORT {name}: {error.Message.Split('\n')[0]}");}}
        void Step(Simulation sim,float seconds){for(int i=0;i<(int)(seconds*30);i++)sim.Tick(1f/30);}
        try
        {
            Suite("PatrolTests",()=>PatrolTests.Run(Check));
            Suite("CrushTests",()=>CrushTests.Run(Check));
            Suite("PersonalityTests",()=>PersonalityTests.Run(Check));
            Suite("GunboatTests",()=>GunboatTests.Run(Check));
            Suite("BattleUsabilityTests",()=>BattleUsabilityTests.Run(Check));
            Suite("ResponsiveMovementTests",()=>ResponsiveMovementTests.Run(Check));
            Suite("ReadyStructureTests",()=>ReadyStructureTests.Run(Check));
            Suite("VeterancyTests",()=>VeterancyTests.Run(Check));
            Suite("FocusedOrderTests",()=>FocusedOrderTests.Run(Check));
            Suite("MovementFeelTests",()=>MovementFeelTests.Run(Check));
            Suite("MovementRecoveryTests",()=>MovementRecoveryTests.Run(Check));
            Suite("BodySpacingTests",()=>BodySpacingTests.Run(Check));
            Suite("ImpactMaterialTests",()=>ImpactMaterialTests.Run(Check));
            Suite("DirectorProbeTests",()=>DirectorProbeTests.Run(Check));
            Suite("ShapedFootprintTests",()=>ShapedFootprintTests.Run(Check));
            Suite("VoiceSynthesisTests",()=>VoiceSynthesisTests.Run(Check));
            Suite("RadarAndOreTests",()=>RadarAndOreTests.Run(Check));
            Suite("EngineerTests",()=>EngineerTests.Run(Check));
            Suite("CrateTests",()=>CrateTests.Run(Check));
            Suite("WallTests",()=>WallTests.Run(Check));
            Suite("BridgeTests",()=>BridgeTests.Run(Check));
            Suite("CampaignTests",()=>CampaignTests.Run(Check));
            Suite("LocalCounterattackTests",()=>LocalCounterattackTests.Run(Check));
            Suite("MapEditorTests",()=>MapEditorTests.Run(Check));
            await SuiteAsync("MapAiTests",()=>MapAiTests.Run(Check));
            Suite("SnapshotIsolationTests",()=>SnapshotIsolationTests.Run(Check));
            Suite("ComponentBoundaryTests",()=>ComponentBoundaryTests.Run(Check));
            Suite("BattleCommandTests",()=>BattleCommandTests.Run(Check));
            Suite("BattleOrderControllerTests",()=>BattleOrderControllerTests.Run(Check));
            Suite("TrainingScenarioTests",()=>TrainingScenarioTests.Run(Check));
            Suite("BattleSessionTests",()=>BattleSessionTests.Run(Check));
            Suite("ModelDecisionControllerTests",()=>ModelDecisionControllerTests.Run(Check));
            await SuiteAsync("JevTests",()=>JevTests.Run(Check));
            if(OS.GetCmdlineUserArgs().Contains("--jev-only")){GD.Print("TESTS_OK "+count);tree.Quit();return;}
            Suite("OfficeGarrisonTests",()=>OfficeGarrisonTests.Run(Check));
            Suite("ResourceSetupTests",()=>ResourceSetupTests.Run(Check));
            WorldAtlasAudit.Verify();Check(true,"world atlas: twenty large combined-arms maps for 2–6 players");
            Suite("UnitPresenceTests",()=>UnitPresenceTests.Run(Check));
            Suite("PlayerBaseDefenseTests",()=>PlayerBaseDefenseTests.Run(Check));
            Suite("ComputerTechnologyBudgetTests",()=>ComputerTechnologyBudgetTests.Run(Check));
            if(OS.GetCmdlineUserArgs().Contains("--presence-only")){GD.Print("TESTS_OK "+count);tree.Quit();return;}
            Suite("ParticipantLayoutTests",()=>ParticipantLayoutTests.Run(Check));
            var skirmish=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players.Select(p=>p with{Faction=p.Id==0?Faction.Veil:Faction.Bastion}))){ComputerEnabled=false,ParticipantRulesRevision=10};
            skirmish.Rocks.Clear();var skirmisher=skirmish.Spawn(0,Kind.Tank,new Vector2(12,12));var pursuer=skirmish.Spawn(1,Kind.Tank,new Vector2(14,12));skirmish.RefreshVision();
            skirmisher.Action="attack";skirmisher.Cooldown=.8f;float originalGap=skirmisher.Position.DistanceTo(pursuer.Position);
            Check(skirmish.TrySkirmishStep(skirmisher,pursuer,.1f)&&skirmisher.Position.DistanceTo(pursuer.Position)>originalGap,"Veil tank repositions away from close enemy while reloading");
            skirmisher.Action="hold";Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f),"skirmish stance respects explicit hold");
            skirmisher.Action="move";Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f),"skirmish stance leaves manual movement intact");
            skirmisher.Action="attack";skirmish.ParticipantRulesRevision=9;Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f),"archived rules preserve old attack movement");
            skirmish.ParticipantRulesRevision=10;skirmisher.Faction=Faction.Bastion;Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f),"Bastion does not inherit Veil skirmish movement");

            skirmisher.Faction=Faction.Veil;skirmisher.Position=new Vector2(11.55f,12);pursuer.Position=new Vector2(13.55f,12);skirmish.RefreshVision();
            var blockedCell=new Vector2I(11,12);var beforeObstacle=skirmisher.Position;
            skirmish.Rocks.Add(blockedCell);
            Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f)&&skirmisher.Position==beforeObstacle,"skirmish backstep cannot enter rock cell");
            skirmish.Rocks.Remove(blockedCell);skirmish.Water.Add(blockedCell);
            Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f),"ground skirmisher cannot backstep into water");skirmish.Water.Remove(blockedCell);
            var blockingBuilding=skirmish.Spawn(0,Kind.PowerPlant,new Vector2(11,12));
            Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f),"skirmish backstep respects occupied building cell");blockingBuilding.Hp=0;
            skirmisher.Cooldown=.1f;Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f),"tank stops repositioning before weapon reload completes");
            skirmisher.Cooldown=.8f;pursuer.Position=skirmisher.Position+new Vector2(3.5f,0);skirmish.RefreshVision();
            Check(!skirmish.TrySkirmishStep(skirmisher,pursuer,.1f),"tank stops backing away after safe firing separation");
            pursuer.Position=skirmisher.Position+new Vector2(2,0);skirmish.RefreshVision();
            skirmish.Order(skirmisher,"attack",pursuer.Id,pursuer.Position,"Skirmish order",true);
            skirmish.Order(skirmisher,"move",-1,new Vector2(10,15),"Queued followup",true,queue:true);
            var queuedBefore=skirmisher.Orders.Count;var goalBefore=skirmisher.Goal;var revisionBefore=skirmisher.Revision;
            Check(skirmish.TrySkirmishStep(skirmisher,pursuer,.1f)&&skirmisher.Orders.Count==queuedBefore&&skirmisher.Goal==goalBefore&&skirmisher.Revision==revisionBefore,
                "local skirmish movement preserves player queue goal and order revision");
            var skirmishRestored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(skirmish.Snapshot())));
            for(int tick=0;tick<60;tick++){skirmish.Tick(1f/30);skirmishRestored.Tick(1f/30);}
            Check(skirmish.WorldHash()==skirmishRestored.WorldHash(),"skirmish engagement continues identically after save restore");
            Check(skirmish.UnitAbilities(Faction.Veil,Kind.Tank).Contains(Combat.SkirmishDescription)&&StrategyRequestBuilder.Create(skirmish,0).Observation.Contains("Keep distance"),"Veil production capability and strategy describe skirmish behavior");
            skirmish.ParticipantRulesRevision=9;
            Check(skirmish.UnitAbilities(Faction.Veil,Kind.Tank).Length==0&&!StrategyRequestBuilder.Create(skirmish,0).Observation.Contains("Keep distance"),"archived Veil rules never advertise unavailable skirmish behavior");
            var braceWorld=new Simulation(){ComputerEnabled=false};
            var braceTank=braceWorld.Spawn(0,Kind.Tank,new Vector2(10,10));braceTank.Faction=Faction.Bastion;braceTank.BraceTimer=1.5f;
            float braceHp=braceTank.Hp;braceWorld.ApplyDamage(braceTank,20,1,directFire:true);
            Check(MathF.Abs(braceHp-braceTank.Hp-16)<.001f,"Bastion stationed tank reduces direct fire by twenty percent");
            braceHp=braceTank.Hp;braceWorld.ApplyDamage(braceTank,20,1);
            Check(MathF.Abs(braceHp-braceTank.Hp-20)<.001f,"Bastion stationary armor does not reduce area damage");
            braceWorld.Order(braceTank,"move",-1,new Vector2(11,10),"Armor movement",true);braceHp=braceTank.Hp;braceWorld.ApplyDamage(braceTank,20,1,directFire:true);
            Check(MathF.Abs(braceHp-braceTank.Hp-20)<.001f,"moving tank loses stationary armor immediately");
            var braceSave=SaveGame.Decode(SaveGame.Encode(braceWorld.Snapshot()));
            Check(Simulation.Restore(braceSave).StationaryArmorEnabled,"stationary armor rule persists in save");
            braceWorld.MutableUnits.RemoveAll(u=>!u.Building&&u!=braceTank);braceTank.Path.Clear();braceTank.BraceTimer=0;
            braceWorld.Order(braceTank,"hold",-1,braceTank.Position,"Brace timing",true);
            Step(braceWorld,1);
            Check(braceTank.BraceTimer<1.5f,"stationary armor requires full setup time");
            var timing=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(braceWorld.Snapshot())));
            Check(MathF.Abs(timing.Get(braceTank.Id)!.BraceTimer-braceTank.BraceTimer)<.0001f,"partial armor setup survives save/load");
            Step(braceWorld,.6f);
            Check(braceTank.BraceTimer>=1.5f,"stationary armor activates after setup");
            braceWorld.Order(braceTank,"move",-1,braceTank.Position+new Vector2(3,0),"Brace move",true);
            braceWorld.Order(braceTank,"hold",-1,braceTank.Position,"Brace stop",true);
            Check(braceTank.BraceTimer==0,"move then stop cannot retain armor setup");
            var engagement=new Simulation(){ComputerEnabled=false};engagement.MutableUnits.RemoveAll(u=>!u.Building);
            var defender=engagement.Spawn(0,Kind.Tank,new Vector2(12,12));defender.Faction=Faction.Bastion;
            var stationaryTarget=engagement.Spawn(1,Kind.Harvester,new Vector2(15,12));stationaryTarget.Hp=10000;
            engagement.Order(stationaryTarget,"hold",-1,stationaryTarget.Position,"Armor engagement",true);
            engagement.Order(defender,"advance",-1,new Vector2(22,12),"Armor engagement",true);engagement.RefreshVision();
            Step(engagement,2);
            Check(defender.Path.Count>0&&engagement.StationaryArmored(defender),"tank stopped to fight braces even with retained attack-move route");
            var abilityWorld=new Simulation(participants:MatchParticipants.FreeForAll(3,true)){ComputerEnabled=false};
            abilityWorld.Teams[0].Faction=Faction.Bastion;
            Check(StrategyRequestBuilder.Create(abilityWorld,0).Observation.Contains("Stationary armor"),"strategic model receives actual stationary armor capability");
            abilityWorld.StationaryArmorEnabled=false;
            Check(!StrategyRequestBuilder.Create(abilityWorld,0).Observation.Contains("Stationary armor"),"old combat rules do not advertise unavailable armor");
            var pathSave=new Simulation(){ComputerEnabled=false};
            for(int i=0;i<24;i++)
            {
                var mover=pathSave.Spawn(0,Kind.Tank,new Vector2(10+i%4,10+i/4));
                pathSave.Order(mover,"move",-1,new Vector2(25,25),"Save path burst",true);
            }
            Check(pathSave.PendingRepaths>0,"save fixture has deferred path requests");
            var pathRestored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(pathSave.Snapshot())));
            Check(pathRestored.PendingRepaths==pathSave.PendingRepaths,"save restores pending path queue");
            bool pathsMatch=true;
            for(int tick=0;tick<90;tick++){pathSave.Tick(1f/30);pathRestored.Tick(1f/30);pathsMatch&=pathSave.WorldHash()==pathRestored.WorldHash();}
            Check(pathsMatch,"saved deferred paths preserve ninety simulation ticks");
            var growth=new Simulation(participants:MatchParticipants.FreeForAll(3,true)){ComputerEnabled=false};
            var anchor=growth.Base(0).Position+new Vector2(7,0);var frontier=anchor+new Vector2(4,0);
            var growthBuilding=growth.Spawn(0,Kind.PowerPlant,anchor);growthBuilding.Construction=10;
            Check(!growth.InBuildArea(0,frontier),"unfinished structure does not extend construction area");
            growthBuilding.Construction=0;
            // The bound moves with StructureBuildRadius: a completed structure reaches 14 tiles and no
            // further, which is what keeps a chain of buildings a chain rather than one giant area.
            Check(growth.InBuildArea(0,frontier)&&!growth.InBuildArea(0,anchor+new Vector2(Simulation.StructureBuildRadius+.1f,0)),"completed structure adds bounded construction radius");
            Check(!growth.InBuildArea(1,frontier),"enemy structures do not extend construction area");
            var wideSite=anchor+new Vector2(12,0);
            Check(growth.InBuildArea(0,wideSite),"completed structure now reaches a site twelve tiles away");
            var oldRadius=growth.Snapshot();oldRadius.WideConstructionArea=false;
            Check(!Simulation.Restore(SaveGame.Decode(SaveGame.Encode(oldRadius))).InBuildArea(0,wideSite),"recorded old construction radius remains reproducible");
            Check(Simulation.Restore(SaveGame.Decode(SaveGame.Encode(growth.Snapshot()))).InBuildArea(0,wideSite),"wide construction radius survives snapshot round trip");
            var nextBuilding=growth.Spawn(0,Kind.PowerPlant,frontier);nextBuilding.Construction=0;
            Check(growth.InBuildArea(0,frontier+new Vector2(4,0)),"completed buildings extend construction area in a chain");
            nextBuilding.Hp=0;growthBuilding.Hp=0;
            Check(!growth.InBuildArea(0,frontier),"destroyed buildings remove their construction radius");
            growthBuilding.Hp=growthBuilding.MaxHp;
            Check(Simulation.Restore(SaveGame.Decode(SaveGame.Encode(growth.Snapshot()))).InBuildArea(0,frontier),"expanding construction survives save and restore");
            var spacious=new Simulation(){ComputerEnabled=false};
            spacious.Rocks.Clear();spacious.Ores.Clear();spacious.MutableUnits.RemoveAll(u=>!u.Building);
            spacious.Base(0).Position=new Vector2(4,10);
            spacious.Spawn(0,Kind.PowerPlant,new Vector2(10,10)).Construction=0;
            spacious.Teams[0].Credits=2000;
            var spaciousSite=new Vector2(22,10);spacious.RefreshVision();
            Check(spacious.CanBuild(0,Kind.PowerPlant,spaciousSite).Contains("Scout"),"wide construction still requires scouting outside home sector");
            spacious.Spawn(0,Kind.Infantry,spaciousSite+Vector2.Down*2);spacious.RefreshVision();
            int spaciousCount=spacious.Units.Count;float spaciousCredits=spacious.Teams[0].Credits;
            Check(spacious.Build(0,Kind.PowerPlant,spaciousSite,out _)&&spacious.Units.Count==spaciousCount+1&&spacious.Teams[0].Credits==spaciousCredits-Content.Get(Kind.PowerPlant).Cost,"actual paid construction succeeds twelve tiles from a completed building");
            var legacyGrowth=growth.Snapshot();legacyGrowth.ExpandingBuildArea=false;
            Check(!Simulation.Restore(legacyGrowth).InBuildArea(0,frontier),"archived construction rule remains reproducible");
            var recoverySnapshot=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--economy-recovery-snapshot="));
            if(recoverySnapshot!=null){EconomyRecoverySnapshotAudit.Run(Check,recoverySnapshot["--economy-recovery-snapshot=".Length..]);GD.Print($"ECONOMY_RECOVERY_SNAPSHOT_OK {count}");tree.Quit();return;}
            if(OS.GetCmdlineUserArgs().Contains("--provider-live")){await ModelProviderTests.RunLive(Check);GD.Print($"PROVIDER_LIVE_OK {count}");tree.Quit();return;}
            if(OS.GetCmdlineUserArgs().Contains("--expansion-only")){ExpansionRecoveryTests.Run(Check);GD.Print($"EXPANSION_TESTS_OK {count}");tree.Quit();return;}
            if(OS.GetCmdlineUserArgs().Contains("--traffic-only")){MiningTrafficTests.Run(Check);GD.Print($"TRAFFIC_TESTS_OK {count}");tree.Quit();return;}
            foreach(int orbitRevision in new[]{13,14})
            {
                var orbitSetup=new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players.Select(p=>p with{Faction=p.Id==0?Faction.Veil:Faction.Bastion}));
                var orbit=new Simulation(participants:orbitSetup){ComputerEnabled=false,ParticipantRulesRevision=orbitRevision};
                orbit.Rocks.Clear();orbit.MutableUnits.RemoveAll(u=>!u.Building);
                var raider=orbit.Spawn(0,Kind.Hornet,new(12,12));var victim=orbit.Spawn(1,Kind.Harvester,new(14,12));
                orbit.Order(victim,"hold",-1,victim.Position,"Orbit target",true);
                orbit.Order(raider,"attack",victim.Id,victim.Position,"Orbit audit",true);orbit.RefreshVision();
                var start=raider.Position;int orbitOrderRevision=raider.Revision;var goal=raider.Goal;
                var restoredOrbit=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(orbit.Snapshot())));
                for(int tick=0;tick<60;tick++){orbit.Tick(1f/30);restoredOrbit.Tick(1f/30);}
                Check(victim.Hp<victim.MaxHp&&(raider.Position.DistanceTo(start)>.1f)==(orbitRevision>=14),"Veil aircraft fires while circling only under new rules");
                Check(Math.Abs(raider.Position.DistanceTo(victim.Position)-2)<.01f,"orbit fire keeps target distance");
                Check(raider.Revision==orbitOrderRevision&&raider.Goal==goal&&orbit.WorldHash()==restoredOrbit.WorldHash(),"orbit fire preserves orders and saved deterministic movement");
                if(orbitRevision<14)continue;
                foreach(var action in new[]{"hold","move","retreat"})
                {raider.Action=action;raider.Cooldown=1;Check(!orbit.TryOrbitFireStep(raider,victim,.1f),"orbit fire respects hold movement and retreat");}
                raider.Action="attack";raider.Faction=Faction.Bastion;
                Check(!orbit.TryOrbitFireStep(raider,victim,.1f),"Bastion aircraft does not inherit Veil orbit fire");
            }
            var fastWorld=new Simulation(participants:MatchParticipants.FreeForAll(3,true)){ComputerEnabled=false};
            var fastReplay=new ReplayLog{Version=2,InitialSnapshot=SaveGame.Encode(fastWorld.Snapshot())};
            var fastPlayback=ReplayRunner.CreateWorld(fastReplay);
            fastWorld.Recording=true;
            Check(fastWorld.ExecuteSuperCommand(" /FaSt ",0)&&fastWorld.FastProduction&&!fastWorld.ExecuteSuperCommand("/fast",1),"fast toggle accepts local player only");
            foreach(var entry in fastWorld.Replay)ReplayRunner.ApplyEntry(fastPlayback,entry);
            Check(fastPlayback.WorldHash()==fastWorld.WorldHash(),"fast toggle replay preserves state hash");
            Check(Simulation.Restore(SaveGame.Decode(SaveGame.Encode(fastWorld.Snapshot()))).FastProduction,"fast mode survives save/load");
            var fastBuilding=fastWorld.Spawn(0,Kind.PowerPlant,fastWorld.Base(0).Position+new Vector2(3,0));fastBuilding.Construction=10;
            var slowBuilding=fastWorld.Spawn(1,Kind.PowerPlant,fastWorld.Base(1).Position+new Vector2(3,0));slowBuilding.Construction=10;
            var fastProducer=fastWorld.Base(0);var slowProducer=fastWorld.Base(1);
            fastProducer.Queue.Add(new(Kind.Harvester));slowProducer.Queue.Add(new(Kind.Harvester));
            float slowRemaining=slowProducer.Queue[0].Remaining;
            fastWorld.Tick(1f/30);
            Check(fastBuilding.Ready&&slowBuilding.Construction>9,"fast completes player construction without speeding computer construction");
            Check(fastProducer.Queue.Count==0&&slowProducer.Queue.Count==1&&slowProducer.Queue[0].Remaining>slowRemaining-1,"fast completes player production without speeding computer production");
            Check(fastWorld.ExecuteSuperCommand("/fast",0)&&!fastWorld.FastProduction,"fast command toggles off");
            var moneyWorld=new Simulation(participants:MatchParticipants.FreeForAll(3,true));
            var moneyReplay=new ReplayLog{Version=2,InitialSnapshot=SaveGame.Encode(moneyWorld.Snapshot())};
            var moneyPlayback=ReplayRunner.CreateWorld(moneyReplay);float beforeMoney=moneyWorld.Teams[0].Credits;
            moneyWorld.Recording=true;
            Check(moneyWorld.ExecuteSuperCommand(" /MoNeY ",0)&&moneyWorld.Teams[0].Credits==beforeMoney+10000,"money command adds 10000 and accepts case/whitespace");
            Check(!moneyWorld.ExecuteSuperCommand("/money 5",0)&&!moneyWorld.ExecuteSuperCommand("/money",1)&&moneyWorld.Teams[0].Credits==beforeMoney+10000,"money command rejects unknown arguments and computer owners");
            foreach(var entry in moneyWorld.Replay)ReplayRunner.ApplyEntry(moneyPlayback,entry);
            Check(moneyWorld.Replay.Count==1&&moneyPlayback.WorldHash()==moneyWorld.WorldHash(),"money command replay preserves the credited world");
            Check(Simulation.Restore(SaveGame.Decode(SaveGame.Encode(moneyWorld.Snapshot()))).Teams[0].Credits==beforeMoney+10000,"money command balance survives save/load");
            Check(moneyWorld.ExecuteSuperCommand("/money",0)&&moneyWorld.Teams[0].Credits==beforeMoney+20000,"money command can be repeated");
            Check(SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,false,0,Photon:true))=="photon","Photon beams select distinct audio");
            Check(SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,false,0,Photon:true,PhotonLink:true))==null,"Photon contributors do not multiply firing cues");
            Check(SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,true,0))=="repair","Repair does not sound like production completion");
            Check(SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,false,0,FromAir:true))=="airshot","Airborne guns select shorter firing audio");
            Check(!SoundSynthesis.Pcm("photon").SequenceEqual(SoundSynthesis.Pcm("shot"))&&!SoundSynthesis.Pcm("repair").SequenceEqual(SoundSynthesis.Pcm("ready")),"Distinct combat cues have distinct PCM");
            Check(SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,false,0,SourceKind:Kind.Tank))=="cannon"&&
                SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,false,0,SourceKind:Kind.Harvester))=="rifle"&&
                SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,false,0,SourceKind:Kind.Artillery))=="arty"&&
                SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,false,0,SourceKind:Kind.Sentinel))=="aa"&&
                SoundSynthesis.ShotCue(new Shot(Vector2.Zero,Vector2.One,false,0,SourceKind:Kind.Tidebreaker))=="naval",
                "Weapon classes map to distinct firing cues instead of one generic shot");
            Check(new[]{"cannon","rifle","rocket","drone_gun","aa","pd","naval","missile","arty","incoming","explosion","explosion_big"}
                .All(cue=>SoundSynthesis.Pcm(cue).Length>0)&&SoundSynthesis.Pcm("explosion_big").Length>SoundSynthesis.Pcm("explosion").Length,
                "Shell launches, incoming warnings and impacts carry their own samples");
            Suite("MatchParticipantsTests",()=>MatchParticipantsTests.Run(Check));
            Suite("ParticipantSimulationTests",()=>ParticipantSimulationTests.Run(Check));
            await SuiteAsync("ParticipantModelTests",()=>ParticipantModelTests.Run(Check));
            await SuiteAsync("ParticipantProfileTransactionTests",()=>ParticipantProfileTransactionTests.Run(Check));
            Suite("ParticipantReplayTests",()=>ParticipantReplayTests.Run(Check));
            Suite("ExpansionRecoveryTests",()=>ExpansionRecoveryTests.Run(Check));
            Suite("ExhaustedEconomyTests",()=>ExhaustedEconomyTests.Run(Check));
            Suite("CombatLayerTests",()=>CombatLayerTests.Run(Check));
            Suite("SwarmProductionTests",()=>SwarmProductionTests.Run(Check));
            Suite("AirWarfareTests",()=>AirWarfareTests.Run(Check));
            Suite("AirFormationTests",()=>AirFormationTests.Run(Check));
            Suite("HornetTests",()=>HornetTests.Run(Check));
            Suite("InterceptorTests",()=>InterceptorTests.Run(Check));
            Suite("NavalTests",()=>NavalTests.Run(Check));
            Suite("ModernFactionTests",()=>ModernFactionTests.Run(Check));
            Suite("SignalSuppressionTests",()=>SignalSuppressionTests.Run(Check));
            Suite("SignalSuperweaponTests",()=>SignalSuperweaponTests.Run(Check));
            Suite("NavalRepairTests",()=>NavalRepairTests.Run(Check));
            Suite("ComputerNavyTests",()=>ComputerNavyTests.Run(Check));
            Suite("CoastalBuildSpaceTests",()=>CoastalBuildSpaceTests.Run(Check));
            Suite("ComputerMiningTests",()=>ComputerMiningTests.Run(Check));
            Suite("MiningProductionTests",()=>MiningProductionTests.Run(Check));
            Suite("RefineryRallyTests",()=>RefineryRallyTests.Run(Check));
            Suite("ProductionRallyTests",()=>ProductionRallyTests.Run(Check));
            Suite("ComputerAirDefenseBudgetTests",()=>ComputerAirDefenseBudgetTests.Run(Check));
            Suite("AirDefensePlacementTests",()=>AirDefensePlacementTests.Run(Check));
            Suite("BuildingClearanceTests",()=>BuildingClearanceTests.Run(Check));
            Suite("CruiseMissileTests",()=>CruiseMissileTests.Run(Check));
            Suite("MissileDefenseTests",()=>MissileDefenseTests.Run(Check));
            Suite("ComputerMissileDefenseTests",()=>ComputerMissileDefenseTests.Run(Check));
            Suite("MissileStandingOrdersTests",()=>MissileStandingOrdersTests.Run(Check));
            Suite("ComputerMissileTests",()=>ComputerMissileTests.Run(Check));
            Suite("ScoutStandingOrdersTests",()=>ScoutStandingOrdersTests.Run(Check));
            Suite("HybridAiTests",()=>HybridAiTests.Run(Check));
            Suite("ModelMiningRecoveryTests",()=>ModelMiningRecoveryTests.Run(Check));
            await SuiteAsync("ModelProviderTests",()=>ModelProviderTests.Run(Check));
            Suite("ArtilleryTargetingTests",()=>ArtilleryTargetingTests.Run(Check));
            Suite("BlockedAdvanceTests",()=>BlockedAdvanceTests.Run(Check));
            Suite("RepairStandingOrdersTests",()=>RepairStandingOrdersTests.Run(Check));
            Suite("QueueOrderTests",()=>QueueOrderTests.Run(Check));
            Suite("ReplayTests",()=>ReplayTests.Run(Check));
            Suite("PathBurstTests",()=>PathBurstTests.Run(Check));
            Suite("ReplayFileTests",()=>ReplayFileTests.Run(Check));
            Suite("PlateauTests",()=>PlateauTests.Run(Check));
            Suite("HierarchicalPathTests",()=>HierarchicalPathTests.Run(Check));
            Suite("SkirmishCompareTests",()=>SkirmishCompareTests.Run(Check));
            Suite("ReplayDiffTests",()=>ReplayDiffTests.Run(Check));
            Suite("PlateauAuthoringTests",()=>PlateauAuthoringTests.Run(Check));
            Suite("PreviewTerrainTests",()=>PreviewTerrainTests.Run(Check));
            Suite("LocalizationTests",()=>LocalizationTests.Run(Check));
            Suite("SuperweaponTests",()=>SuperweaponTests.Run(Check));
            Suite("WarheadTests",()=>WarheadTests.Run(Check));
            Suite("ChronoFieldTests",()=>ChronoFieldTests.Run(Check));
            Suite("StrikeAircraftTests",()=>StrikeAircraftTests.Run(Check));
            Suite("ShellEvasionTests",()=>ShellEvasionTests.Run(Check));
            Suite("GroundStandingOrdersTests",()=>GroundStandingOrdersTests.Run(Check));
            Suite("GroundRelayMissionTests",()=>GroundRelayMissionTests.Run(Check));
            Suite("RelayRecoveryBudgetTests",()=>RelayRecoveryBudgetTests.Run(Check));
            Suite("DefenseCoverageTests",()=>DefenseCoverageTests.Run(Check));
            Suite("ArtilleryRallyTests",()=>ArtilleryRallyTests.Run(Check));
            Suite("ExpandedMapTests",()=>ExpandedMapTests.Run(Check));
            Suite("LargeMapTests",()=>LargeMapTests.Run(Check));
            Suite("OreGradeTests",()=>OreGradeTests.Run(Check));
            Suite("PathShapeTests",()=>PathShapeTests.Run(Check));
            Suite("ComputerMedicalSupportTests",()=>ComputerMedicalSupportTests.Run(Check));
            Suite("RepairLinkTests",()=>RepairLinkTests.Run(Check));
            Suite("MiningTrafficTests",()=>MiningTrafficTests.Run(Check));
            Suite("ComputerBaseDefenseTests",()=>ComputerBaseDefenseTests.Run(Check));
            Suite("GroundRecoveryTests",()=>GroundRecoveryTests.Run(Check));
            Suite("BuildingApproachTests",()=>BuildingApproachTests.Run(Check));
            Suite("PhotonArrayTests",()=>PhotonArrayTests.Run(Check));
            Suite("PhotonCooperationTests",()=>PhotonCooperationTests.Run(Check));
            Suite("DroneServiceTests",()=>DroneServiceTests.Run(Check));
            Suite("BlackoutPowerTests",()=>BlackoutPowerTests.Run(Check));
            Suite("ComputerSupportTests",()=>ComputerSupportTests.Run(Check));
            Suite("SaveBackupTests",()=>SaveBackupTests.Run(Check));
            Suite("CoreAlertTests",()=>CoreAlertTests.Run(Check));
            Suite("DefenseGuidanceTests",()=>DefenseGuidanceTests.Run(Check));
            var s=new Simulation(expandedMap:false){ComputerEnabled=false};
            Check(s.Teams[0].Credits==1200&&s.MobileCount(0)==3,"economy start: core, two guards, one harvester, $1200");
            Check(!s.Has(0,Kind.Refinery),"no free starting refinery");
            var guard=s.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
            Check(!s.Apply(guard.Id,guard.Revision,"advance",-1,"rush",true),"AI opening guard task prevents early expedition");
            var miner=s.Units.First(u=>u.Team==0&&u.Kind==Kind.Harvester);
            Check(!s.Apply(miner.Id,miner.Revision,"harvest",10001,"distant",true),"harvester rejects enemy sector outside work radius");
            Check(s.CanBuild(0,Kind.Factory,new(5,13)).Contains("barracks"),"factory prerequisite");
            Check(s.CanBuild(0,Kind.PowerPlant,new(16,10))!="","build radius enforced");
            Check(s.Build(0,Kind.PowerPlant,new(1,13),out _),"place power plant");
            var power=s.Units[^1];Check(s.Teams[0].Credits==1050&&!power.Ready,"construction charges immediately and needs time");
            Check(!s.Walkable(Simulation.Cell(power.Position)),"construction blocks navigation");
            Check(s.CanBuild(0,Kind.PowerPlant,power.Position)!="","overlapping building rejected");
            Step(s,9);Check(power.Ready&&s.Supply(0)==100,"construction completes and supplies power");
            Check(s.Build(0,Kind.Refinery,new(4,6),out _),"place refinery");Step(s,13);
            var refinery=s.Units.Last(u=>u.Kind==Kind.Refinery&&u.Team==0);
            Step(s,35);Check(s.Teams[0].Earned>=160,"harvest, return and deposit credits");
            Check(s.Ores[0].Amount<8000,"ore is finite and extracted");
            Check(s.Build(0,Kind.Barracks,new(5,10),out _),"place barracks");Step(s,11);
            var barracks=s.Units.Last(u=>u.Kind==Kind.Barracks&&u.Team==0);
            float funds=s.Teams[0].Credits;Check(s.Enqueue(0,Kind.Infantry,barracks.Id,out _),"queue infantry");
            Check(s.Teams[0].Credits==funds-70,"unit cost reserved once");
            Check(s.CancelProduction(barracks)&&s.Teams[0].Credits==funds,"queued unit cancellation fully refunds");
            s.Enqueue(0,Kind.Infantry,barracks.Id,out _);int before=s.MobileCount(0);Step(s,7);
            Check(s.MobileCount(0)==before+1&&s.Teams[0].Produced==1,"production spawns mobile unit");
            Check(s.Build(0,Kind.Factory,new(5,13),out _),"factory unlocks after barracks");Step(s,17);
            var factory=s.Units.Last(u=>u.Kind==Kind.Factory&&u.Team==0);
            power.Hp=0;Check(s.Efficiency(0)==.35f,"power loss slows production");
            s.Teams[0].Credits=500;s.Enqueue(0,Kind.Tank,factory.Id,out _);Step(s,5);
            Check(Math.Abs(factory.Queue[0].Remaining-11.25f)<.1f,"low power production rate is 35 percent");
            s.Teams[0].Credits=0;Check(!s.Enqueue(0,Kind.Tank,factory.Id,out _),"insufficient funds rejected");
            s.Teams[0].Credits=500;Check(s.Build(0,Kind.PowerPlant,new(1,13),out _),"destroyed footprint can be rebuilt");
            var unfinished=s.Units[^1];funds=s.Teams[0].Credits;s.CancelBuilding(unfinished,out _);
            Check(!unfinished.Alive&&s.Teams[0].Credits==funds+112.5f,"construction cancellation refunds 75 percent");
            var u=s.Spawn(0,Kind.Tank,new(7,9));var enemy=s.Spawn(1,Kind.Tank,new(17,9));
            Check(!s.Apply(u.Id,u.Revision,"attack",s.Base(0).Id,"invalid",true),"friendly fire order rejected");
            int revision=u.Revision;s.Order(u,"move",-1,new(8,9),"player",true);
            Check(!s.Apply(u.Id,revision,"attack",enemy.Id,"stale",true),"stale inference cannot override player");
            Check(!s.Apply(u.Id,u.Revision,"hold",-1,"locked",true),"active player objective protected");
            Step(s,3);Check(!float.IsPositiveInfinity(u.LockUntil),"movement completion restores autonomous eligibility");
            u.AiLevel=0;Check(!s.Apply(u.Id,u.Revision,"retreat",-1,"basic",true),"basic AI cannot retreat");
            var harvester=s.Units.First(v=>v.Kind==Kind.Harvester&&v.Team==0);
            Check(s.Apply(harvester.Id,harvester.Revision,"harvest",s.Ores[0].Id,"mine",true),"Ollama can assign ore target");
            Check(!s.Apply(u.Id,u.Revision,"harvest",s.Ores[0].Id,"invalid",true),"tank cannot harvest");
            var path=s.FindPath(new(10,3),new(13,3));Check(path.Count>0&&path.All(p=>!s.Rocks.Contains(Simulation.Cell(p))),"path detours around walls");
            var fresh=new Simulation(expandedMap:false){ComputerEnabled=false};foreach(var v in fresh.Units.Where(v=>!v.Building))v.Hp=0;fresh.Tick(.1f);
            Check(!fresh.Finished,"army loss does not end economic match");fresh.Time=500;fresh.Tick(.1f);Check(!fresh.Finished,"no old four-minute timeout");
            fresh.Base(1).Hp=0;fresh.Tick(.1f);Check(fresh.Finished&&fresh.Winner==0,"core destruction settles match");
            float time=fresh.Time;fresh.Tick(1);Check(fresh.Time==time,"settled world freezes");
            var computer=new Simulation(expandedMap:false);Step(computer,150);
            Check(computer.Has(1,Kind.Refinery)&&computer.Has(1,Kind.Barracks)&&computer.Has(1,Kind.Factory),"computer develops complete economic base");
            Check(computer.Teams[1].Earned>0&&computer.Teams[1].Produced>0,"computer earns and recruits using same rules");
            var rocket=new Unit{Kind=Kind.Rocket};var siege=new Unit{Kind=Kind.Artillery};var rifle=new Unit{Kind=Kind.Infantry};var armor=new Unit{Kind=Kind.Tank};
            Check(Combat.Damage(rocket,armor)>Combat.Damage(rocket,rifle)*4,"rockets strongly counter armor");
            Check(Combat.Damage(rifle,rocket)/Combat.Reload(rifle.Kind)>Combat.Damage(rocket,rifle)/Combat.Reload(rocket.Kind),"rifles outperform rockets in infantry duel");
            Check(Combat.Damage(siege,fresh.Base(0))>Combat.Damage(siege,armor)*2,"siege weapon specializes against structures");
            var firing=new Simulation(expandedMap:false){ComputerEnabled=false};foreach(var v in firing.Units.Where(v=>!v.Building))v.Hp=0;
            var gun=firing.Spawn(0,Kind.Artillery,new(6,10));var close=firing.Spawn(1,Kind.Tank,new(7,10));firing.RefreshVision();
            firing.Tick(.1f);Check(close.Hp==close.MaxHp,"siege cannot shoot inside minimum range");
            close.Kind=Kind.Harvester;close.Hp=close.MaxHp;close.Position=new(10,10);firing.RefreshVision();firing.Tick(.1f);
            Check(firing.Shells.Count==0,"siege must deploy before firing");
            Step(firing,1.2f);Check(firing.Shells.Count==1&&close.Hp==close.MaxHp,"siege telegraphs impact before applying damage");
            close.Position=new(10,12);Step(firing,1.3f);Check(close.Hp==close.MaxHp,"moving out of marked area dodges shell");
            firing.Shells.Add(new(0,new(6,10),close.Position,firing.Time,firing.Time+.1f));Step(firing,.2f);
            Check(close.Hp<close.MaxHp,"shell damages targets remaining in impact area");
            firing.Order(gun,"move",-1,new(5,10),"relocate",true);firing.Tick(.1f);Check(gun.Deployed==0,"movement resets siege deployment");
            var relay=new Simulation(expandedMap:false){ComputerEnabled=false};foreach(var v in relay.Units.Where(v=>!v.Building))v.Hp=0;
            var captor=relay.Spawn(0,Kind.Infantry,relay.RelayPosition);
            Check(relay.Apply(captor.Id,captor.Revision,"capture",20000,"secure",true),"infantry accepts relay mission");
            Step(relay,8.2f);Check(relay.RelayOwner==0,"infantry captures after eight seconds");
            captor.Position=new(2,10);relay.RefreshVision();Check(relay.IsVisible(0,new(16,10)),"relay retains central vision after squad leaves");
            var invader=relay.Spawn(1,Kind.Rocket,relay.RelayPosition);captor.Position=relay.RelayPosition;relay.Tick(.1f);
            Check(relay.RelayContested&&relay.RelayProgress==0,"opposing presence contests relay");
            captor.Hp=0;Step(relay,8.2f);Check(relay.RelayOwner==1&&!relay.IsVisible(0,new(16,10)),"recapture transfers vision away from old owner");
            Check(!relay.Apply(invader.Id,invader.Revision,"capture",123,"invalid",true),"invalid relay target rejected");
            var saving=new Simulation(expandedMap:false){ComputerEnabled=false};saving.Teams[0].Credits=2000;
            saving.Build(0,Kind.Barracks,new(5,10),out _);Step(saving,11);var producer=saving.Units.Last(v=>v.Kind==Kind.Barracks);
            saving.Enqueue(0,Kind.Rocket,producer.Id,out _);Step(saving,2);
            var commanded=saving.Units.First(v=>v.Kind==Kind.Infantry&&v.Team==0);saving.Order(commanded,"hold",-1,commanded.Position,"preserve",true);
            saving.Shells.Add(new(1,new(10,10),new(5,10),saving.Time,saving.Time+1.2f));saving.RelayOwner=0;saving.RefreshVision();
            string savedJson=SaveGame.Encode(saving.Snapshot());var restored=Simulation.Restore(SaveGame.Decode(savedJson));
            Check(restored.Time==saving.Time&&restored.Teams[0].Credits==saving.Teams[0].Credits,"save restores time and economy");
            Check(restored.Get(producer.Id)!.Queue.Count==1&&restored.Get(producer.Id)!.Queue[0].Remaining==producer.Queue[0].Remaining,"save restores pending production");
            Check(float.IsPositiveInfinity(restored.Get(commanded.Id)!.LockUntil)&&restored.Get(commanded.Id)!.Revision>commanded.Revision,"save preserves player authority and invalidates old revisions");
            Check(restored.Shells.Count==1&&restored.RelayOwner==0&&restored.IsVisible(0,new(16,10)),"save restores shell and relay vision");
            // Relay overtime: the announced resolution rule for a resource-exhausted stalemate.
            var overtime=new Simulation(expandedMap:false){ComputerEnabled=false,Time=Simulation.OvertimeAnnounceSeconds};
            Check(overtime.OvertimeAnnounced&&!overtime.OvertimeActive,"overtime is announced before it starts");
            float beforeOvertime=overtime.Base(1).Hp;Step(overtime,2);
            Check(!overtime.OvertimeActive&&overtime.Base(1).Hp==beforeOvertime,"a core takes no overtime damage before the threshold");
            overtime.Time=Simulation.OvertimeSeconds;overtime.RelayOwner=0;
            float protectedHp=overtime.Base(0).Hp,exposedHp=overtime.Base(1).Hp;Step(overtime,1);
            Check(overtime.OvertimeActive&&overtime.Base(0).Hp==protectedHp,"holding the relay protects that core from overtime");
            Check(overtime.Base(1).Hp<exposedHp,"a core that does not hold the relay takes overtime damage");
            overtime.RelayOwner=-1;float unclaimedHp=overtime.Base(0).Hp;Step(overtime,1);
            Check(overtime.Base(0).Hp<unclaimedHp,"an unclaimed relay leaves every core exposed so a stalled match can still end");
            Step(saving,5);Step(restored,5);Check(restored.Teams[0].Credits==saving.Teams[0].Credits&&restored.Units.Count==saving.Units.Count,"restored economy continues consistently");
            bool rejected=false;try{SaveGame.Decode(System.Text.RegularExpressions.Regex.Replace(savedJson,"\"Version\": \\d+","\"Version\": 999"));}catch(System.IO.InvalidDataException){rejected=true;}Check(rejected,"unsupported save version rejected");
            bool corrupt=false;try{SaveGame.Decode("{broken");}catch(System.Text.Json.JsonException){corrupt=true;}Check(corrupt,"malformed save rejected");
            var blockedSave=SaveGame.Decode(savedJson);blockedSave.Units.First(v=>v.Id==producer.Id).Queue[0].Remaining=-2;
            Check(SaveGame.Decode(SaveGame.Encode(blockedSave)).Units.First(v=>v.Id==producer.Id).Queue[0].Remaining==-2,"completed blocked production remains loadable");
            var savePath=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ra7-save-test-"+Guid.NewGuid()+".json");
            try{SaveGame.WriteAtomic(savePath,saving.Snapshot());Check(SaveGame.Read(savePath).Time==saving.Time&&!System.IO.File.Exists(savePath+".tmp"),"atomic save can be read without leftover temporary file");}finally{System.IO.File.Delete(savePath);}
            var pcm=SoundSynthesis.Pcm("impact");
            Check(pcm.Length==11024&&pcm.Any(b=>b!=0)&&pcm.SequenceEqual(SoundSynthesis.Pcm("impact")),"original impact audio has deterministic nonempty PCM");
            Check(!SoundSynthesis.Pcm("victory").SequenceEqual(SoundSynthesis.Pcm("defeat")),"victory and defeat have distinct cues");
            var recovery=new Simulation(expandedMap:false){ComputerEnabled=false};var worker=recovery.Units.First(u=>u.Team==0&&u.Kind==Kind.Harvester);
            foreach(var ore in recovery.Ores)ore.Amount=0;recovery.Ores[1].Amount=8000;worker.Position=recovery.Ores[0].Position;recovery.RefreshVision();worker.Position=new(2,7);recovery.RefreshVision();worker.Cargo=0;worker.Target=-1;recovery.Tick(.1f);
            Check(worker.Path.Count==0&&worker.Reason.Contains("No known ore"),"depleted miners do not navigate to unscouted enemy ore");
            Check(!recovery.AssignMining(worker,recovery.Ores[1].Id,out _),"manual mining cannot target unknown deposit");
            recovery.Teams[0].Credits=1000;recovery.Build(0,Kind.Barracks,new(5,10),out _);Step(recovery,11);var salvage=recovery.Units.Last(u=>u.Kind==Kind.Barracks);recovery.Enqueue(0,Kind.Rocket,salvage.Id,out _);salvage.Hp=salvage.MaxHp*.5f;
            float cash=recovery.Teams[0].Credits;Check(recovery.SellBuilding(salvage,out _)&&recovery.Teams[0].Credits==cash+175&&!salvage.Alive&&salvage.Queue.Count==0,"salvage refunds health-scaled structure and queued unit");
            Check(!recovery.SellBuilding(recovery.Base(0),out _),"core cannot be salvaged");
            var comeback=new Simulation(expandedMap:false);Step(comeback,100);foreach(var lost in comeback.Units.Where(v=>v.Team==1&&v.Kind==Kind.Refinery))lost.Hp=0;comeback.Teams[1].Credits=0;
            Step(comeback,45);Check(comeback.Has(1,Kind.Refinery),"computer salvages military assets to rebuild lost economy");
            var lesson=new TutorialProgress();var learning=new Simulation(expandedMap:false){ComputerEnabled=false};
            lesson.Advance(learning,false,false,false);Check(lesson.Stage==0,"tutorial waits for actual selection");
            lesson.Advance(learning,true,false,false);lesson.Advance(learning,true,false,false);Check(lesson.Stage==1,"tutorial waits for movement");lesson.Advance(learning,true,true,false);
            foreach(var kind in new[]{Kind.PowerPlant,Kind.Refinery,Kind.Barracks,Kind.Factory})learning.Spawn(0,kind,new(5,5));learning.Teams[0].Earned=160;learning.Spawn(0,Kind.Infantry,new(5,8));learning.Spawn(0,Kind.Tank,new(6,8));learning.RelayOwner=0;
            for(int stage=2;stage<10;stage++)lesson.Advance(learning,true,true,false);
            Check(lesson.Stage==10&&!lesson.Complete,"tutorial waits for real AI delegation after economy steps");lesson.Advance(learning,true,true,true);Check(lesson.Complete,"tutorial completes after delegation confirmation");
            for(int mapId=0;mapId<Maps.LegacyCount;mapId++)
            {
                var battlefield=new Simulation(mapId,expandedMap:false){ComputerEnabled=false};
                Check(battlefield.Units.All(v=>battlefield.Terrain(Simulation.Cell(v.Position)))&&battlefield.Ores.All(o=>battlefield.Walkable(Simulation.Cell(o.Position))),"map starts and deposits avoid walls: "+Maps.All[mapId].Name);
                for(int side=0;side<2;side++)
                {
                    var scoutUnit=battlefield.Units.First(v=>v.Team==side&&v.Kind==Kind.Infantry);
                    Check(battlefield.FindPath(scoutUnit.Position,battlefield.RelayPosition).Count>0&&battlefield.Ores.All(o=>battlefield.FindPath(scoutUnit.Position,o.Position).Count>0),"map routes reach relay and all ore: "+mapId+" / "+side);
                }
                var routes=new Simulation(mapId,expandedMap:false){ComputerEnabled=false};var routeStart=new Vector2(4,9);var routeEnd=new Vector2(19,9);
                var firstRoute=routes.FindPath(routeStart,routeEnd);foreach(var point in firstRoute.Where(p=>p!=routeStart&&p!=routeEnd))routes.Rocks.Add(Simulation.Cell(point));
                Check(firstRoute.Count>0&&routes.FindPath(routeStart,routeEnd).Count>0,"alternative invasion route exists: "+mapId);
                var roundTrip=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(battlefield.Snapshot())));
                Check(roundTrip.MapIndex==mapId&&roundTrip.Rocks.SetEquals(battlefield.Rocks)&&roundTrip.Ores.Select(o=>o.Position).SequenceEqual(battlefield.Ores.Select(o=>o.Position)),"map layout survives save/load: "+mapId);
                battlefield.ComputerEnabled=true;Step(battlefield,150);Check(battlefield.Has(1,Kind.Factory)&&battlefield.Teams[1].Earned>0,"computer economy develops on map: "+mapId);
            }
            Check(!Maps.All[0].Rocks.SequenceEqual(Maps.All[1].Rocks),"maps have different navigable layouts");
            var bastion=new Simulation(0,Faction.Bastion,Faction.Veil,expandedMap:false){ComputerEnabled=false};
            var heavy=bastion.Spawn(0,Kind.Tank,new(5,10));var fast=bastion.Spawn(1,Kind.Tank,new(15,10));
            Check(heavy.MaxHp>fast.MaxHp&&fast.Speed>heavy.Speed,"factions trade armor against mobility");
            bastion.Time=100;bastion.Teams[0].Credits=1000;var battery=bastion.Spawn(0,Kind.Factory,new(4,13));bastion.Spawn(0,Kind.PowerPlant,new(2,15));bastion.RefreshVision();
            Check(!bastion.CastSupport(0,bastion.Base(1).Position,out _),"support cannot target hidden terrain");
            var spotter=bastion.Spawn(0,Kind.Infantry,new(17,10));bastion.RefreshVision();
            Check(bastion.CastSupport(0,bastion.Base(1).Position,out _)&&bastion.Teams[0].Credits==600,"support charges once and schedules warning");
            Check(!bastion.CastSupport(0,bastion.Base(1).Position,out _),"support cooldown rejects repeated casts");
            var pendingSupport=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(bastion.Snapshot())));
            Check(pendingSupport.Supports.Count==1&&pendingSupport.Teams[0].SupportReadyAt==bastion.Teams[0].SupportReadyAt,"pending support and cooldown survive save/load");
            Step(pendingSupport,4);Check(pendingSupport.Supports.Count==0&&pendingSupport.Base(1).Hp<pendingSupport.Base(1).MaxHp,"restored support activates once");
            float coreHp=bastion.Base(1).Hp;Step(bastion,2);Check(bastion.Base(1).Hp==coreHp,"support warning precedes damage");
            Step(bastion,2);Check(bastion.Base(1).Hp<coreHp,"bastion pulse damages marked structures");
            var veil=new Simulation(0,Faction.Veil,Faction.Bastion,expandedMap:false){ComputerEnabled=false,Time=100};veil.Teams[0].Credits=1000;var source=veil.Spawn(0,Kind.Factory,new(4,13));veil.Spawn(0,Kind.PowerPlant,new(2,15));veil.Spawn(0,Kind.Infantry,new(17,10));veil.RefreshVision();
            Check(veil.CastSupport(0,veil.Base(1).Position,out _),"veil can call blackout");Step(veil,3);Check(veil.BuildingEfficiency(veil.Base(1))==0,"blackout disables affected enemy building");
            var factionSave=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(veil.Snapshot())));Check(factionSave.Teams[0].Faction==Faction.Veil&&factionSave.Base(1).DisabledUntil==veil.Base(1).DisabledUntil,"faction and blackout survive save/load");
            Step(veil,11);Check(veil.BuildingEfficiency(veil.Base(1))>0,"blackout expires automatically");
            veil.Teams[0].SupportReadyAt=0;veil.Teams[0].Credits=1000;veil.RefreshVision();veil.CastSupport(0,new(4,10),out _);source.Hp=0;veil.Tick(.1f);Check(veil.Supports.Count==0,"destroying factory interrupts pending support");
            var expansion=new Simulation(expandedMap:false){ComputerEnabled=false};expansion.Teams[0].Credits=3000;
            var site=new Vector2(14,5);
            Check(expansion.CanBuild(0,Kind.Refinery,site)!="","neutral relay does not permit forward construction");
            expansion.RelayOwner=0;expansion.Spawn(0,Kind.Infantry,new(14,6));expansion.RefreshVision();
            Check(expansion.Build(0,Kind.Refinery,site,out _),"captured relay permits visible forward refinery");
            var forwardRefinery=expansion.Units[^1];var forwardMiner=expansion.Spawn(0,Kind.Harvester,new(14,4));var farOre=expansion.Ores.First(o=>o.Position==new Vector2(15,3));expansion.RefreshVision();
            Check(!expansion.AssignMining(forwardMiner,farOre.Id,out _),"unfinished refinery does not extend mining service");
            Step(expansion,13);expansion.RefreshVision();
            Check(expansion.AssignMining(forwardMiner,farOre.Id,out _),"completed forward refinery unlocks distant known ore");
            float expansionIncome=expansion.Teams[0].Earned;Step(expansion,20);
            Check(expansion.Teams[0].Earned>expansionIncome,"forward mine delivers actual income");
            expansion.RelayOwner=1;
            Check(expansion.InBuildArea(0,site)&&forwardRefinery.Ready&&expansion.InHarvestArea(forwardMiner,farOre.Position),"completed forward refinery retains local construction rights after relay loss");
            var forwardSave=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(expansion.Snapshot())));Check(forwardSave.RelayOwner==1&&forwardSave.Units.Any(u=>u.Kind==Kind.Refinery&&u.Position==site&&u.Ready),"lost-relay forward base persists across save/load");
            forwardRefinery.Hp=0;Check(!expansion.InHarvestArea(forwardMiner,farOre.Position),"destroyed forward refinery removes distant mining service");
            var computerExpansion=new Simulation(expandedMap:false){RelayOwner=1};computerExpansion.Teams[1].Credits=5000;computerExpansion.Spawn(1,Kind.Infantry,new(8,15));computerExpansion.RefreshVision();Step(computerExpansion,150);
            Check(computerExpansion.Units.Count(u=>u.Team==1&&u.Kind==Kind.Refinery&&u.Ready)>=2,"computer invests in a scouted relay expansion");
            var scheduling=new Simulation(expandedMap:false){ComputerEnabled=false,Time=100};
            foreach(var scheduledUnit in scheduling.Units.Where(scheduledUnit=>!scheduledUnit.Building)){scheduledUnit.Source="Ollama";scheduledUnit.LastRequest=99;}
            var urgent=scheduling.Units.First(scheduledUnit=>scheduledUnit.Team==1&&!scheduledUnit.Building);urgent.Hp=1;
            Check(AiScheduling.Next(scheduling)[0].Id==urgent.Id,"wounded unit gets bounded scheduling priority");
            urgent.LockUntil=float.PositiveInfinity;Check(!AiScheduling.Next(scheduling).Contains(urgent),"manual authority excludes urgent unit from inference");
            urgent.LockUntil=0;
            foreach(int team in new[]{0,1})for(int i=0;i<21;i++){var scheduledUnit=scheduling.Spawn(team,Kind.Infantry,new(5+team*10,5));scheduledUnit.Source="Ollama";scheduledUnit.LastRequest=99;}
            var scheduled=new System.Collections.Generic.HashSet<int>();bool safeBatches=true;
            for(int i=0;i<30;i++){var batch=AiScheduling.Next(scheduling);safeBatches&=batch.Length<=4&&batch.Select(scheduledUnit=>scheduledUnit.Team).Distinct().Count()==1;foreach(var scheduledUnit in batch){scheduled.Add(scheduledUnit.Id);scheduledUnit.LastRequest=scheduling.Time;}scheduling.Time+=5;}
            Check(safeBatches&&scheduled.Count==48,"aging scheduler serves both full armies without mixing teams");
            var vision=new Simulation(expandedMap:false){ComputerEnabled=false};
            Check(!vision.CanSee(0,vision.Base(1)),"enemy base starts hidden");
            Check(!vision.IsExplored(0,new Vector2(15,3)),"unscouted expansion starts unknown");
            var scout=vision.Units.First(v=>v.Team==0&&v.Kind==Kind.Infantry);
            scout.Position=new(18,10);vision.RefreshVision();
            Check(vision.CanSee(0,vision.Base(1)),"scouting reveals enemy");
            scout.Position=new(4,9);vision.RefreshVision();
            Check(!vision.CanSee(0,vision.Base(1))&&vision.IsExplored(0,vision.Base(1).Position),"exploration persists while current sight closes");
            scout.Position=new(15,3);vision.RefreshVision();
            var surveyed=vision.Ores.First(o=>o.Position==new Vector2(15,3));
            int remembered=vision.KnownOreAmount(0,surveyed);
            scout.Position=new(4,9);vision.RefreshVision();surveyed.Amount=0;vision.RefreshVision();
            Check(remembered>0&&vision.KnownOreAmount(0,surveyed)==remembered,"hidden resource changes do not leak into intelligence");
            scout.Position=new(15,3);vision.RefreshVision();
            Check(vision.KnownOreAmount(0,surveyed)==0,"rescouting refreshes depleted resource intelligence");
            scout.Position=new(4,9);vision.RefreshVision();
            Check(!vision.ClearShot(new(10,3),new(13,3)),"wall blocks line of fire");
            Check(!vision.Apply(scout.Id,scout.Revision,"attack",vision.Base(1).Id,"unseen",true),"AI cannot target unseen enemies");
            using(var contract=new OllamaBrain())
            {var mixed=await contract.Decide("unused",vision,new[]{scout,vision.Units.First(v=>v.Team==1&&!v.Building)},true,CancellationToken.None);Check(mixed.Error.Contains("Mixed-team"),"mixed-team observation batch rejected before network");}
            var events=new Simulation(expandedMap:false){ComputerEnabled=false,Time=180};var eventGuard=events.Units.First(v=>v.Team==0&&v.Kind==Kind.Infantry);
            events.BeginAiRequest(eventGuard);Check(events.Apply(eventGuard.Id,eventGuard.Revision,"hold",-1,"defend",true)&&events.AiReviewReason(eventGuard)=="","accepted stable mission does not immediately requery model");
            events.Time+=31;Check(events.AiReviewReason(eventGuard)=="Periodic review","unchanged mission still receives periodic review");
            events.BeginAiRequest(eventGuard);int requestRevision=eventGuard.Revision;eventGuard.Hp-=5;events.Apply(eventGuard.Id,requestRevision,"hold",-1,"defend",true);
            Check(events.AiReviewReason(eventGuard)=="Damage received","damage during inference triggers reconsideration after reply");
            events.BeginAiRequest(eventGuard);events.Apply(eventGuard.Id,eventGuard.Revision,"hold",-1,"defend",true);
            var approaching=events.Spawn(1,Kind.Infantry,eventGuard.Position+new Vector2(2,0));events.RefreshVision();Check(events.AiReviewReason(eventGuard)=="Nearby threats changed","new visible nearby threat triggers review");
            events.Order(eventGuard,"hold",-1,eventGuard.Position,"manual",true);Check(events.AiReviewReason(eventGuard)=="","events never override manually held units");
            var eventMiner=events.Units.First(v=>v.Team==0&&v.Kind==Kind.Harvester);events.BeginAiRequest(eventMiner);events.Apply(eventMiner.Id,eventMiner.Revision,"harvest",10000,"mine",true);eventMiner.Cargo=80;
            Check(events.AiReviewReason(eventMiner)=="","routine cargo changes do not cause redundant model calls");
            var refreshed=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(events.Snapshot())));Check(refreshed.AiReviewReason(refreshed.Get(eventMiner.Id)!)!="","load requires a fresh model review instead of stale session cache");
            var observation=BattleObservation.Observe(vision,new[]{scout});
            Check(observation.All(item=>vision.CanSee(scout.Team,vision.Get(item.id)!))&&observation.Length<=30,"world snapshot includes only visible units within its bound");
            using(var packed=System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(BattleObservation.WorldPayload(observation,true))))
            {int rows=0;bool exact=true;foreach(string group in new[]{"allies","enemies"})foreach(var row in packed.RootElement.GetProperty(group).EnumerateArray()){var item=observation.Single(o=>o.id==row[0].GetInt32());rows++;exact&=(group=="allies"?item.team==0:item.team!=0)&&row[1].GetString()==item.role&&row[2].GetInt32()==item.hp&&row[3].GetSingle()==item.x&&row[4].GetSingle()==item.y;}Check(exact&&rows==observation.Length,"compact table preserves every observed field and identity");}
            var crowded=new Simulation(expandedMap:false){ComputerEnabled=false};
            var left=crowded.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
            var right=crowded.Spawn(0,Kind.Tank,new(18,10));
            for(int n=0;n<36;n++)crowded.Spawn(0,Kind.PowerPlant,new(4,4));
            var threatLeft=crowded.Spawn(1,Kind.Infantry,left.Position+new Vector2(1,0));
            var threatRight=crowded.Spawn(1,Kind.Tank,right.Position+new Vector2(1,0));
            crowded.RefreshVision();right.Target=crowded.Base(1).Id;
            var localView=BattleObservation.Observe(crowded,new[]{left,right});
            Check(localView.Length==30&&localView.Select(o=>o.id).Distinct().Count()==30,"crowded observations remain bounded and unique");
            Check(localView.Any(o=>o.id==threatLeft.Id)&&localView.Any(o=>o.id==threatRight.Id),"buildings cannot crowd out threats beside separated batch members");
            Check(localView.Any(o=>o.id==right.Target),"visible current target retained in crowded context");
            Check(BattleObservation.Observe(crowded,Array.Empty<Unit>()).Length==0,"empty observation batch safe");
            var surrender=new Simulation(expandedMap:false){ComputerEnabled=false};float intact=surrender.Base(0).Hp;
            Check(surrender.Surrender(0)&&surrender.Finished&&surrender.Winner==1&&surrender.EndReason=="You surrendered","surrender has an explicit defeat reason");
            surrender.Tick(1);Check(surrender.Time==0&&surrender.Base(0).Hp==intact,"surrender freezes the world without destroying the command core");
            Check(!surrender.Surrender(1)&&surrender.Winner==1,"settled result cannot be overwritten by surrender");
            foreach(var difficulty in Enum.GetValues<OpponentDifficulty>())
            {
                var pressureWorld=new Simulation(expandedMap:false){Difficulty=difficulty};Step(pressureWorld,150);
                Check(pressureWorld.Has(1,Kind.Refinery)&&pressureWorld.Has(1,Kind.Factory)&&pressureWorld.Teams[1].Earned>0,"difficulty builds a funded economy: "+difficulty);
                var pressureCopy=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(pressureWorld.Snapshot())));
                Check(pressureCopy.Difficulty==difficulty,"difficulty survives save roundtrip: "+difficulty);
                GD.Print($"PRESSURE_SAMPLE {difficulty} produced={pressureWorld.Teams[1].Produced} reserved={pressureWorld.ReservedMobileCount(1)} credits={pressureWorld.Teams[1].Credits}");
            }
            var legacySave=System.Text.Json.Nodes.JsonNode.Parse(SaveGame.Encode(new Simulation(expandedMap:false).Snapshot()))!;legacySave.AsObject().Remove("Difficulty");
            Check(SaveGame.Decode(legacySave.ToJsonString()).Difficulty==OpponentDifficulty.Standard,"older saves default to standard difficulty");
            legacySave["Difficulty"]=99;bool invalidDifficulty=false;try{SaveGame.Decode(legacySave.ToJsonString());}catch(System.IO.InvalidDataException){invalidDifficulty=true;}
            Check(invalidDifficulty,"unsupported difficulty rejected without restoring");
            var relaxed=new Simulation(expandedMap:false){Difficulty=OpponentDifficulty.Relaxed,Time=100};relaxed.Teams[1].Credits=5000;
            relaxed.Spawn(1,Kind.Refinery,new(20,13));relaxed.Spawn(1,Kind.Barracks,new(17,13));relaxed.Spawn(1,Kind.Factory,new(17,7));
            while(relaxed.MobileCount(1)<11)relaxed.Spawn(1,Kind.Infantry,new(21,16));
            relaxed.Tick(.1f);Check(relaxed.ReservedMobileCount(1)==12,"relaxed army target includes reserved production across producers");
            var multiRefinery=new Simulation(expandedMap:false){Difficulty=OpponentDifficulty.Veteran,Time=100};multiRefinery.Teams[1].Credits=5000;
            multiRefinery.Spawn(1,Kind.Refinery,new(20,13));multiRefinery.Spawn(1,Kind.Refinery,new(17,13));multiRefinery.Tick(.1f);
            Check(multiRefinery.Units.Where(u=>u.Team==1).Sum(u=>u.Queue.Count(q=>q.Kind==Kind.Harvester))==1,"multiple refineries reserve only the missing harvester");
            var reasons=new Simulation(expandedMap:false){ComputerEnabled=false};var reasonGuard=reasons.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
            Check(!reasons.Apply(reasonGuard.Id,reasonGuard.Revision+1,"hold",-1,"test",true,out var rejectionReason)&&rejectionReason=="Order revision changed","stale reply has distinct diagnostic reason");
            reasons.Order(reasonGuard,"hold",-1,reasonGuard.Position,"manual",true);
            Check(!reasons.Apply(reasonGuard.Id,reasonGuard.Revision,"hold",-1,"test",true,out rejectionReason)&&rejectionReason=="Player control active","manual authority distinguished from model rule failure");
            reasonGuard.LockUntil=0;
            Check(!reasons.Apply(reasonGuard.Id,reasonGuard.Revision,"attack",reasons.Base(1).Id,"test",true,out rejectionReason)&&rejectionReason=="Attack target out of sight","hidden target rejection is distinguishable");
            Check(reasons.Apply(reasonGuard.Id,reasonGuard.Revision,"hold",-1,"test",true,out rejectionReason)&&rejectionReason=="","accepted reply clears rejection diagnostic");
            var churn=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};var waiting=churn.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
            foreach(var unit in churn.Units)unit.LockUntil=float.PositiveInfinity;
            waiting.LockUntil=0;waiting.Source="Ollama";waiting.LastRequest=160;
            bool veteranServed=false;
            for(int round=0;round<12;round++)
            {
                var recruits=Enumerable.Range(0,4).Select(_=>churn.Spawn(1,Kind.Infantry,new(19,9))).ToArray();
                if(round==0)Check(AiScheduling.Age(recruits[0],churn.Time)==0&&AiScheduling.Priority(recruits[0],churn.Time)==12,"new unit receives no pre-birth scheduling age");
                foreach(var unit in AiScheduling.Next(churn)){veteranServed|=unit.Id==waiting.Id;churn.BeginAiRequest(unit);}
                foreach(var recruit in recruits)recruit.Hp=0;churn.Time+=10;
            }
            Check(veteranServed,"continuous fresh replacements cannot starve an older waiting unit");
            var adaptiveWorld=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};
            foreach(var unit in adaptiveWorld.Units)unit.LockUntil=float.PositiveInfinity;
            var ordinary=Enumerable.Range(0,10).Select(_=>adaptiveWorld.Spawn(0,Kind.Infantry,new(3,8))).ToArray();
            Check(AiScheduling.Next(adaptiveWorld,true).Length==8,"adaptive ordinary requests capped at eight");
            var supportSchedule=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};
            foreach(var supportInitialUnit in supportSchedule.Units)supportInitialUnit.LockUntil=float.PositiveInfinity;
            var lineTank=supportSchedule.Spawn(0,Kind.Tank,new(4,8));
            var supportRover=supportSchedule.Spawn(0,Kind.Medic,new(5,8));
            Check(AiScheduling.Next(supportSchedule,true,true).Select(u=>u.Id).SequenceEqual(new[]{lineTank.Id}),"support cohorts preserve oldest combat leader without mixing roles");
            supportSchedule.BeginAiRequest(lineTank);supportSchedule.Time+=5;
            supportRover.SchedulingStartedAt=190;
            Check(AiScheduling.Next(supportSchedule,true,true).Select(u=>u.Id).SequenceEqual(new[]{supportRover.Id}),"support cohort aged rover receives its own request");
            supportRover.LockUntil=float.PositiveInfinity;
            Check(!AiScheduling.Next(supportSchedule,true,true).Contains(supportRover),"support cohort does not take manual rover control");
            var urgentTank=adaptiveWorld.Spawn(0,Kind.Tank,new(16,10));urgentTank.Hp=urgentTank.MaxHp*.2f;
            var enemyThreat=adaptiveWorld.Spawn(1,Kind.Rocket,new(19,10));enemyThreat.LockUntil=float.PositiveInfinity;adaptiveWorld.RefreshVision();
            Check(AiScheduling.Urgent(adaptiveWorld,urgentTank)&&AiScheduling.Next(adaptiveWorld,true).Select(u=>u.Id).SequenceEqual(new[]{urgentTank.Id}),"urgent request excludes ordinary padding and opposing team");
            urgentTank.LockUntil=float.PositiveInfinity;
            Check(!AiScheduling.Next(adaptiveWorld,true).Contains(urgentTank),"adaptive scheduling respects manual control");
            urgentTank.LockUntil=0;enemyThreat.Hp=0;adaptiveWorld.RefreshVision();
            Check(!AiScheduling.Urgent(adaptiveWorld,urgentTank)&&AiScheduling.Next(adaptiveWorld,true).Length==8,"low health without visible weapon coverage does not shrink a batch");
            enemyThreat.Hp=enemyThreat.MaxHp;adaptiveWorld.RefreshVision();ordinary[0].SchedulingStartedAt=0;ordinary[0].LastRequest=0;
            var agedBatch=AiScheduling.Next(adaptiveWorld,true);
            Check(agedBatch.Length==1&&agedBatch[0]==ordinary[0],"older ordinary leader is served before urgency without burying urgent unit");
            ordinary[0].LockUntil=float.PositiveInfinity;
            for(int i=0;i<3;i++){var extra=adaptiveWorld.Spawn(0,Kind.Tank,new(16,10));extra.Hp=extra.MaxHp*.2f;}
            adaptiveWorld.RefreshVision();
            Check(AiScheduling.Next(adaptiveWorld,true).Length==2&&AiScheduling.Next(adaptiveWorld,true).All(u=>AiScheduling.Urgent(adaptiveWorld,u)),"urgent batches cap at two eligible threatened units");
            var schedulingRestore=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(new Simulation(expandedMap:false){Time=300}.Snapshot())));
            Check(schedulingRestore.Units.All(u=>AiScheduling.Age(u,schedulingRestore.Time)==0),"restored units start scheduling age in the new session");
            var roleView=new Simulation(expandedMap:false){ComputerEnabled=false};
            var viewSiege=roleView.Spawn(0,Kind.Artillery,new(16,11));var viewMedic=roleView.Spawn(0,Kind.Medic,new(16,10));
            var woundedTank=roleView.Spawn(0,Kind.Tank,new(17,10));woundedTank.Hp=100;
            for(int i=0;i<35;i++)roleView.Spawn(0,Kind.Infantry,new(16,10));
            roleView.RefreshVision();var roleSnapshot=BattleObservation.Observe(roleView,new[]{viewSiege,viewMedic});
            Check(roleSnapshot.Any(o=>o.id==roleView.Base(1).Id),"crowded artillery observation retains a visible shootable building");
            Check(roleSnapshot.Any(o=>o.id==woundedTank.Id)&&roleSnapshot.Length<=30,"crowded medic observation retains nearby patient within shared bound");
            Check(roleSnapshot.All(o=>roleView.CanSee(0,roleView.Get(o.id)!)),"role relevance never bypasses fog filtering");
            var targetContract=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};var contractUnit=targetContract.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
            foreach(string action in new[]{"hold","advance","retreat"})
            {
                int targetRevision=contractUnit.Revision;
                Check(!targetContract.Apply(contractUnit.Id,targetRevision,action,targetContract.Base(1).Id,"bad",true,out var targetError)&&targetError=="Action requires target -1"&&contractUnit.Revision==targetRevision,"targetless action rejects entity target without mutation: "+action);
                Check(targetContract.Apply(contractUnit.Id,targetRevision,action,-1,"valid",true)&&contractUnit.Target==-1,"targetless action accepts sentinel: "+action);
            }
            var crowd=new Simulation(expandedMap:false){ComputerEnabled=false};
            var held=Enumerable.Range(0,3).Select(_=>crowd.Spawn(0,Kind.Infantry,new(6,9))).ToArray();
            foreach(var unit in held)crowd.Order(unit,"hold",-1,unit.Position,"manual hold",true);
            var heldRevisions=held.Select(u=>u.Revision).ToArray();Step(crowd,3);
            Check(held.SelectMany((a,index)=>held.Skip(index+1).Select(b=>a.Position.DistanceTo(b.Position))).Min()>.45f,"exactly overlapping held units separate");
            Check(held.Select((u,index)=>u.Action=="hold"&&u.Revision==heldRevisions[index]&&float.IsPositiveInfinity(u.LockUntil)).All(v=>v),"crowd separation preserves manual orders and authority");
            Check(held.All(u=>crowd.Walkable(Simulation.Cell(u.Position))),"crowd separation keeps units on walkable cells");
            var formationWorld=new Simulation(expandedMap:false){ComputerEnabled=false};var formationUnits=Enumerable.Range(0,12).Select(n=>formationWorld.Spawn(0,Kind.Infantry,new(3+n%3,3+n/3))).ToArray();
            var formation=formationWorld.FormationSlots(formationUnits,new(7,9));
            Check(formation.Count==12&&formation.Values.Distinct().Count()==12&&formation.Values.All(p=>formationWorld.Walkable(Simulation.Cell(p))),"group orders allocate distinct walkable destinations");
            Check(formation.All(p=>Simulation.Cell(formationWorld.Get(p.Key)!.Position)==Simulation.Cell(p.Value)||formationWorld.FindPath(formationWorld.Get(p.Key)!.Position,p.Value).Count>0),"formation destinations are reachable by their assigned units");
            foreach(var unit in formationUnits)formationWorld.Order(unit,"move",-1,formation[unit.Id],"formation",true);
            Step(formationWorld,25);
            Check(formationUnits.All(u=>u.Path.Count==0&&u.Position.DistanceTo(new Vector2(7,9))<3.5f)&&formationUnits.SelectMany((u,index)=>formationUnits.Skip(index+1).Select(v=>u.Position.DistanceTo(v.Position))).Min()>.6f,"formation completes movement into a compact separated group");
            var crowdedBattery=new Simulation(expandedMap:false){ComputerEnabled=false};
            foreach(var unit in crowdedBattery.Units.Where(u=>!u.Building))unit.Hp=0;
            var crowdGun=crowdedBattery.Spawn(0,Kind.Artillery,new(6,10));
            crowdedBattery.Order(crowdGun,"hold",-1,crowdGun.Position,"crowdGun hold",true);
            for(int n=0;n<8;n++)
            {
                var escort=crowdedBattery.Spawn(0,Kind.Infantry,new(6,10));
                crowdedBattery.Order(escort,"hold",-1,escort.Position,"escort hold",true);
            }
            var batteryTarget=crowdedBattery.Spawn(1,Kind.Refinery,new(10,10));batteryTarget.Hp=10000;
            crowdedBattery.RefreshVision();float firstShell=-1;
            for(int frame=0;frame<600;frame++)
            {
                crowdedBattery.Tick(1f/30);
                if(firstShell<0&&crowdedBattery.Shells.Any(shell=>shell.Team==0))firstShell=crowdedBattery.Time;
            }
            GD.Print($"CROWDED_BATTERY firstShell={firstShell:F2} targetHp={batteryTarget.Hp:F1} deployment={crowdGun.Deployed:F2}");
            Check(firstShell>0&&firstShell<10,"crowded held artillery settles and fires within ten seconds");
            Check(batteryTarget.Hp<10000,"crowded battery group deals actual damage");
            var contractRevisions=new System.Collections.Generic.Dictionary<int,int>{{42,7}};
            var destructionWorld=new Simulation(expandedMap:false){ComputerEnabled=false};
            var casualty=destructionWorld.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
            destructionWorld.ApplyDamage(casualty,1);
            Check(destructionWorld.Destructions.Count==0,"nonfatal damage does not create destruction feedback");
            destructionWorld.ApplyDamage(casualty,casualty.Hp);destructionWorld.ApplyDamage(casualty,100);
            Check(destructionWorld.Destructions.Count==1&&(destructionWorld.Destructions[0].SeenBy&1)!=0,"fatal damage creates one witnessed destruction event");
            var hiddenCasualty=destructionWorld.Units.First(u=>u.Team==1&&u.Kind==Kind.Infantry);
            Array.Clear(destructionWorld.Visible);destructionWorld.ApplyDamage(hiddenCasualty,hiddenCasualty.Hp);
            Check((destructionWorld.Destructions.Last().SeenBy&1)==0,"unseen enemy destruction stays unannounced to the player");
            Step(destructionWorld,2.6f);
            Check(destructionWorld.Destructions.Count==0,"transient destruction events expire during play");
            Check(destructionWorld.BattleScars.Any(e=>e.Id==casualty.Id),"ground casualty leaves a scar after smoke expires");
            Check(destructionWorld.BattleScars.Where(e=>e.Id==hiddenCasualty.Id).All(e=>(e.SeenBy&1)==0),"battle scars preserve destruction visibility");
            destructionWorld.Time+=91;destructionWorld.Tick(.01f);
            Check(destructionWorld.BattleScars.Count==0,"old battle scars expire instead of accumulating indefinitely");
            var threatWorld=new Simulation(expandedMap:false){ComputerEnabled=false};
            foreach(var unit in threatWorld.Units.Where(u=>!u.Building))unit.Hp=0;
            var exposedTank=threatWorld.Spawn(0,Kind.Tank,new(16,10));
            var coveringRocket=threatWorld.Spawn(1,Kind.Rocket,new(19,10));
            threatWorld.Spawn(0,Kind.Rocket,new(19,10));threatWorld.RefreshVision();
            Check(BattleObservation.IncomingThreats(threatWorld,exposedTank)==1&&BattleObservation.HasIncomingThreat(threatWorld,exposedTank),"threat facts count visible hostile weapon coverage only");
            Array.Clear(threatWorld.Visible);
            Check(BattleObservation.IncomingThreats(threatWorld,exposedTank)==0&&!BattleObservation.HasIncomingThreat(threatWorld,exposedTank),"threat facts do not reveal enemies through fog");
            threatWorld.RefreshVision();threatWorld.Rocks.Add(new(18,10));
            Check(BattleObservation.IncomingThreats(threatWorld,exposedTank)==0&&!BattleObservation.HasIncomingThreat(threatWorld,exposedTank),"threat facts respect blocked firing lines");
            threatWorld.Rocks.Remove(new(18,10));coveringRocket.Hp=0;
            var closeArtillery=threatWorld.Spawn(1,Kind.Artillery,new(17,10));threatWorld.RefreshVision();
            Check(BattleObservation.IncomingThreats(threatWorld,exposedTank)==0&&!BattleObservation.HasIncomingThreat(threatWorld,exposedTank),"dead threats and artillery inside minimum range are excluded");
            closeArtillery.Position=new(20,10);threatWorld.RefreshVision();
            Check(BattleObservation.IncomingThreats(threatWorld,exposedTank)==1&&BattleObservation.HasIncomingThreat(threatWorld,exposedTank),"artillery coverage counts within its firing band");
            var keyedOrder=TacticsRequestBuilder.DecodeKeyed("""{"42":{"a":"hold","t":-1}}""",contractRevisions).Single();
            Check(keyedOrder.Id==42&&keyedOrder.Revision==7&&keyedOrder.Action=="hold","keyed output preserves requested unit and revision");
            var levelSchema=System.Text.Json.Nodes.JsonNode.Parse("""{"properties":{"d":{"items":{"properties":{"i":{"type":"integer"},"a":{"enum":["hold","retreat","scout"]},"t":{"type":"integer"}},"required":["i","a","t"]}}}}""")!;
            var scopedSchema=TacticsRequestBuilder.KeyedSchema(TacticsRequestBuilder.ConstrainTargets(levelSchema,true),new[]{42,43},new System.Collections.Generic.HashSet<int>{42});
            Check(!scopedSchema["properties"]!["42"]!.ToJsonString().Contains("retreat")&&scopedSchema["properties"]!["43"]!.ToJsonString().Contains("retreat"),"keyed schema limits retreat per unit AI level without constraining tactical peers");
            Check(scopedSchema["properties"]!["42"]!.ToJsonString().Contains("scout")&&scopedSchema["properties"]!["42"]!.ToJsonString().Contains("hold"),"basic schema preserves multiple model-selected legal actions");
            foreach(string invalid in new[]{"{}","""{"99":{"a":"hold","t":-1}}""","""{"42":{"a":"hold","t":-1},"42":{"a":"retreat","t":-1}}""","""{"42":{"a":"hold","a":"retreat","t":-1}}""","""{"42":{"a":"hold"}}""","""{"042":{"a":"hold","t":-1}}""","""{"42":{"a":"hold","t":-1,"i":99}}"""})
            {bool refused=false;try{TacticsRequestBuilder.DecodeKeyed(invalid,contractRevisions);}catch(System.Text.Json.JsonException){refused=true;}Check(refused,"keyed output rejects missing unknown duplicate or ambiguous fields");}
            var actionOnly=TacticsRequestBuilder.Decode("{\"d\":[{\"i\":42,\"a\":\"hold\",\"t\":-1}]}",contractRevisions,true,false).Single();
            Check(actionOnly.Id==42&&actionOnly.Revision==7&&actionOnly.Action=="hold"&&actionOnly.Reason=="Model-selected action","action-only experiment preserves model identity and action without inventing a rationale");
            var compactOrder=TacticsRequestBuilder.Decode("{\"d\":[{\"i\":42,\"a\":\"hold\",\"t\":-1,\"r\":\"defend\"}]}",contractRevisions,true).Single();
            Check(compactOrder.Id==42&&compactOrder.Revision==7&&compactOrder.Reason=="Defend current position","compact reply preserves identity revision and model reason");
            foreach(var badReply in new[]{"{\"d\":[]}","{\"d\":[{\"i\":99}]}","{\"d\":[{\"i\":42,\"a\":\"hold\",\"t\":-1,\"r\":\"invented\"}]}"})
            {bool refused=false;try{TacticsRequestBuilder.Decode(badReply,contractRevisions,true);}catch(System.Text.Json.JsonException){refused=true;}Check(refused,"malformed compact contract rejected");}
            if(live)
            {
                using var brain=new OllamaBrain();using var ct=new CancellationTokenSource(TimeSpan.FromSeconds(90));
                var models=await brain.Models(ct.Token);Check(models.Contains("qwen2.5:7b"),"local model available");
                var world=new Simulation(expandedMap:false);world.Spawn(0,Kind.Rocket,new(3,8));world.Spawn(0,Kind.Artillery,new(3,11));world.RefreshVision();var batch=world.Units.Where(v=>!v.Building&&v.Team==0).OrderByDescending(v=>v.Kind is Kind.Rocket or Kind.Artillery or Kind.Harvester).Take(4).ToArray();
                var response=await brain.Decide("qwen2.5:7b",world,batch,true,ct.Token);Check(response.Error=="","live structured response: "+response.Error);
                int applied=0;foreach(var d in response.Decisions)if(world.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true))applied++;
                Check(applied==4,"real model gives valid orders including harvester, rocket and siege");GD.Print($"LIVE_OLLAMA seconds={response.Seconds:F2}");
            }
            if(failures>0){GD.PrintErr($"TESTS_FAILED {failures} failing checks or suites, {count} passed");tree.Quit(1);return;}
            GD.Print($"TESTS_OK {count}");tree.Quit();
        }
        catch(Exception e){GD.PrintErr("TESTS_FAILED "+e);tree.Quit(1);}
    }
}
