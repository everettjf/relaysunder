// ParticipantLobbyAudit.cs — 验证大厅、重开对局与参与者配置持久化。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditParticipantLobby、AuditModelRematch、AuditParticipantPersistence。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;
// 本分文件负责：验证大厅、重开对局与参与者配置持久化；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditParticipantLobby()
    {
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            GetWindow().Size=new(1280,800);
            participantCount.Select(0);SelectParticipantController(participantRows[0].Controller,1);SelectParticipantController(participantRows[1].Controller,2);RefreshControllerFields();
            var modelDuel=ReadParticipantLobby();
            if(modelDuel.LocalHumanOwner!=null||modelDuel.Players[0].ExternalProvider!=AgentProvider.Jev||
                (LayaAvailable?modelDuel.Players[1].ExternalProvider!=AgentProvider.Laya:modelDuel.Players[1].Controller!=ParticipantController.Computer)||!participantJevKey.Visible||
                !participantRows[0].Difficulty.Disabled||participantRows[1].Difficulty.Disabled!=LayaAvailable)
                throw new Exception("Jev versus Laya lobby did not configure independent observer seats");
            participantCount.Select(0);SelectParticipantController(participantRows[0].Controller,3);SelectParticipantController(participantRows[1].Controller,0);
            var secondSeatHuman=ReadParticipantLobby();
            if(secondSeatHuman.Players[0].Controller!=ParticipantController.Computer||secondSeatHuman.Players[1].Controller!=ParticipantController.LocalHuman)
                throw new Exception("Human controller was forced into the first seat");
            StartParticipantMatch(secondSeatHuman);_Process(0);
            if(LocalOwner!=1||IsParticipantSpectator||!sidebar.Visible||sim.LocalHumanOwner!=1)
                throw new Exception("Second-seat human was not given battlefield control");
            var secondSeatUnit=sim.Spawn(1,Kind.Infantry,sim.Base(1).Position+new Vector2(2,0));
            selected.Clear();selected.Add(secondSeatUnit.Id);UpdateEconomyUI();
            if(!SelectedTroops().Any(u=>u.Id==secondSeatUnit.Id))throw new Exception("Second-seat human could not select owned units");
            ShowMenu();
            participantCount.Select(4);SelectParticipantController(participantRows[0].Controller,3);SelectParticipantController(participantRows[1].Controller,3);
            participantPreset.Select(0);ApplyParticipantPreset();RefreshParticipantRows();
            async Task Capture(string name)
            {
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var frame=GetViewport().GetTexture().GetImage();
                if(frame.SavePng("/private/tmp/ra7-participant-"+name+".png")!=Error.Ok)throw new Exception("Capture failed");
            }
            foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
            {
                Loc.SetLanguage(language,ui);RefreshMenuLanguage();ShowParticipantLobby();
                await Capture("lobby-"+language);
                if(participantRows.Count(r=>r.Box.Visible)!=6)throw new Exception("Six rows not visible");
                if(participantLobby.GetOkButton().Text!=Loc.T("Start custom battle"))throw new Exception("Lobby confirmation was not translated");
            }
            participantPreviewSeat.Select(0);
            participantSpawnPreview._GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,
                Position=participantSpawnPreview.PositionFor(3)});
            if(ReadParticipantLobby().Players[0].SpawnSlot!=3||ReadParticipantLobby().Players[3].SpawnSlot!=0)
                throw new Exception("Numbered map click did not swap occupied starting positions");
            participantSpawnPreview._GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,
                Position=participantSpawnPreview.PositionFor(0)});
            ShowParticipantPlacement();
            participantColorFields[0].Select(4);participantColorFields[0].EmitSignal(OptionButton.SignalName.ItemSelected,4L);
            participantSpawnFields[0].Select(3);participantSpawnFields[0].EmitSignal(OptionButton.SignalName.ItemSelected,3L);
            participantPlacementDialog.Hide();
            if(ReadParticipantLobby().Players[0].ColorSlot!=0)throw new Exception("Cancelled placement was applied");
            ShowParticipantPlacement();
            participantColorFields[0].Select(4);participantColorFields[0].EmitSignal(OptionButton.SignalName.ItemSelected,4L);
            participantSpawnFields[0].Select(3);participantSpawnFields[0].EmitSignal(OptionButton.SignalName.ItemSelected,3L);
            await Capture("placement");participantPlacementDialog.EmitSignal(AcceptDialog.SignalName.Confirmed);participantPlacementDialog.Hide();
            var placements=ReadParticipantLobby();
            if(placements.Players[0].ColorSlot!=4||placements.Players[4].ColorSlot!=0||placements.Players[0].SpawnSlot!=3||placements.Players[3].SpawnSlot!=0)
                throw new Exception("Placement did not swap occupied selections");
            var placementWorld=new Simulation(participants:placements);
            if(placementWorld.Base(0).Position!=ParticipantBattlefield.StartForMap(6,3,placements.Battlefield,false))throw new Exception("Simulation ignored selected starting slot");
            var placementRestore=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(placementWorld.Snapshot())));
            if(placementRestore.Participants!.Players[0].ColorSlot!=4||placementRestore.Base(0).Position!=placementWorld.Base(0).Position)
                throw new Exception("Save lost selected placement");
            ShowParticipantBudgets();participantBudgetFields[2,0].Value=7;participantBudgetFields[2,1].Value=42;
            participantBudgetFields[2,2].Value=12000;participantBudgetFields[2,3].Value=35;participantBudgetFields[2,4].Value=12;
            await Capture("budgets");
            participantBudgetDialog.EmitSignal(AcceptDialog.SignalName.Confirmed);participantBudgetDialog.Hide();
            var budgetConfig=ReadParticipantLobby();
            var budget=budgetConfig.Players[2].Model;
            if(budget.RequestsPerMinute!=7||budget.RequestsPerMatch!=42||budget.TokensPerMatch!=12000||budget.StrategyInterval!=35||budget.TacticsInterval!=12||budgetConfig.Players[1].Model.RequestsPerMatch!=300)
                throw new Exception("Budget editing affected the wrong owner or lost values");
            var persisted=System.Text.Json.JsonSerializer.Deserialize<ParticipantLobbySettings>(System.Text.Json.JsonSerializer.Serialize(new ParticipantLobbySettings(budgetConfig.Players.ToArray(),false),SaveGame.Options),SaveGame.Options)!;
            if(persisted.Players[2].Model!=budget)throw new Exception("Budgets did not survive setup serialization");
            ShowParticipantBudgets();participantBudgetFields[2,1].Value=99;participantBudgetDialog.Hide();
            ShowParticipantBudgets();if(participantBudgetFields[2,1].Value!=42)throw new Exception("Cancelled budget edit was applied");participantBudgetDialog.Hide();
            ShowParticipantProfiles();profileLabel.Text="audit-local";profileService.Select(2);
            profileAddress.Text="http://127.0.0.1:11434";profileModel.Text="audit-model";profileRemember.ButtonPressed=false;
            await Capture("profile");
            if(!profileSecret.Secret)throw new Exception("Unmasked credential field");
            await SaveParticipantProfile();
            if(!participantProfiles.ContainsKey("audit-local"))throw new Exception("Profile was not saved");
            var row=participantRows[2];row.Profile.Select(1);row.Roles.Select(1);row.Rules.Select(3);
            var configured=ReadParticipantLobby();
            if(configured.Players[2].Model.ProfileId!="audit-local"||configured.Players[2].Model.Roles!=ModelRole.Strategy)throw new Exception("Independent model settings lost");
            participantCopySource.Select(2);participantCopyTarget.Select(5);
            participantCopyButton.EmitSignal(BaseButton.SignalName.Pressed);
            var copied=ReadParticipantLobby();
            if(copied.Players[4].Model!=configured.Players[2].Model||copied.Players[4].RuleSet!=configured.Players[2].RuleSet||
                copied.Players[4].Difficulty!=configured.Players[2].Difficulty||copied.Players[1]!=configured.Players[1])
                throw new Exception("Single-seat AI copy lost settings or changed another seat");
            participantCopyTarget.Select(0);participantCopyButton.EmitSignal(BaseButton.SignalName.Pressed);
            copied=ReadParticipantLobby();
            for(int id=0;id<6;id++)
            {
                var before=configured.Players[id];var after=copied.Players[id];
                if(after.Model!=configured.Players[2].Model||after.RuleSet!=configured.Players[2].RuleSet||
                    after.Faction!=before.Faction||after.AllianceId!=before.AllianceId||after.Controller!=before.Controller||
                    after.ColorSlot!=before.ColorSlot||after.SpawnSlot!=before.SpawnSlot)
                    throw new Exception("AI copy changed seat identity or missed a budget");
            }
            participantCopySource.Select(5);participantCopyTarget.Select(6);participantCount.Select(0);RefreshParticipantRows();
            if(participantCopySource.Selected!=0||participantCopyTarget.Selected!=0||!participantCopySource.IsItemDisabled(5))
                throw new Exception("Inactive copy seats remained selectable");
            participantCount.Select(4);RefreshParticipantRows();await Capture("copy-ai");
            var pendingCredential=new System.Threading.Tasks.TaskCompletionSource<string>();
            bool requestCurrent=true;var priorWorld=sim;int priorProviderCount=participantProviders.Count;
            var preparation=PrepareParticipantProviders(configured,()=>requestCurrent,_=>pendingCredential.Task);
            if(preparation.IsCompleted)throw new Exception("Delayed preparation did not wait for credential");
            requestCurrent=false;pendingCredential.SetResult("");
            if(await preparation||sim!=priorWorld||participantProviders.Count!=priorProviderCount)
                throw new Exception("Cancelled provider preparation changed the active world or connections");
            ShowParticipantProfiles();profileSelect.Select(1);LoadParticipantProfileForm();
            await DeleteParticipantProfile();
            if(participantProfiles.ContainsKey("audit-local")||participantKeys.ContainsKey("audit-local")||row.Roles.Selected!=0||row.Profile.Selected!=0)
                throw new Exception("Deleting a connection left its credentials or an enabled seat behind");
            participantProfileDialog.Hide();
            row.Profile.Select(0);row.Roles.Select(0);
            var offline=ReadParticipantLobby();participantLobby.Hide();StartParticipantMatch(offline);
            _Process(0);await Capture("spectator");
            if(!IsParticipantSpectator||sidebar.Visible||!participantViewChoice.Visible)throw new Exception("Spectator controls incorrect");
            if(participantViewChoice.GetRect().Intersects(MinimapPanel))throw new Exception("Observer selector overlaps minimap");
            var enemy=sim.Base(1);bool hidden=!sim.CanSee(0,enemy);
            spectatorOwner=-1;if(!CanView(enemy))throw new Exception("Full-map spectator cannot see enemy");
            spectatorOwner=0;if(CanView(enemy)!=sim.CanSee(0,enemy)||hidden!=!sim.CanSee(0,enemy))throw new Exception("Spectator changed simulation visibility");
            if(!ParticipantSpectatorInput(new InputEventKey{Keycode=Key.H,Pressed=true}))throw new Exception("Observer order was not blocked");
            if(droneBodyBakeTask!=null)await droneBodyBakeTask;
            if(droneBodies.Any(texture=>texture==null))throw new Exception("Participant drone cache not ready");
            var textureHashes=new System.Collections.Generic.HashSet<string>();
            for(int owner=0;owner<6;owner++)
            {
                var drone=sim.Spawn(owner,Kind.Hornet,sim.RelayPosition+new Vector2(owner*2-5,0));
                int index=DroneBodyCacheIndex(drone);
                if(index!=2+offline.Players[owner].ColorSlot)throw new Exception("Drone cache ignored configured color");
                using var pixels=droneBodies[index]!.GetImage();
                textureHashes.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels.GetData())));
            }
            if(textureHashes.Count!=6)throw new Exception("Different participant colors share drone pixels");
            spectatorOwner=-1;camera.Zoom=2;camera.Offset=Vector2.Zero;camera.Offset+=battleCenter-Project(sim.RelayPosition);
            QueueRedraw();await Capture("drone-colors");
            spectatorOwner=-1;aiPanel.Visible=true;
            participantModels!.States[0].LastRejection="Order revision changed";
            UpdateAiDiagnostics();await Capture("monitor");
            if(!aiReport.Text.Contains(Loc.F("Last rejected decision: {0}",Loc.Maybe("Order revision changed"))))throw new Exception("Monitor omitted the rejection reason");
            if(!aiReport.Text.Contains("6"))throw new Exception("Monitor missing sixth seat");
            participantBattlefield.Select((int)ParticipantMap.CrownOfIslands);
            var coast=ReadParticipantLobby();StartParticipantMatch(coast);aiPanel.Hide();spectatorOwner=-1;
            if(sim.Map.Name!="Crown of Islands"||sim.Water.Count==0)throw new Exception("Lobby map selection was not applied");
            var coastSettings=System.Text.Json.JsonSerializer.Deserialize<ParticipantLobbySettings>(System.Text.Json.JsonSerializer.Serialize(new ParticipantLobbySettings(coast.Players.ToArray(),coast.SharedAllianceVision,coast.Battlefield),SaveGame.Options),SaveGame.Options)!;
            if(coastSettings.Battlefield!=ParticipantMap.CrownOfIslands)throw new Exception("Lobby map selection was not serialized");
            foreach(var player in coast.Players)
            {
                var port=sim.Water.OrderBy(p=>((Vector2)p).DistanceSquaredTo(sim.Base(player.Id).Position)).First();
                sim.Spawn(player.Id,Kind.Tidebreaker,port);
            }
            _Process(0);await Capture("coastal");
            var coastalSave=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            if(coastalSave.Water.Count!=sim.Water.Count||coastalSave.WorldHash()!=sim.WorldHash())throw new Exception("Coastal ships failed save restore");
            GD.Print("PARTICIPANT_COASTAL_LOBBY_OK selection, settings serialization, six ships, save restore");
            for(int opponents=1;opponents<=5;opponents++)
            {
                participantCount.Select(opponents-1);SelectParticipantController(participantRows[0].Controller,0);participantPreset.Select(1);
                ApplyParticipantPreset();RefreshParticipantRows();
                foreach(var seat in participantRows){seat.Profile.Select(0);seat.Roles.Select(0);}
                participantBattlefield.Select(5+Array.FindIndex(WorldAtlas.Briefs,b=>b.Players==opponents+1));
                var match=ReadParticipantLobby();StartParticipantMatch(match);_Process(0);
                if(sim.Teams.Length!=opponents+1||IsParticipantSpectator||!sidebar.Visible)throw new Exception("Human coalition opening UI incorrect");
                sim.Surrender(0);_Process(0);
                if(!sim.Finished||!result.Visible||outcome.Text!=Loc.T("DEFEAT"))throw new Exception("Human coalition defeat did not show result");
                debriefReplay.EmitSignal(Button.SignalName.Pressed);_Process(0);
                if(sim.Finished||result.Visible||sim.Time!=0||sim.Participants!=match||sim.Map.Name!=ParticipantBattlefield.Create(opponents+1,match.Battlefield).Name)
                    throw new Exception("Coalition rematch lost setup or did not reset state");
                if(opponents==5)await Capture("human-rematch");
            }
            participantCount.Select(4);participantPreset.Select(0);ApplyParticipantPreset();RefreshParticipantRows();
            var humanFfa=ReadParticipantLobby();StartParticipantMatch(humanFfa);sim.Surrender(0);_Process(0);
            if(sim.Finished||!IsParticipantSpectator||sidebar.Visible||!participantViewChoice.Visible)
                throw new Exception("Eliminated FFA player did not enter ongoing spectator mode");
            participantViewChoice.Select(3);participantViewChoice.EmitSignal(OptionButton.SignalName.ItemSelected,3L);
            if(ViewOwner!=2)throw new Exception("Observer dropdown did not change owner view");
            var watched=sim.Base(2);var goal=watched.Goal;
            _UnhandledInput(new InputEventKey{Keycode=Key.H,Pressed=true});
            if(watched.Goal!=goal||selected.Count!=0)throw new Exception("Eliminated observer issued an order");
            _Process(0);await Capture("eliminated-observer");
            foreach(int owner in Enumerable.Range(1,4))sim.Surrender(owner);
            _Process(0);if(!result.Visible||outcome.Text!=Loc.T("DEFEAT"))throw new Exception("Observed FFA completion missed defeat result");
            await Capture("human-defeat");
            debriefReplay.EmitSignal(Button.SignalName.Pressed);_Process(0);
            if(IsParticipantSpectator||!sidebar.Visible||sim.Participants!=humanFfa)throw new Exception("FFA rematch did not restore local human control");
            var alliedHuman=new MatchParticipants(humanFfa.Players.Select(p=>p with {AllianceId=p.Id<3?0:1}),true,humanFfa.Battlefield);
            StartParticipantMatch(alliedHuman);sim.Surrender(0);_Process(0);
            if(sim.Finished||!IsParticipantSpectator||!sim.Lifecycle!.IsActive(1)||!sim.Lifecycle.IsActive(2))
                throw new Exception("Human elimination ended the allied battle prematurely");
            foreach(int owner in Enumerable.Range(3,3))sim.Surrender(owner);
            _Process(0);
            if(!result.Visible||outcome.Text!=Loc.T("VICTORY")||sim.Lifecycle.WinningAlliance!=0)
                throw new Exception("Eliminated human did not receive surviving ally victory");
            await Capture("allied-human-victory");
            debriefReplay.EmitSignal(Button.SignalName.Pressed);_Process(0);
            if(IsParticipantSpectator||!sidebar.Visible||sim.Participants!=alliedHuman||!sim.Participants.SharedAllianceVision||sim.Teams.Length!=6)
                throw new Exception("Allied rematch lost shared vision, alliance or human control");
            await AuditModelRematch(alliedHuman);
            GD.Print("PARTICIPANT_ALLIED_HUMAN_FLOW_OK eliminated human spectates, surviving allies win, victory result, shared-vision rematch; scripted surrender fixture");
            GD.Print("PARTICIPANT_HUMAN_FLOW_OK 1v1-1v5 defeat/rematch, FFA eliminated observer dropdown, outcome, control restoration; scripted surrender fixture");
            GD.Print("PARTICIPANT_LOBBY_OK six seats, bilingual rendering, profile save, independent roles, offline spectator, view isolation, monitor");
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
    /// <summary>记录模型调用的测试替身，用于检查重开后是否仍有旧请求。</summary>
    private sealed class RematchModelProbe : IParticipantModel
    {
        public ModelProfile Profile {get;}=new("rematch-probe",ModelService.Compatible,"http://127.0.0.1:1234/v1","probe");
        public readonly System.Collections.Generic.List<(TaskCompletionSource<ModelReply> Reply,System.Threading.CancellationToken Token)> Calls=new();
        public Task<ModelReply> Complete(ModelRequest request,System.Threading.CancellationToken token)
        {var reply=new TaskCompletionSource<ModelReply>(TaskCreationOptions.RunContinuationsAsynchronously);Calls.Add((reply,token));return reply.Task;}
        public void Dispose(){foreach(var call in Calls)call.Reply.TrySetResult(new("","probe disposed"));}
    }
    private async Task AuditModelRematch(MatchParticipants original)
    {
        using var probe=new RematchModelProbe();participantProviders.Add(probe.Profile.Id,probe);
        try
        {
            var config=new MatchParticipants(original.Players.Select(p=>p with {Model=p.Id is 1 or 2?
                new ParticipantModelConfig{ProfileId=probe.Profile.Id,Roles=ModelRole.Strategy}:new()}),true,original.Battlefield);
            StartParticipantMatch(config);_Process(0);
            if(probe.Calls.Count!=2)throw new Exception("Model rematch fixture did not start both owners");
            var previous=sim;var runtime=participantModels!;
            probe.Calls[1].Reply.SetResult(new("{\"enemy\":3,\"production\":\"siege\",\"expand\":false}","",100,23,true));
            for(int frame=0;frame<60&&runtime.States[2].Applied==0;frame++)
            {await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);_Process(0);}
            if(runtime.States[2].Tokens!=123||runtime.States[2].Applied!=1)throw new Exception("Fixture model usage was not recorded");
            runtime.Disable(2);
            foreach(int owner in Enumerable.Range(3,3))sim.Surrender(owner);
            _Process(0);debriefReplay.EmitSignal(Button.SignalName.Pressed);_Process(0);
            if(sim==previous||participantModels==runtime||participantModelWorld!=sim||probe.Calls.Count!=4)
                throw new Exception("Rematch did not recreate model runtime and dispatch fresh requests");
            if(!probe.Calls[0].Token.IsCancellationRequested||participantModels!.States[2].Disabled||participantModels.States[2].Tokens!=0||participantModels.States[2].Requests!=1)
                throw new Exception("Rematch retained old usage/disable or failed to cancel old request");
            probe.Calls[0].Reply.SetResult(new("{\"enemy\":3,\"production\":\"siege\",\"expand\":false}","",1000,1000,true));
            for(int frame=0;frame<3;frame++){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);_Process(0);}
            if(sim.ModelStrategies.Count!=0||participantModels.States.Any(s=>s.Tokens!=0||s.Applied!=0))
                throw new Exception("Previous match response contaminated rematch");
            GD.Print("PARTICIPANT_MODEL_REMATCH_OK preserved profiles/roles, fresh dispatch, reset usage/disable, cancellation, late reply isolated; in-process provider fixture");
        }
        finally{StopParticipantModels();participantProviders.Remove(probe.Profile.Id);}
    }

    private async Task AuditParticipantPersistence(string stage)
    {
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            if(stage=="write")
            {
                ShowParticipantProfiles();profileLabel.Text="persistence-local";profileService.Select(2);
                profileAddress.Text="http://127.0.0.1:11434";profileModel.Text="audit-model";profileRemember.ButtonPressed=false;
                await SaveParticipantProfile();
                if(!participantProfiles.ContainsKey("persistence-local"))throw new Exception("Persistence profile save failed");
                participantCount.Select(4);SelectParticipantController(participantRows[0].Controller,0);participantPreset.Select(2);participantShared.ButtonPressed=true;
                participantBattlefield.Select((int)ParticipantMap.CrownOfIslands);RefreshParticipantRows();
                for(int owner=0;owner<6;owner++)
                {
                    var row=participantRows[owner];row.Alliance.Select(owner/3);row.Rules.Select(owner%4);
                    participantColors[owner]=(owner+2)%6;participantSpawns[owner]=(owner+3)%6;
                    row.Profile.Select(owner==2?1:0);row.Roles.Select(owner==2?1:0);
                }
                SaveParticipantSetup(ReadParticipantLobby());
                GD.Print("PARTICIPANT_PERSISTENCE_WRITE_OK isolated settings and profile metadata");
            }
            else if(stage=="read")
            {
                // _Ready already loaded the production profile and lobby settings paths.
                var loaded=ReadParticipantLobby();var expected=System.IO.File.ReadAllText(ParticipantSettingsPath);
                var actual=System.Text.Json.JsonSerializer.Serialize(new ParticipantLobbySettings(loaded.Players.ToArray(),loaded.SharedAllianceVision,loaded.Battlefield),SaveGame.Options);
                if(actual!=expected||loaded.Players.Count!=6||loaded.Battlefield!=ParticipantMap.CrownOfIslands||!loaded.SharedAllianceVision||loaded.Players[2].Model.ProfileId!="persistence-local")
                    throw new Exception("Cross-process lobby controls differ from persisted configuration");
                if(!participantProfiles.TryGetValue("persistence-local",out var profile)||profile.Model!="audit-model"||profile.CredentialRef!="")
                    throw new Exception("Cross-process profile metadata failed to restore");
                if(!await PrepareParticipantProviders(loaded))throw new Exception("Restored connection preparation failed");
                StartParticipantMatch(loaded);
                if(sim.Participants!=loaded||sim.Base(0).Position!=ParticipantBattlefield.StartForMap(6,3,loaded.Battlefield,sim.AdaptiveParticipantLayout)||!participantProviders.ContainsKey("persistence-local"))
                    throw new Exception("Restored setup did not reach the new match");
                StopParticipantModels();
                GD.Print("PARTICIPANT_PERSISTENCE_READ_OK independent process, exact lobby roundtrip, model metadata/client preparation, coastal match spawn; no network requests");
            }
            else throw new ArgumentException("Unknown persistence stage");
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }

}
