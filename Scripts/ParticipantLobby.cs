using Godot;
using System;
using System.Linq;

namespace SignalFront;
public partial class Main
{
    private HBoxContainer participantColumnHeadings=null!;
    private AcceptDialog participantLobby=null!;
    private OptionButton participantCount=null!,participantPreset=null!;
    private OptionButton participantCopySource=null!,participantCopyTarget=null!;
    private Button participantCopyButton=null!;
    private CheckBox participantHuman=null!,participantShared=null!;
    private Label participantLobbyError=null!;
    private sealed record LobbyRow(HBoxContainer Box,OptionButton Faction,OptionButton Alliance,OptionButton Rules,OptionButton Difficulty,OptionButton Profile,OptionButton Roles);
    private readonly System.Collections.Generic.List<LobbyRow> participantRows=new();
    private MatchParticipants? lastParticipantMatch;
    private OptionButton participantBattlefield=null!;
    private int participantLobbyGeneration;
    private bool participantLobbyPreparing;
    private static OptionButton LobbyChoice(string[] choices,float width)
    {
        var option=new OptionButton{CustomMinimumSize=new(width,34),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        foreach(var choice in choices)option.AddItem(ParticipantChoiceText(choice));option.SetMeta("participant_choices",choices);return option;
    }
    private void SetupParticipantLobby()
    {
        participantLobby=new AcceptDialog{Title=Loc.T("Custom battle / 2–6 participants"),Size=new(1100,500),Exclusive=true,DialogHideOnOk=false,Theme=CreateDialogTheme()};
        AddChild(participantLobby);AlignDialogActions(participantLobby);participantLobby.GetOkButton().Text="Start custom battle";
        var form=new VBoxContainer();participantLobby.AddChild(form);
        var mapSettings=new HBoxContainer();form.AddChild(mapSettings);
        participantBattlefield=LobbyChoice(new[]{"Convergence","Tidal Ring"},300);mapSettings.AddChild(participantBattlefield);
        mapSettings.AddChild(new Label{Text="Starting credits"});mapSettings.AddChild(StartingFundsChoice());
        var settings=new HBoxContainer();form.AddChild(settings);
        participantCount=LobbyChoice(new[]{"2","3","4","5","6"},70);participantCount.Select(1);settings.AddChild(participantCount);
        participantPreset=LobbyChoice(new[]{"Free for all","Player versus computers","Custom alliances"},230);settings.AddChild(participantPreset);
        participantHuman=new CheckBox{Text="Play as seat 1",ButtonPressed=true};settings.AddChild(participantHuman);
        participantShared=new CheckBox{Text="Share alliance vision"};settings.AddChild(participantShared);
        var profiles=new Button{Text="Model connections"};settings.AddChild(profiles);profiles.Pressed+=ShowParticipantProfiles;
        var headings=new HBoxContainer();participantColumnHeadings=headings;form.AddChild(headings);
        string[] names={"Seat","Faction","Alliance","Rule set","Difficulty","Model connection","Model role"};
        float[] widths={42,120,65,155,105,205,165};
        for(int i=0;i<names.Length;i++)headings.AddChild(new Label{Text=names[i],CustomMinimumSize=new(widths[i],25),SizeFlagsHorizontal=i==0?Control.SizeFlags.Fill:Control.SizeFlags.ExpandFill});
        for(int id=0;id<6;id++)
        {
            var row=new HBoxContainer();form.AddChild(row);row.AddChild(new Label{Text=(id+1).ToString(),CustomMinimumSize=new(widths[0],34),Modulate=new Color(ParticipantColors[id])});
            var faction=LobbyChoice(Factions.Playable.Select(Factions.SourceName).ToArray(),widths[1]);faction.Select(id%Factions.Playable.Count);row.AddChild(faction);
            var alliance=LobbyChoice(new[]{"1","2","3","4","5","6"},widths[2]);alliance.Select(id);row.AddChild(alliance);
            var rules=LobbyChoice(new[]{"Balanced","Rush","Counterattack","Expansion"},widths[3]);row.AddChild(rules);
            var difficulty=LobbyChoice(Enum.GetValues<OpponentDifficulty>().Select(d=>d.ToString()).ToArray(),widths[4]);row.AddChild(difficulty);
            var profile=LobbyChoice(new[]{"Rules only"},widths[5]);profile.SetItemMetadata(0,"");row.AddChild(profile);
            var roles=LobbyChoice(new[]{"Off","Strategy","Tactics","Strategy + tactics"},widths[6]);row.AddChild(roles);
            profile.ItemSelected+=_=>{if(profile.Selected==0)roles.Select(0);else if(roles.Selected==0)roles.Select(3);};
            alliance.ItemSelected+=_=>participantPreset.Select(2);
            participantRows.Add(new(row,faction,alliance,rules,difficulty,profile,roles));
        }
        var budgets=new Button{Text="Model budgets and timing",CustomMinimumSize=new(250,34)};form.AddChild(budgets);budgets.Pressed+=ShowParticipantBudgets;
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
        participantCopyButton.TooltipText=Loc.T("Copy rules, difficulty, model role, connection and budgets. Seat identity and alliances stay unchanged.");
        participantLobbyError=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(950,48)};form.AddChild(participantLobbyError);
        form.AddChild(new Label{Text="Each owner has independent resources. Allied computers do not share control. Models are optional."});
        participantCount.ItemSelected+=_=>RefreshParticipantRows();participantPreset.ItemSelected+=_=>ApplyParticipantPreset();
        participantLobby.Confirmed+=()=>_=ConfirmParticipantMatch();
        participantLobby.Canceled+=()=>participantLobbyGeneration++;
        RefreshParticipantRows();BindParticipantForm(participantLobby);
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
        if(participantCopySource.Selected>=count)participantCopySource.Select(0);
        if(participantCopyTarget.Selected>count)participantCopyTarget.Select(0);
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
        for(int i=0;i<6;i++)participantRows[i].Alliance.Select(participantPreset.Selected==1&&i>0?1:i);
    }
    private MatchParticipants ReadParticipantLobby()
    {
        return new(participantRows.Take(participantCount.Selected+2).Select((r,id)=>new ParticipantConfig(id,r.Alliance.Selected,
            id==0&&participantHuman.ButtonPressed?ParticipantController.LocalHuman:ParticipantController.Computer,
            Factions.FromChoice(r.Faction.Selected),participantColors[id],participantSpawns[id],(OpponentDifficulty)r.Difficulty.Selected)
            {RuleSet=(RuleSet)r.Rules.Selected,Model=participantBudgetSettings[id] with{ProfileId=r.Profile.GetItemMetadata(r.Profile.Selected).AsString(),Roles=(ModelRole)r.Roles.Selected}}),participantShared.ButtonPressed,(ParticipantMap)participantBattlefield.Selected);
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
        participantLobbyGeneration++;participantLobbyError.Text="";RefreshParticipantProfileChoices();AlignParticipantColumns();participantLobby.PopupCentered();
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
            if(await PrepareParticipantProviders(config,Current)&&Current()){StartParticipantMatch(config);participantLobby.Hide();}
        }
        catch(ArgumentException){participantLobbyError.Text=Loc.T("Choose at least two opposing alliances and a connection for each enabled model.");}
        finally{participantLobbyPreparing=false;if(IsInsideTree())participantLobby.GetOkButton().Disabled=false;}
    }
    private void StartParticipantMatch(MatchParticipants config)
    {
        StopParticipantModels();lastParticipantMatch=config;
        // Share ordinary battle reset paths; replace the world before the next frame.
        StartMatch();sim=new Simulation(participants:config,adaptiveParticipantLayout:true,startingCredits:startingFunds,wideOreFields:true);model=RulesOnlyModel;
        spectatorOwner=-1;selected.Clear();placing=null;ResetBattleCamera();RefreshTerrainStyle();
        SaveParticipantSetup(config);UpdateParticipantView();
    }
}
