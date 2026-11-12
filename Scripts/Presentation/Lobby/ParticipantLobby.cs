// ParticipantLobby.cs — 构建多参与者席位、控制器与高级设置表单。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LobbyChoice、SetupParticipantLobby、RefreshAdvancedSettings、RefreshControllerFields。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;
// 本分文件负责：构建多参与者席位、控制器与高级设置表单；与同名 partial 类型共享状态。
public partial class Main
{
    private HBoxContainer participantColumnHeadings=null!;
    private AcceptDialog participantLobby=null!;
    private OptionButton participantCount=null!,participantPreset=null!;
    private OptionButton participantCopySource=null!,participantCopyTarget=null!;
    private Button participantCopyButton=null!;
    private CheckBox participantShared=null!,participantAdvanced=null!;
    private Button participantProfilesButton=null!,participantBudgetsButton=null!;
    private LineEdit participantJevKey=null!;
    private ParticipantSpawnPreview participantSpawnPreview=null!;
    private OptionButton participantPreviewSeat=null!;
    private Label participantLobbyError=null!;
    /// <summary>一个参与者席位的表单控件集合。</summary>
    private sealed record LobbyRow(HBoxContainer Box,OptionButton Controller,OptionButton Faction,OptionButton Alliance,OptionButton Rules,OptionButton Difficulty,OptionButton Profile,OptionButton Roles,OptionButton Income);
    private readonly System.Collections.Generic.List<LobbyRow> participantRows=new();
    private MatchParticipants? lastParticipantMatch;
    private OptionButton participantBattlefield=null!;
    private int participantLobbyGeneration;
    private bool participantLobbyPreparing;
    // Seat handicaps offered in the lobby, as a percentage added to income; the labels are language-neutral.
    private static readonly int[] IncomeShifts={-50,-25,0,25,50,100};
    private static readonly string[] IncomeShiftLabels={"50%","75%","100%","125%","150%","200%"};
    private static OptionButton LobbyChoice(string[] choices,float width)
    {
        var option=new OptionButton{CustomMinimumSize=new(width,34),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        foreach(var choice in choices)option.AddItem(ParticipantChoiceText(choice));option.SetMeta("participant_choices",choices);return option;
    }
    private void SetupParticipantLobby()
    {
        participantLobby=new AcceptDialog{Title=Loc.T("Custom battle / 2–6 participants"),Size=new(1210,760),Exclusive=true,DialogHideOnOk=false,Theme=CreateDialogTheme()};
        AddChild(participantLobby);AlignDialogActions(participantLobby);participantLobby.GetOkButton().Text="Start custom battle";
        var form=new VBoxContainer();participantLobby.AddChild(form);
        var mapSettings=new HBoxContainer();form.AddChild(mapSettings);
        participantBattlefield=LobbyChoice(Enum.GetValues<ParticipantMap>().Select(ParticipantBattlefield.Name).ToArray(),300);mapSettings.AddChild(participantBattlefield);
        mapSettings.AddChild(new Label{Text="Starting credits"});mapSettings.AddChild(StartingFundsChoice());
        var settings=new HBoxContainer();form.AddChild(settings);
        participantCount=LobbyChoice(new[]{"2","3","4","5","6"},70);settings.AddChild(participantCount);
        participantPreset=LobbyChoice(new[]{"Free for all","Player versus computers","Custom alliances"},230);settings.AddChild(participantPreset);
        participantShared=new CheckBox{Text="Share alliance vision"};settings.AddChild(participantShared);
        participantAdvanced=new CheckBox{Text="Advanced settings"};settings.AddChild(participantAdvanced);
        participantJevKey=new LineEdit{Secret=true,PlaceholderText=Loc.T("Jev API key (required only for Jev seats)"),CustomMinimumSize=new(240,34)};settings.AddChild(participantJevKey);
        participantProfilesButton=new Button{Text="Model connections"};settings.AddChild(participantProfilesButton);participantProfilesButton.Pressed+=ShowParticipantProfiles;
        var headings=new HBoxContainer();participantColumnHeadings=headings;form.AddChild(headings);
        string[] names={"Seat","Controller","Faction","Alliance","Rule set","Difficulty","Model connection","Model role","Income"};
        float[] widths={42,105,115,65,125,105,165,145,90};
        for(int i=0;i<names.Length;i++)headings.AddChild(new Label{Text=names[i],CustomMinimumSize=new(widths[i],25),SizeFlagsHorizontal=i==0?Control.SizeFlags.Fill:Control.SizeFlags.ExpandFill});
        for(int id=0;id<6;id++)
        {
            var row=new HBoxContainer();form.AddChild(row);row.AddChild(new Label{Text=(id+1).ToString(),CustomMinimumSize=new(widths[0],34),Modulate=new Color(ParticipantColors[id])});
            var seatLabel=(Label)row.GetChild(0);
            seatLabel.AddThemeColorOverride("font_color",Colors.White);
            seatLabel.AddThemeColorOverride("font_outline_color",UiPalette.Panel);
            seatLabel.AddThemeConstantOverride("outline_size",3);
            var controller=LobbyChoice(Array.Empty<string>(),widths[1]);PopulateParticipantControllers(controller,LayaAvailable);SelectParticipantController(controller,id==0?0:3);row.AddChild(controller);
            var faction=LobbyChoice(Factions.Playable.Select(Factions.SourceName).ToArray(),widths[2]);faction.Select(id%Factions.Playable.Count);row.AddChild(faction);
            var alliance=LobbyChoice(new[]{"1","2","3","4","5","6"},widths[3]);alliance.Select(id);row.AddChild(alliance);
            var rules=LobbyChoice(new[]{"Balanced","Rush","Counterattack","Expansion","Air","Naval","Fortress"},widths[4]);row.AddChild(rules);
            var difficulty=LobbyChoice(new[]{"Normal","Hard","Brutal"},widths[5]);row.AddChild(difficulty);
            var profile=LobbyChoice(new[]{"Rules only"},widths[6]);profile.SetItemMetadata(0,"");row.AddChild(profile);
            var roles=LobbyChoice(new[]{"Off","Strategy","Tactics","Strategy + tactics"},widths[7]);row.AddChild(roles);
            // Handicap: the seat's ore and derrick income. Appended as the last column so earlier column indices hold.
            var income=LobbyChoice(IncomeShiftLabels,widths[8]);income.Select(Array.IndexOf(IncomeShifts,0));row.AddChild(income);
            income.TooltipText=Loc.T("Handicap: this seat's ore and derrick income. 100% is normal.");
            profile.ItemSelected+=_=>{if(profile.Selected==0)roles.Select(0);else if(roles.Selected==0)roles.Select(3);};
            alliance.ItemSelected+=_=>participantPreset.Select(2);
            controller.ItemSelected+=_=>{if(controller.GetSelectedId()==0)
                foreach(var other in participantRows)if(other.Controller!=controller&&other.Controller.GetSelectedId()==0)SelectParticipantController(other.Controller,3);
                RefreshControllerFields();if(participantPreset.Selected==1)ApplyParticipantPreset();};
            participantRows.Add(new(row,controller,faction,alliance,rules,difficulty,profile,roles,income));
        }
        participantBudgetsButton=new Button{Text="Model budgets and timing",CustomMinimumSize=new(250,34)};form.AddChild(participantBudgetsButton);participantBudgetsButton.Pressed+=ShowParticipantBudgets;
        SetupParticipantBudgets();
        var placement=new Button{Text="Colors and starting positions"};form.AddChild(placement);placement.Pressed+=ShowParticipantPlacement;
        SetupParticipantPlacement();
        var copy=new HBoxContainer();form.AddChild(copy);
        copy.AddChild(new Label{Text="Copy AI from"});
        string[] seats={"Seat 1","Seat 2","Seat 3","Seat 4","Seat 5","Seat 6"};
        participantCopySource=LobbyChoice(seats,120);copy.AddChild(participantCopySource);
        copy.AddChild(new Label{Text="To"});
        participantCopyTarget=LobbyChoice(new[]{"All other active seats"}.Concat(seats).ToArray(),220);copy.AddChild(participantCopyTarget);
        participantCopyButton=new Button{Text="Copy AI settings",CustomMinimumSize=new(180,34)};copy.AddChild(participantCopyButton);
        participantCopyButton.Pressed+=CopyParticipantAi;
        participantCopyButton.TooltipText=Loc.T(LegacyModelDiagnostics?"Copy rules, difficulty, model role, connection and budgets. Seat identity and alliances stay unchanged.":"Copy rules and difficulty. Seat identity and alliances stay unchanged.");
        var positions=new HBoxContainer();form.AddChild(positions);
        participantSpawnPreview=new ParticipantSpawnPreview{CustomMinimumSize=new(380,155),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};positions.AddChild(participantSpawnPreview);
        var positionActions=new VBoxContainer();positions.AddChild(positionActions);
        positionActions.AddChild(new Label{Text="Assign numbered map position to"});
        participantPreviewSeat=LobbyChoice(seats,200);positionActions.AddChild(participantPreviewSeat);
        positionActions.AddChild(new Label{Text="Click a map number to move this seat.\nOccupied positions swap seats."});
        participantPreviewSeat.ItemSelected+=_=>RefreshParticipantSpawnPreview();
        participantBattlefield.ItemSelected+=_=>RefreshParticipantSpawnPreview();
        participantSpawnPreview.PositionClicked+=slot=>
        {
            int seat=participantPreviewSeat.Selected,count=participantCount.Selected+2;
            if(seat<0||seat>=count)return;
            int other=Array.IndexOf(participantSpawns,slot,0,count);
            if(other>=0)participantSpawns[other]=participantSpawns[seat];
            participantSpawns[seat]=slot;RefreshParticipantSpawnPreview();
        };
        participantLobbyError=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(950,48)};form.AddChild(participantLobbyError);
        form.AddChild(new Label{Text="Each owner has independent resources. Allied computers do not share control. Models are optional."});
        participantCount.ItemSelected+=_=>RefreshParticipantRows();participantPreset.ItemSelected+=_=>ApplyParticipantPreset();
        participantAdvanced.Toggled+=_=>RefreshAdvancedSettings();
        participantLobby.Confirmed+=()=>_=ConfirmParticipantMatch();
        participantLobby.Canceled+=()=>participantLobbyGeneration++;
        participantBattlefield.Select(5);
        RefreshParticipantRows();RefreshControllerFields();RefreshAdvancedSettings();BindParticipantForm(participantLobby);
    }
    private void RefreshAdvancedSettings()
    {
        bool advanced=participantAdvanced.ButtonPressed;
        participantShared.Visible=advanced;
        participantProfilesButton.Visible=participantBudgetsButton.Visible=advanced&&LegacyModelDiagnostics;
        foreach(int column in new[]{3,4,6,7,8})
        {
            participantColumnHeadings.GetChild<Control>(column).Visible=advanced&&(column<6||column==8||LegacyModelDiagnostics);
            foreach(var row in participantRows)row.Box.GetChild<Control>(column).Visible=advanced&&(column<6||column==8||LegacyModelDiagnostics);
        }
        participantCopyButton.GetParent<Control>().Visible=advanced;
    }
    private void RefreshControllerFields()
    {
        int count=participantCount.Selected+2;
        for(int id=0;id<participantRows.Count;id++)
        {
            var row=participantRows[id];bool rules=row.Controller.GetSelectedId()==3;
            row.Difficulty.Disabled=!rules;
            row.Profile.Disabled=row.Roles.Disabled=!rules;
        }
        participantJevKey.Visible=participantRows.Take(count).Any(row=>row.Controller.GetSelectedId()==1);
    }
    private void RefreshParticipantRows()
    {
        int count=participantCount.Selected+2;
        if(participantSpawns.Take(count).Any(slot=>slot>=count)||participantSpawns.Take(count).Distinct().Count()!=count)
            for(int i=0;i<6;i++)participantSpawns[i]=i;
        var usedColors=new System.Collections.Generic.HashSet<int>();
        for(int i=0;i<6;i++)
        {
            if(usedColors.Contains(participantColors[i]))participantColors[i]=Enumerable.Range(0,6).First(slot=>!usedColors.Contains(slot));
            usedColors.Add(participantColors[i]);
        }
        RefreshParticipantPlacementColors();
        for(int i=0;i<6;i++)
        {
            participantRows[i].Box.Visible=i<count;
            participantCopySource.SetItemDisabled(i,i>=count);participantCopyTarget.SetItemDisabled(i+1,i>=count);
        }
        for(int i=0;i<participantBattlefield.ItemCount;i++)participantBattlefield.SetItemDisabled(i,i>=5?WorldAtlas.Briefs[i-5].Players!=count:true);
        if(participantBattlefield.IsItemDisabled(participantBattlefield.Selected))
            participantBattlefield.Select(5+Array.FindIndex(WorldAtlas.Briefs,b=>b.Players==count));
        if(participantCopySource.Selected>=count)participantCopySource.Select(0);
        if(participantCopyTarget.Selected>count)participantCopyTarget.Select(0);
        for(int i=0;i<6;i++)participantPreviewSeat.SetItemDisabled(i,i>=count);
        if(participantPreviewSeat.Selected>=count)participantPreviewSeat.Select(0);
        RefreshControllerFields();
        RefreshParticipantSpawnPreview();
    }
    private void RefreshParticipantSpawnPreview()
    {
        if(participantSpawnPreview==null)return;
        participantSpawnPreview.Battlefield=(ParticipantMap)participantBattlefield.Selected;
        participantSpawnPreview.Count=participantCount.Selected+2;
        participantSpawnPreview.SelectedSeat=participantPreviewSeat.Selected;
        participantSpawnPreview.AssignedSpawns=participantSpawns.Take(participantSpawnPreview.Count).ToArray();
        participantSpawnPreview.SeatColors=participantColors.Take(participantSpawnPreview.Count).Select(slot=>new Color(ParticipantColors[slot])).ToArray();
        participantSpawnPreview.QueueRedraw();
    }
    private void CopyParticipantAi()
    {
        int count=participantCount.Selected+2,source=participantCopySource.Selected,target=participantCopyTarget.Selected-1;
        if(source<0||source>=count||target>=count)return;
        var from=participantRows[source];
        for(int id=0;id<count;id++)
        {
            if(id==source||(target>=0&&id!=target))continue;
            var row=participantRows[id];
            row.Rules.Select(from.Rules.Selected);row.Difficulty.Select(from.Difficulty.Selected);
            string profile=from.Profile.GetItemMetadata(from.Profile.Selected).AsString();
            int profileIndex=Enumerable.Range(0,row.Profile.ItemCount).FirstOrDefault(i=>row.Profile.GetItemMetadata(i).AsString()==profile);
            row.Profile.Select(profileIndex);row.Roles.Select(profileIndex==0?0:from.Roles.Selected);
            participantBudgetSettings[id]=participantBudgetSettings[source] with{};
        }
        participantLobbyError.Text=Loc.T("AI settings copied.");
    }
    private void ApplyParticipantPreset()
    {
        if(participantPreset.Selected==2)return;
        int human=participantRows.FindIndex(row=>row.Controller.GetSelectedId()==0);
        for(int i=0;i<6;i++)participantRows[i].Alliance.Select(participantPreset.Selected==1&&human>=0?(i==human?0:1):i);
    }
    private MatchParticipants ReadParticipantLobby()
    {
        return new(participantRows.Take(participantCount.Selected+2).Select((r,id)=>new ParticipantConfig(id,r.Alliance.Selected,
            r.Controller.GetSelectedId()==0?ParticipantController.LocalHuman:r.Controller.GetSelectedId() is 1 or 2?ParticipantController.ExternalAgent:ParticipantController.Computer,
            Factions.FromChoice(r.Faction.Selected),participantColors[id],participantSpawns[id],r.Difficulty.Selected switch{1=>OpponentDifficulty.Veteran,2=>OpponentDifficulty.Brutal,_=>OpponentDifficulty.Standard})
            {RuleSet=(RuleSet)r.Rules.Selected,IncomeShift=IncomeShifts[Math.Clamp(r.Income.Selected,0,IncomeShifts.Length-1)],ExternalProvider=r.Controller.GetSelectedId() switch{1=>AgentProvider.Jev,2=>AgentProvider.Laya,_=>(AgentProvider?)null},
            Model=LegacyModelDiagnostics&&r.Controller.GetSelectedId()==3?participantBudgetSettings[id] with{ProfileId=r.Profile.GetItemMetadata(r.Profile.Selected).AsString(),Roles=(ModelRole)r.Roles.Selected}:new()}),participantShared.ButtonPressed,(ParticipantMap)participantBattlefield.Selected);
    }
    private void AlignParticipantColumns()
    {
        for(int column=0;column<participantColumnHeadings.GetChildCount();column++)
        {
            var header=participantColumnHeadings.GetChild<Control>(column);
            float width=header.GetCombinedMinimumSize().X;
            foreach(var row in participantRows)width=Mathf.Max(width,row.Box.GetChild<Control>(column).GetCombinedMinimumSize().X);
            header.CustomMinimumSize=new(width,header.CustomMinimumSize.Y);
            foreach(var row in participantRows)
            {
                var cell=row.Box.GetChild<Control>(column);cell.CustomMinimumSize=new(width,cell.CustomMinimumSize.Y);
            }
        }
    }
    private void ShowParticipantLobby()
    {
        participantLobbyGeneration++;participantLobbyError.Text="";RefreshParticipantProfileChoices();RefreshParticipantSpawnPreview();AlignParticipantColumns();participantLobby.PopupCentered();
    }
    private async System.Threading.Tasks.Task ConfirmParticipantMatch()
    {
        if(participantLobbyPreparing)return;
        participantLobbyPreparing=true;
        int generation=participantLobbyGeneration;var startingWorld=sim;
        bool Current()=>IsInsideTree()&&participantLobby.Visible&&participantLobbyGeneration==generation&&sim==startingWorld;
        participantLobby.GetOkButton().Disabled=true;
        try
        {
            var config=ReadParticipantLobby();
            if(config.Players.Any(p=>p.ExternalProvider==AgentProvider.Jev)&&AiDataConsent.Require(participantLobby,"https://api.typesafe.ai/v1/systemone","battle observations and action choices",()=>{_ = ConfirmParticipantMatch();}))return;
            var jevKey=participantJevKey.Text.Trim();
            if(config.Players.Any(p=>p.ExternalProvider==AgentProvider.Jev)&&jevKey.Length==0)jevKey=LocalJevKey();
            if(config.Players.Any(p=>p.ExternalProvider==AgentProvider.Jev)&&jevKey.Length==0)
            {participantLobbyError.Text=Loc.T("Enter a Jev API key before starting.");return;}
            if(config.Players.Any(p=>p.ExternalProvider==AgentProvider.Laya)&&!LocalLayaReady())
            {participantLobbyError.Text=Loc.T("Start the local Laya service on port 18772 first.");return;}
            if(await PrepareParticipantProviders(config,Current)&&Current())
            {
                StartParticipantMatch(config,jevKey);
                participantJevKey.Text="";participantLobby.Hide();
            }
        }
        catch(ArgumentException){participantLobbyError.Text=Loc.T("Choose at least two opposing alliances and a connection for each enabled model.");}
        finally{participantLobbyPreparing=false;if(IsInsideTree())participantLobby.GetOkButton().Disabled=false;}
    }
    private void StartParticipantMatch(MatchParticipants config,string? externalKey=null)
    {
        StopParticipantModels();StopParticipantExternalDrivers();lastParticipantMatch=config;
        // Share ordinary battle reset paths; replace the world before the next frame.
        StartMatch();sim=new Simulation(participants:config,adaptiveParticipantLayout:true,startingCredits:startingFunds,wideOreFields:true,officeGarrisons:true);model=RulesOnlyModel;
        spectatorOwner=-1;selection.ClearTargets();placing=null;ResetBattleCamera();RefreshTerrainStyle();
        if(externalKey!=null)participantSessionJevKey=externalKey;
        if(config.Players.Any(p=>p.ExternalProvider!=null))StartParticipantExternalDrivers(config,participantSessionJevKey);
        SaveParticipantSetup(config);UpdateParticipantView();
    }
}
