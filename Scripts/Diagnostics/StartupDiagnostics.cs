// StartupDiagnostics.cs — 解析开发参数并在合适的启动阶段调度测试与审计。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：TryRunPreloadDiagnostics、TryRunLoadedDiagnostics、TryAuditFactionArtLoad。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

// 本分文件负责：解析开发参数并在合适的启动阶段调度测试与审计；与同名 partial 类型共享状态。
public partial class Main
{
    private string? persistenceStage;

    // Run before resources and UI exist. Keep flag precedence stable for existing scripts.
    private bool TryRunPreloadDiagnostics()
    {
        if(OS.GetCmdlineUserArgs().Contains("--ra2-compatibility-audit"))
        {
            SetProcess(false);RedAlert2CompatibilityAudit.Run(GetTree());return true;
        }
        if(OS.GetCmdlineUserArgs().Contains("--formation-command-audit"))
        {
            SetProcess(false);
            try{MovementRecoveryTests.CommandBenchmark();GetTree().Quit();}
            catch(Exception error){GD.PrintErr(error);GetTree().Quit(1);}return true;
        }
        if(OS.GetCmdlineUserArgs().Contains("--movement-recovery-audit"))
        {
            SetProcess(false);
            try{MovementRecoveryTests.Run((ok,name)=>{if(!ok)throw new Exception(name);GD.Print("PASS "+name);});GD.Print("MOVEMENT_RECOVERY_OK");GetTree().Quit();}
            catch(Exception error){GD.PrintErr(error);GetTree().Quit(1);}return true;
        }
        if(OS.GetCmdlineUserArgs().Contains("--brand-data-audit"))
        {
            SetProcess(false);
            try{BrandDataMigration.Audit();GetTree().Quit(0);}
            catch(Exception error){GD.PrintErr(error);GetTree().Quit(1);}
            return true;
        }
        if(OS.GetCmdlineUserArgs().Length==0)BrandDataMigration.CopyLegacyUserData();
        persistenceStage=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--participant-persistence-audit="));
        if(persistenceStage!=null)
        {
            const string root="/private/tmp/ra7-participant-persistence";System.IO.Directory.CreateDirectory(root);
            SessionPath=root+"/session.cfg";ParticipantSettingsPath=root+"/participant-setup.json";ParticipantProfilesPath=root+"/participant-profiles.json";
        }
        else if(OS.GetCmdlineUserArgs().Contains("--audio-feedback-audit")||OS.GetCmdlineUserArgs().Contains("--participant-load-recording-audit")||OS.GetCmdlineUserArgs().Contains("--three-faction-ui-audit")||OS.GetCmdlineUserArgs().Contains("--faction-artillery-audit")||OS.GetCmdlineUserArgs().Contains("--faction-tank-audit")||OS.GetCmdlineUserArgs().Contains("--aircraft-performance-audit")||OS.GetCmdlineUserArgs().Contains("--faction-aircraft-audit")||OS.GetCmdlineUserArgs().Any(a=>a.StartsWith("--participant-native-stress=")))
        {
            string root=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ra7-load-recording-"+Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(root);
            SessionPath=root+"/session.cfg";ParticipantSettingsPath=root+"/participant-setup.json";ParticipantProfilesPath=root+"/participant-profiles.json";
        }
        const string keychainAuditFlag="--participant-keychain-audit";
        if(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith(keychainAuditFlag+"=")) is {} keychainAudit)
        {SetProcess(false);_=ParticipantKeychainAudit.Run(GetTree(),keychainAudit.Split('=',2)[1]);return true;}
        if(OS.GetCmdlineUserArgs().Contains("--support-cohort-benchmark")){SetProcess(false);_=AiSupportBenchmark.Cohort(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--support-model-benchmark")){SetProcess(false);_=AiSupportBenchmark.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--packed-ground-army-benchmark")){SetProcess(false);_=AiBenchmark.PackedGroundArmy(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--packed-ground-benchmark")){SetProcess(false);_=AiBenchmark.PackedGround(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--counter-benchmark")){SetProcess(false);CounterBenchmark.Run(GetTree());return true;}
        // Movement-rule flags are read before any audit's early return: a handler that returns from _Ready
        // immediately would otherwise run in whichever mode the switch happened to hold. The routing benchmark
        // suite earlier read --eight-way-movement after its own return and silently measured four-way twice.
        if(OS.GetCmdlineUserArgs().Contains("--eight-way-movement"))Simulation.EightWayMovement=true;
        if(OS.GetCmdlineUserArgs().Contains("--grid-movement"))Simulation.EightWayMovement=false;
        if(OS.GetCmdlineUserArgs().Contains("--participant-provider-live")){SetProcess(false);_=ParticipantProviderLiveAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-live-match")){SetProcess(false);_=ParticipantLiveMatchAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--overlap-audit")){SetProcess(false);OverlapAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--faction-matrix-audit")){SetProcess(false);FactionMatrixAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--preview-maps-audit")){SetProcess(false);PreviewMapsAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-stress-audit")){SetProcess(false);ParticipantStressAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--multi-participant-benchmark")){SetProcess(false);ParticipantSimulationTests.Benchmark(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--playtest-suite")){SetProcess(false);PlaytestSuite.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--office-playtest")){SetProcess(false);OfficePlaytest.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--office-long-playtest")){SetProcess(false);OfficePlaytest.Run(GetTree(),longMatches:true);return true;}
        if(OS.GetCmdlineUserArgs().Contains("--office-counter-playtest")){SetProcess(false);OfficePlaytest.Run(GetTree(),counters:true);return true;}
        if(OS.GetCmdlineUserArgs().Contains("--terrain-route-audit")){SetProcess(false);TerrainRouteAudit.Run(GetTree());return true;}
        const string pacingFlag = "--opening-pacing-replay";
        if(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith(pacingFlag+"=",StringComparison.Ordinal)) is { } pacing)
        {
            SetProcess(false);QuitWithAudio(SkirmishBenchmark.CompareOpening(pacing[(pacingFlag.Length+1)..]));return true;
        }
        if(OS.GetCmdlineUserArgs().Contains("--skirmish-benchmark")){SetProcess(false);SkirmishBenchmark.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--naval-model-audit")){SetProcess(false);_=NavalModelAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--economy-progression-audit")){SetProcess(false);EconomyProgressionAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-cancellation-benchmark")){SetProcess(false);_=AiCancellationBenchmark.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--live-air-benchmark")){SetProcess(false);_=LiveAirBenchmark.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-air-cohort-benchmark")){SetProcess(false);_=AirCohortBenchmark.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--swarm-benchmark")){SetProcess(false);_=SwarmBenchmark.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--destruction-preview")){Visible=false;SetProcess(false);SetProcessUnhandledInput(false);GetTree().Root.CallDeferred(Node.MethodName.AddChild,new DestructionPreview());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-air-benchmark")){SetProcess(false);_=AiBenchmark.AirRoles(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-role-controls")){SetProcess(false);AiBenchmark.RoleControls(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-role-benchmark")){SetProcess(false);_=AiBenchmark.Roles(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-strategy-benchmark")){SetProcess(false);AiBenchmark.Strategies(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-fixture-audit")){SetProcess(false);AiBenchmark.Audit(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--shared-facts-benchmark")){SetProcess(false);_=AiBenchmark.SharedFacts(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-batch-benchmark")){SetProcess(false);_=AiBenchmark.Batches(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-facts-benchmark")){SetProcess(false);_=AiBenchmark.Run(GetTree(),factsComparison:true);return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-reason-benchmark")){SetProcess(false);_=AiBenchmark.Run(GetTree(),false,true);return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-input-benchmark")){SetProcess(false);_=AiBenchmark.Run(GetTree(),true);return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ai-benchmark")){SetProcess(false);_=AiBenchmark.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--traffic-match-audit")){SetProcess(false);UnitPresenceTests.AuditMatch(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--self-test")){SetProcess(false);_ = Tests.Run(GetTree(),OS.GetCmdlineUserArgs().Contains("--live-ollama"));return true;}
        if(OS.GetCmdlineUserArgs().Contains("--laya-balance-audit")){SetProcess(false);LayaBalanceAudit.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--mining-benchmark")){SetProcess(false);MiningBenchmark.Run(GetTree());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--routing-benchmark")){SetProcess(false);RoutingBenchmark.Run(GetTree());return true;}
        return false;
    }

    // These fixtures need the initialized UI and renderer.
    private bool TryRunLoadedDiagnostics()
    {
        if(OS.GetCmdlineUserArgs().Contains("--combat-polish-audit")){SetProcess(false);_=AuditCombatPolish();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--unit-range-audit")){SetProcess(false);_=AuditUnitRange();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--movement-controls-fixture")){_=StartMovementControlsFixture();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--input-feel-audit")||OS.GetCmdlineUserArgs().Contains("--input-feel-demo")){SetProcess(false);_=AuditInputFeel();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--office-controls-fixture")){_=StartOfficeControlsFixture();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--resource-review")){SetProcess(false);_=ReviewResources();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--jev-live-audit")||OS.GetCmdlineUserArgs().Contains("--jev-ui-audit")){SetProcess(false);_=AuditJev(OS.GetCmdlineUserArgs().Contains("--jev-live-audit"));return true;}
        if(OS.GetCmdlineUserArgs().Contains("--naval-training-audit")){SetProcess(false);_=AuditNavalTraining();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--tutorial-flow-audit")){SetProcess(false);_=AuditTutorialFlow();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--dialog-layout-audit")){SetProcess(false);_=AuditDialogLayout();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--quit-flow-audit"))
        {RequestQuit();GD.Print("QUIT_CONFIRM_SENT");quitDialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);return true;}
        if(OS.GetCmdlineUserArgs().Contains("--aircraft-performance-audit")){SetProcess(false);_=AuditAircraftPerformance();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--faction-aircraft-audit")){SetProcess(false);_=AuditFactionAircraft();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--faction-artillery-audit")){SetProcess(false);_=AuditFactionArtillery();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--faction-tank-audit")){SetProcess(false);_=AuditFactionTanks();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--unit-presence-review")){SetProcess(false);_=AuditUnitPresence();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--environment-review")){SetProcess(false);_=AuditEnvironmentReview();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--world-atlas-ui-audit")){_=AuditWorldAtlasUi();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--generate-map-previews")){_=GenerateMapPreviews();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--terrain-audit")){SetProcess(false);_=AuditTerrainRendering();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--replay-benchmark")){SetProcess(false);QuitWithAudio(ReplayBenchmark.Run());return true;}
        if(OS.GetCmdlineUserArgs().Contains("--replay-compare")){SetProcess(false);QuitWithAudio(ReplayComparisonCli.Run(GD.Print,GD.PrintErr));return true;}
        if(OS.GetCmdlineUserArgs().Any(arg=>arg.StartsWith("--skirmish-compare=",StringComparison.Ordinal))){SetProcess(false);QuitWithAudio(SkirmishCompare.Run(GD.Print,GD.PrintErr));return true;}
        if(OS.GetCmdlineUserArgs().Any(arg=>arg.StartsWith("--replay-diff=",StringComparison.Ordinal))){SetProcess(false);QuitWithAudio(ReplayDiffIO.Run(GD.Print,GD.PrintErr));return true;}
        if(OS.GetCmdlineUserArgs().Any(arg=>arg.StartsWith("--prune-recordings=",StringComparison.Ordinal))){SetProcess(false);QuitWithAudio(ReplayStorage.Run(GD.Print,GD.PrintErr));return true;}
        if(OS.GetCmdlineUserArgs().Contains("--replay-storage")){SetProcess(false);QuitWithAudio(ReplayStorage.RunStorage(GD.Print,GD.PrintErr));return true;}
        if(OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--replay-verify=",StringComparison.Ordinal)) is { } replayVerifyArg)
        {
            SetProcess(false);
            int exit=ReplayFileVerifier.Run(replayVerifyArg["--replay-verify=".Length..],GD.Print,GD.PrintErr);
            QuitWithAudio(exit);return true;
        }
        if(OS.GetCmdlineUserArgs().Contains("--usability-audit")){_=AuditBattleUsability();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--tank-controls-audit")){_=AuditTankControls();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--camera-render-audit")||OS.GetCmdlineUserArgs().Contains("--photon-render-audit")){_=AuditCameraRendering();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--music-audit")){SetProcess(false);_=AuditMusic();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--native-match-audit")){_=AuditNativeMatch();return true;}
        if(OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--participant-native-stress=")) is {} nativeStress)
        {SetProcess(false);_=AuditParticipantNativeStress(int.Parse(nativeStress.Split('=')[1]));return true;}
        if(persistenceStage!=null){SetProcess(false);_=AuditParticipantPersistence(persistenceStage.Split('=',2)[1]);return true;}
        if(OS.GetCmdlineUserArgs().Contains("--three-faction-ui-audit")){SetProcess(false);_=AuditThreeFactionUI();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-lobby-audit")){SetProcess(false);_=AuditParticipantLobby();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-replay-audit")){SetProcess(false);_=AuditParticipantReplay();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--participant-load-recording-audit"))
        {
            SetProcess(false);
            try{AuditSaveEntry();AuditParticipantLoadRecording();QuitWithAudio();}
            catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
            return true;
        }
        if(OS.GetCmdlineUserArgs().Contains("--super-command-audit"))
        {
            SetProcess(false);
            try{AuditSuperCommand();QuitWithAudio();}catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
            return true;
        }
        if(OS.GetCmdlineUserArgs().Contains("--provider-ui-audit")){SetProcess(false);_=AuditModelProviderUI();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--audio-feedback-audit"))
        {
            SetProcess(false);
            try
            {
                models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);StartMatch();
                AuditShellWarningVisibility();AuditParticipantCoreAlerts();AuditPowerAudio();AuditUnitAcknowledgements();AuditViewerAudio();AuditCombatAudioVariations();AuditAudioPriority();QuitWithAudio();
            }
            catch(Exception error){GD.PrintErr("AUDIO_FEEDBACK_FAILED "+error);QuitWithAudio(1);}
            return true;
        }
        if(OS.GetCmdlineUserArgs().Contains("--ui-layout-audit")){SetProcess(false);_=AuditUiLayout();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--locale-audit")){SetProcess(false);_=AuditLocale();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--superweapon-audit")){SetProcess(false);_=AuditSuperweapon();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--effects-audit")){_=AuditEffects();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--unit-draw-benchmark")){_=AuditUnitDrawBenchmark();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--mac-store-audit")){_=AuditMacStore();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--map-editor-audit")){_=AuditMapEditor();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--campaign-editor-audit")){_=AuditCampaignEditor();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ui-capture")){_=AuditUiCapture();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--control-feel-capture")){_=AuditControlFeel();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ra2-parity-audit")){_=AuditRa2Parity();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--nuke-capture")){_=AuditNukeCapture();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--bridge-capture")){_=AuditBridgeCapture();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--building-animation-capture")){_=AuditBuildingAnimationCapture();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--campaign-capture")){_=AuditCampaignCapture();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--ui-glyph-audit")){_=AuditUiGlyphs();return true;}
        if(OS.GetCmdlineUserArgs().Contains("--strike-air-audit")){SetProcess(false);_=AuditStrikeAir();return true;}
        return false;
    }
    private bool TryAuditFactionArtLoad()
    {
        if(OS.GetCmdlineUserArgs().Contains("--faction-art-load-audit"))
        {
            SetProcess(false);
            bool loaded=factionBuildingArt.Count==26&&factionBuildingArt.Values.All(t=>t!=null&&t.GetWidth()>0)&&factionTankAtlases.Count==3&&factionAircraftAtlases.Count==3&&factionArtilleryAtlases.Count==3&&factionRepairAtlases.Count==3&&factionHarvesterAtlases.Count==3&&
                factionRenderedBodies.Count==Factions.Playable.Sum(f=>RenderedBodies.Count(k=>FactionRoster.Get(f,k).Available));
            // Counts only prove that the sets which were expected did load. This proves the other direction:
            // every kind a playable faction can own reaches the screen with art, so a new Kind cannot ship
            // invisible while every count above still matches.
            bool HasArt(Faction faction,Kind kind)
            {
                if(factionRenderedBodies.ContainsKey((faction,kind)))return true;
                if(FactionBuildingTexture(kind,faction)!=null)return true;
                // Structure sprites that are shared by every faction live in their own fields, reached
                // through RawBuildingSprite, not in the per-faction building dictionary.
                if(RawBuildingSprite(kind).Texture!=null)return true;
                // Walls are procedural blocks (WallView.cs) for every faction.
                if(kind==Kind.Wall)return true;
                // The five original unit categories still keep a dictionary each rather than the shared
                // keyed set. Infantry now belongs to that shared rendered-body set.
                return kind switch
                {
                    Kind.Tank=>factionTankAtlases.ContainsKey(faction),
                    Kind.Artillery=>factionArtilleryAtlases.ContainsKey(faction),
                    Kind.Medic=>factionRepairAtlases.ContainsKey(faction),
                    Kind.Harvester=>factionHarvesterAtlases.ContainsKey(faction),
                    Kind.Hornet=>factionAircraftAtlases.ContainsKey(faction),
                    _=>false,
                };
            }
            var unartworked=new List<string>();int checkedPairs=0;
            foreach(var kind in Enum.GetValues<Kind>())
            foreach(var faction in Factions.Playable)
            {
                if(!FactionRoster.Get(faction,kind).Available)continue;
                checkedPairs++;
                if(!HasArt(faction,kind))unartworked.Add($"{faction}/{kind}");
            }
            loaded=loaded&&unartworked.Count==0;
            GD.Print(loaded?$"FACTION_ART_LOAD_OK every kind a faction can own has art ({checkedPairs} faction/kind pairs checked): twenty-six structure sprites, three tank, three aircraft, three artillery, three repair, three harvester and {factionRenderedBodies.Count} rendered bodies":
                $"FACTION_ART_LOAD_FAILED strike={factionRenderedBodies.Count}/{Factions.Playable.Sum(f=>RenderedBodies.Count(k=>FactionRoster.Get(f,k).Available))} unartworked=[{string.Join(", ",unartworked)}]");
            GetTree().Quit(loaded?0:1);return true;
        }
        return false;
    }

}
