// ParticipantProfilesUI.cs — 连接模型配置表单、凭据事务和配置文件存储。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：WriteParticipantJson、SetupParticipantProfiles、ShowParticipantProfiles、LoadParticipantProfileForm。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace SignalFront;
// 本分文件负责：连接模型配置表单、凭据事务和配置文件存储；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<string,ModelProfile> participantProfiles=new();
    private readonly Dictionary<string,string> participantKeys=new();
    private AcceptDialog participantProfileDialog=null!;
    private OptionButton profileSelect=null!,profileService=null!,profileFormat=null!;
    private LineEdit profileLabel=null!,profileAddress=null!,profileModel=null!,profileSecret=null!;
    private CheckBox profileRemember=null!;
    private Label profileFeedback=null!;
    private SpinBox profileTimeout=null!,profileOutput=null!;
    private Button profileTest=null!;
    private bool participantProfileBusy;
    private int participantProviderGeneration;
    private static string ParticipantSettingsPath="user://participant-setup.json";
    private static string ParticipantProfilesPath="user://participant-profiles.json";
    private static void WriteParticipantJson(string path,object data)
    {
        string target=ProjectSettings.GlobalizePath(path),temporary=target+".tmp";
        System.IO.File.WriteAllText(temporary,JsonSerializer.Serialize(data,SaveGame.Options));
        System.IO.File.Move(temporary,target,true);
    }
    private void SetupParticipantProfiles()
    {
        if(!LegacyModelDiagnostics){LoadParticipantSetup();return;}
        participantProfileDialog=new AcceptDialog{Title=Loc.T("Model connections"),Size=new(670,620),Exclusive=true,DialogHideOnOk=false,Theme=CreateDialogTheme()};
        participantLobby.AddChild(participantProfileDialog);AlignDialogActions(participantProfileDialog);participantProfileDialog.GetOkButton().Text="Save connection";
        var form=new VBoxContainer();participantProfileDialog.AddChild(form);
        profileSelect=LobbyChoice(new[]{"New connection"},500);form.AddChild(profileSelect);
        LineEdit Field(string title,bool secret=false){form.AddChild(new Label{Text=title});var edit=new LineEdit{CustomMinimumSize=new(600,32),Secret=secret};form.AddChild(edit);return edit;}
        profileLabel=Field("Connection name");
        var protocol=new HBoxContainer();form.AddChild(protocol);
        profileService=LobbyChoice(new[]{"OpenAI","OpenAI-compatible","Ollama"},260);protocol.AddChild(profileService);
        profileFormat=LobbyChoice(new[]{"JSON Schema","JSON mode","JSON text"},200);protocol.AddChild(profileFormat);
        profileAddress=Field("Base URL");profileAddress.Text="https://api.openai.com/v1";
        profileModel=Field("Exact model ID");
        profileSecret=Field("API key / empty keeps the existing key for this endpoint",true);
        profileRemember=new CheckBox{Text="Remember in macOS Keychain"};form.AddChild(profileRemember);
        var limits=new HBoxContainer();form.AddChild(limits);
        limits.AddChild(new Label{Text="Timeout (seconds)"});profileTimeout=new SpinBox{MinValue=1,MaxValue=120,Value=10};limits.AddChild(profileTimeout);
        limits.AddChild(new Label{Text="Maximum output tokens"});profileOutput=new SpinBox{MinValue=128,MaxValue=8192,Step=128,Value=1024};limits.AddChild(profileOutput);
        var actions=new HBoxContainer();form.AddChild(actions);
        profileTest=new Button{Text="Test connection",CustomMinimumSize=new(190,34)};actions.AddChild(profileTest);profileTest.Pressed+=()=>_=TestParticipantProfile();
        var forget=new Button{Text="Forget stored key",CustomMinimumSize=new(190,34)};actions.AddChild(forget);forget.Pressed+=()=>_=ForgetParticipantKey();
        var remove=new Button{Text="Delete connection",CustomMinimumSize=new(190,34)};actions.AddChild(remove);remove.Pressed+=()=>_=DeleteParticipantProfile();
        profileFeedback=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(600,56)};form.AddChild(profileFeedback);
        profileService.ItemSelected+=_=>profileAddress.Text=profileService.Selected switch{0=>"https://api.openai.com/v1",1=>"http://127.0.0.1:1234/v1",_=>"http://127.0.0.1:11434"};
        profileSelect.ItemSelected+=_=>LoadParticipantProfileForm();
        participantProfileDialog.Confirmed+=()=>_=SaveParticipantProfile();
        BindParticipantForm(participantProfileDialog);LoadParticipantProfileMetadata();LoadParticipantSetup();
    }
    private void ShowParticipantProfiles()
    {
        if(!LegacyModelDiagnostics){ShowJev();return;}
        profileSelect.Clear();profileSelect.AddItem(Loc.T("New connection"));
        foreach(var profile in participantProfiles.Values){profileSelect.AddItem(profile.Id);profileSelect.SetItemMetadata(profileSelect.ItemCount-1,profile.Id);}
        profileSelect.Select(0);LoadParticipantProfileForm();participantProfileDialog.PopupCentered();
    }
    private void LoadParticipantProfileForm()
    {
        profileFeedback.Text="";profileSecret.Text="";
        if(profileSelect.Selected==0){profileLabel.Editable=true;profileLabel.Text="";profileModel.Text="";profileRemember.ButtonPressed=false;return;}
        var p=participantProfiles[profileSelect.GetItemMetadata(profileSelect.Selected).AsString()];
        profileLabel.Editable=false;profileLabel.Text=p.Id;profileService.Select((int)p.Service);profileAddress.Text=p.BaseUrl;profileModel.Text=p.Model;
        profileFormat.Select((int)p.OutputFormat);profileRemember.ButtonPressed=p.CredentialRef!="";profileTimeout.Value=p.TimeoutSeconds;profileOutput.Value=p.MaxOutputTokens;
    }
    private ModelProfile ReadParticipantProfileForm()
    {
        var p=new ModelProfile(profileLabel.Text.Trim(),(ModelService)profileService.Selected,profileAddress.Text.Trim(),profileModel.Text.Trim())
            {OutputFormat=(ModelOutputFormat)profileFormat.Selected,TimeoutSeconds=(int)profileTimeout.Value,MaxOutputTokens=(int)profileOutput.Value};
        p.Validate();if(profileSecret.Text.Length>8192||profileSecret.Text.Contains('\n')||profileSecret.Text.Contains('\r'))throw new ArgumentException();return p;
    }
    private async Task<string> ProfileCredential(ModelProfile candidate,string entered)
    {
        if(entered!="")return entered;
        // Editing an endpoint never silently sends an old endpoint's key elsewhere.
        if(!participantProfiles.TryGetValue(candidate.Id,out var old)||old.RequestUri()!=candidate.RequestUri())return "";
        if(participantKeys.TryGetValue(candidate.Id,out var key))return key;
        return old.CredentialRef==""?"":await Task.Run(()=>ModelCredentialStore.Read(old.CredentialRef));
    }
    private Task CommitParticipantProfile(string oldReference,string newReference,string key,ModelProfile[] profiles)=>
        ParticipantProfileTransaction.Commit(oldReference,newReference,key,
            reference=>Task.Run(()=>ModelCredentialStore.Read(reference)),
            (reference,value)=>Task.Run(()=>ModelCredentialStore.Write(reference,value)),
            reference=>Task.Run(()=>ModelCredentialStore.Delete(reference)),
            ()=>{if(SessionRestoreEnabled)WriteParticipantJson(ParticipantProfilesPath,profiles);});
    private async Task SaveParticipantProfile()
    {
        if(participantProfileBusy)return;
        participantProfileBusy=true;participantProfileDialog.GetOkButton().Disabled=true;profileTest.Disabled=true;
        try
        {
            var p=ReadParticipantProfileForm();bool remember=profileRemember.ButtonPressed;string entered=profileSecret.Text.Trim();
            if(!participantProfiles.ContainsKey(p.Id)&&participantProfiles.Count>=32)throw new ArgumentException();
            string key=await ProfileCredential(p,entered);
            participantProfiles.TryGetValue(p.Id,out var previous);
            p=p with{CredentialRef=remember&&key!=""?Guid.NewGuid().ToString("N"):""};
            var remaining=participantProfiles.Values.Where(existing=>existing.Id!=p.Id).Append(p).ToArray();
            await CommitParticipantProfile(previous?.CredentialRef??"",p.CredentialRef,key,remaining);
            participantProfiles[p.Id]=p;participantKeys[p.Id]=key;
            RefreshParticipantProfileChoices();profileSecret.Text="";participantProfileDialog.Hide();
        }
        catch(Exception e) when(e is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {if(IsInsideTree())profileFeedback.Text=Loc.T("Connection was not saved. Check the fields and Keychain access.");}
        finally{EndParticipantProfileOperation();}
    }
    private async Task TestParticipantProfile()
    {
        if(participantProfileBusy)return;
        participantProfileBusy=true;participantProfileDialog.GetOkButton().Disabled=true;profileTest.Disabled=true;
        try
        {
            var p=ReadParticipantProfileForm();string key=await ProfileCredential(p,profileSecret.Text.Trim());
            using var client=new ParticipantModelClient(p,key);
            var result=await client.Complete(new("Reply with a JSON object containing ok=true.","{}",JsonNode.Parse("""{"type":"object","properties":{"ok":{"type":"boolean"}},"required":["ok"],"additionalProperties":false}""")!),lifetime.Token);
            bool valid=false;if(result.Error==""){using var json=JsonDocument.Parse(result.Content);valid=json.RootElement.TryGetProperty("ok",out var ok)&&ok.ValueKind==JsonValueKind.True;}
            profileFeedback.Text=Loc.T(valid?"Connection test passed. Save to use it in a seat.":"Connection test failed. Rules-only play remains available.");
        }
        catch(Exception){if(IsInsideTree())profileFeedback.Text=Loc.T("Connection test failed. Rules-only play remains available.");}
        finally{EndParticipantProfileOperation();}
    }
    private async Task ForgetParticipantKey()
    {
        if(participantProfileBusy)return;
        participantProfileBusy=true;participantProfileDialog.GetOkButton().Disabled=true;profileTest.Disabled=true;
        try
        {
            if(!participantProfiles.TryGetValue(profileLabel.Text,out var p))return;
            var updated=p with{CredentialRef=""};
            await CommitParticipantProfile(p.CredentialRef,"","",participantProfiles.Values.Select(existing=>existing.Id==p.Id?updated:existing).ToArray());
            participantKeys.Remove(p.Id);participantProfiles[p.Id]=updated;profileSecret.Text="";profileRemember.ButtonPressed=false;
            profileFeedback.Text=Loc.T("Stored key removed.");
        }
        catch(Exception){if(IsInsideTree())profileFeedback.Text=Loc.T("Keychain access failed.");}
        finally{EndParticipantProfileOperation();}
    }
    private void EndParticipantProfileOperation()
    {
        participantProfileBusy=false;
        if(IsInsideTree()){profileTest.Disabled=false;participantProfileDialog.GetOkButton().Disabled=false;}
    }
    private async Task DeleteParticipantProfile()
    {
        if(participantProfileBusy||profileSelect.Selected<=0)return;
        if(!participantProfiles.TryGetValue(profileSelect.GetItemMetadata(profileSelect.Selected).AsString(),out var profile))return;
        participantProfileBusy=true;participantProfileDialog.GetOkButton().Disabled=true;profileTest.Disabled=true;
        try
        {
            var remaining=participantProfiles.Values.Where(p=>p.Id!=profile.Id).ToArray();
            await CommitParticipantProfile(profile.CredentialRef,"","",remaining);
            participantProfiles.Remove(profile.Id);participantKeys.Remove(profile.Id);
            RefreshParticipantProfileChoices();ShowParticipantProfiles();
            profileFeedback.Text=Loc.T("Connection deleted. Seats using it now use rules only.");
        }
        catch(Exception){if(IsInsideTree())profileFeedback.Text=Loc.T("Connection could not be deleted. Check storage and Keychain access.");}
        finally{EndParticipantProfileOperation();}
    }
    private void RefreshParticipantProfileChoices()
    {
        foreach(var row in participantRows)
        {
            string current=row.Profile.Selected>=0?row.Profile.GetItemMetadata(row.Profile.Selected).AsString():"";
            row.Profile.Clear();row.Profile.AddItem(Loc.T("Rules only"));row.Profile.SetItemMetadata(0,"");
            foreach(var p in participantProfiles.Values.Where(_=>LegacyModelDiagnostics)){row.Profile.AddItem(p.Id);int index=row.Profile.ItemCount-1;row.Profile.SetItemMetadata(index,p.Id);if(p.Id==current)row.Profile.Select(index);}
            if(row.Profile.Selected==0)row.Roles.Select(0);
        }
    }
    private void LoadParticipantProfileMetadata()
    {
        if(!LegacyModelDiagnostics||!SessionRestoreEnabled)return;
        try
        {
            string path=ProjectSettings.GlobalizePath(ParticipantProfilesPath);if(!System.IO.File.Exists(path))return;
            if(new FileInfo(path).Length>256*1024)return;
            var profiles=JsonSerializer.Deserialize<ModelProfile[]>(System.IO.File.ReadAllText(path),SaveGame.Options)??Array.Empty<ModelProfile>();
            if(profiles.Length>32)return;foreach(var p in profiles){p.Validate();participantProfiles[p.Id]=p;}
        }
        catch(Exception){participantProfiles.Clear();}
    }
    private void SaveParticipantSetup(MatchParticipants config)
    {
        if(SessionRestoreEnabled)try{WriteParticipantJson(ParticipantSettingsPath,new ParticipantLobbySettings(config.Players.ToArray(),config.SharedAllianceVision,config.Battlefield));}catch(IOException){lastEvent=Loc.T("Battle started; setup could not be saved.");}
    }

    private void LoadParticipantSetup()
    {
        if(!SessionRestoreEnabled)return;
        try
        {
            string path=ProjectSettings.GlobalizePath(ParticipantSettingsPath);if(!System.IO.File.Exists(path))return;
            var saved=JsonSerializer.Deserialize<ParticipantLobbySettings>(System.IO.File.ReadAllText(path),SaveGame.Options)!;
            var config=new MatchParticipants(saved.Players,saved.SharedAllianceVision,saved.Battlefield);participantBattlefield.Select((int)config.Battlefield);participantCount.Select(config.Players.Count-2);participantShared.ButtonPressed=config.SharedAllianceVision;
            participantPreset.Select(2);RefreshParticipantProfileChoices();
            foreach(var p in config.Players)
            {
                participantBudgetSettings[p.Id]=p.Model;participantColors[p.Id]=p.ColorSlot;participantSpawns[p.Id]=p.SpawnSlot;
                var row=participantRows[p.Id];row.Faction.Select(Factions.ChoiceOf(p.Faction));row.Alliance.Select(p.AllianceId);row.Rules.Select((int)p.RuleSet);row.Income.Select(Math.Max(0,Array.IndexOf(IncomeShifts,p.IncomeShift)));
                SelectParticipantController(row.Controller,p.Controller switch{ParticipantController.LocalHuman=>0,ParticipantController.ExternalAgent when p.ExternalProvider==AgentProvider.Jev=>1,ParticipantController.ExternalAgent when p.ExternalProvider==AgentProvider.Laya=>2,_=>3});
                row.Difficulty.Select(p.Difficulty switch{OpponentDifficulty.Veteran=>1,OpponentDifficulty.Brutal=>2,_=>0});
                for(int i=0;i<row.Profile.ItemCount;i++)if(row.Profile.GetItemMetadata(i).AsString()==p.Model.ProfileId)row.Profile.Select(i);
                row.Roles.Select(row.Profile.Selected==0?0:(int)p.Model.Roles);
            }
            RefreshParticipantRows();RefreshControllerFields();
        }
        catch(Exception){/* Invalid preferences never prevent the default offline lobby. */}
    }
    private async Task ResumeParticipantProviders(Simulation world)
    {
        if(world.Participants==null)return;await PrepareParticipantProviders(world.Participants);
        if(sim==world&&world.Participants.Players.Any(p=>p.ExternalProvider!=null))
            StartParticipantExternalDrivers(world.Participants,participantSessionJevKey);
    }
    private async Task<bool> PrepareParticipantProviders(MatchParticipants config,Func<bool>? stillCurrent=null,Func<ModelProfile,Task<string>>? credential=null)
    {
        int generation=++participantProviderGeneration;
        var world=sim;
        var prepared=new Dictionary<string,IParticipantModel>();
        foreach(string id in config.Players.Where(p=>LegacyModelDiagnostics&&p.Model.Roles!=ModelRole.None).Select(p=>p.Model.ProfileId).Distinct())
        {
            if(!participantProfiles.TryGetValue(id,out var profile))continue;
            try{string key=await (credential==null?ProfileCredential(profile,""):credential(profile));prepared[id]=new ParticipantModelClient(profile,key);}
            catch(Exception){/* This owner reports missing profile and keeps local rules. */}
        }
        // A load, restart, or newer preparation invalidates all clients from this request.
        if(!IsInsideTree()||sim!=world||generation!=participantProviderGeneration||(stillCurrent!=null&&!stillCurrent()))
        {foreach(var client in prepared.Values)client.Dispose();return false;}
        StopParticipantModels();
        foreach(var old in participantProviders.Values)old.Dispose();participantProviders.Clear();
        foreach(var pair in prepared)participantProviders.Add(pair.Key,pair.Value);
        return true;
    }
}
