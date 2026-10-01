// CampaignMenu.cs — 战役页面：任务列表（按顺序解锁，标出已完成）、地图编辑器导出的自定义任务、任务简报与目标，以及开始任务。
// 学习顺序：Scripts/Infrastructure/Campaign/MissionCatalog.cs → 当前文件 → Scripts/Presentation/Campaign/MissionView.cs。
// 使用方式：Main 的分文件共享同一场景实例；主菜单的“战役”按钮打开本页，开始任务经 Simulation.ForMission 建立世界后交给 StartBattleWorld。
// 阅读入口：SetupCampaignMenu、ShowCampaignMenu、SelectCampaignMission、StartCampaignMission、NextCampaignMission。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、docs/CAMPAIGN.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

public partial class Main
{
    private Control campaignMenu=null!;
    private VBoxContainer campaignRows=null!;
    private Label campaignTitle=null!,campaignMeta=null!,campaignBriefing=null!,campaignObjectives=null!,campaignProblem=null!;
    private Button campaignStart=null!;
    private IReadOnlyList<MissionDefinition> campaignMissions=Array.Empty<MissionDefinition>();
    private IReadOnlyList<MissionDefinition> customMissions=Array.Empty<MissionDefinition>();
    private MissionDefinition? campaignSelected;

    private void SetupCampaignMenu()
    {
        campaignMenu=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.88f),Visible=false};ui.AddChild(campaignMenu);
        var box=Panel(campaignMenu,Vector2.Zero,new(980,640),new Color(UiPalette.Surface));
        MenuLabel(box,"CAMPAIGN",new(28,16),new(600,36),26,cyan);
        MenuLabel(box,"Short missions with objectives. Each one you finish opens the next.",new(28,58),new(700,20),12,muted);
        var list=new ScrollContainer{Position=new(28,96),Size=new(320,470),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};box.AddChild(list);
        campaignRows=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};list.AddChild(campaignRows);
        campaignTitle=MenuLabel(box,"",new(372,96),new(580,34),22);
        campaignMeta=MenuLabel(box,"",new(372,132),new(580,18),11,muted);
        campaignBriefing=MenuLabel(box,"",new(372,158),new(580,150),13);
        campaignBriefing.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        MenuLabel(box,"OBJECTIVES",new(372,318),new(580,16),10,muted);
        campaignObjectives=MenuLabel(box,"",new(372,338),new(580,150),13);
        campaignObjectives.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        campaignProblem=MenuLabel(box,"",new(28,572),new(560,20),10,new Color(UiPalette.Warning));
        campaignStart=ButtonAt(box,"Start mission  →",new(620,520),new(332,40),()=>{if(campaignSelected!=null)StartCampaignMission(campaignSelected);});
        StylePrimaryAction(campaignStart);
        ButtonAt(box,"Back",new(620,574),new(332,32),()=>campaignMenu.Visible=false);
    }

    private void ShowCampaignMenu()
    {
        campaignMissions=MissionCatalog.BuiltIn();
        customMissions=MissionCatalog.Custom();
        var done=MissionCatalog.Completed();
        foreach(var child in campaignRows.GetChildren()){campaignRows.RemoveChild(child);child.QueueFree();}
        MissionDefinition? first=null;
        for(int i=0;i<campaignMissions.Count;i++)
        {
            var mission=campaignMissions[i];bool open=MissionCatalog.Unlocked(campaignMissions,i,done);
            string state=done.Contains(mission.Id)?Loc.T("complete"):open?"":Loc.T("locked");
            AddCampaignRow($"{i+1}.  {Loc.T(mission.Title)}"+(state==""?"":$"  /  {state}"),mission,!open);
            if(open&&!done.Contains(mission.Id))first??=mission;
        }
        if(customMissions.Count>0)
        {
            var header=new Label{Text=Loc.T("YOUR MISSIONS / map editor")};header.AddThemeFontSizeOverride("font_size",10);header.AddThemeColorOverride("font_color",muted);
            campaignRows.AddChild(header);
            foreach(var mission in customMissions)AddCampaignRow(mission.Title+(done.Contains(mission.Id)?$"  /  {Loc.T("complete")}":""),mission,false);
        }
        campaignProblem.Text=MissionCatalog.Problems.Count==0?"":Loc.F("{0} mission files could not be read.",MissionCatalog.Problems.Count);
        campaignProblem.TooltipText=string.Join("\n",MissionCatalog.Problems);
        SelectCampaignMission(first??campaignMissions.LastOrDefault()??customMissions.FirstOrDefault());
        campaignMenu.Visible=true;campaignMenu.MoveToFront();ApplyResponsiveLayout();
    }

    private void AddCampaignRow(string text,MissionDefinition mission,bool locked)
    {
        var row=new Button{Text=text,CustomMinimumSize=new(300,32),ClipText=true,Alignment=HorizontalAlignment.Left,Disabled=locked,ToggleMode=true,FocusMode=Control.FocusModeEnum.All};
        row.AddThemeFontSizeOverride("font_size",13);
        row.SetMeta("mission",mission.Id);
        row.Pressed+=()=>SelectCampaignMission(mission);
        campaignRows.AddChild(row);
    }

    private static string ObjectiveLine(MissionObjective objective)=>(objective.Primary?"":Loc.T("Optional: "))+Loc.T(objective.Text);

    private void SelectCampaignMission(MissionDefinition? mission)
    {
        campaignSelected=mission;
        foreach(var row in campaignRows.GetChildren().OfType<Button>())row.SetPressedNoSignal(mission!=null&&(string)row.GetMeta("mission")==mission.Id);
        campaignStart.Disabled=mission==null;
        if(mission==null){campaignTitle.Text=Loc.T("No missions found");campaignMeta.Text=campaignBriefing.Text=campaignObjectives.Text="";return;}
        campaignTitle.Text=Loc.T(mission.Title);
        string map=mission.MapName!=null?Loc.T(mission.MapName):Loc.T("Custom map");
        campaignMeta.Text=Loc.F("{0}  /  {1} vs {2}  /  ${3}",map,Factions.Name(Enum.Parse<Faction>(mission.PlayerFaction)),Factions.Name(Enum.Parse<Faction>(mission.EnemyFaction)),mission.StartingCredits);
        campaignBriefing.Text=Loc.T(mission.Briefing);
        campaignObjectives.Text=string.Join("\n",mission.Objectives.Where(o=>!o.Hidden).Select(o=>"•  "+ObjectiveLine(o)));
    }

    private void StartCampaignMission(MissionDefinition mission)
    {
        Simulation world;
        try{world=Simulation.ForMission(mission,MissionCatalog.MapFor(mission));}
        catch(Exception error)when(error is ArgumentException or System.IO.IOException or System.IO.InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException)
        {campaignProblem.Text=Loc.T("This mission could not be started:")+" "+error.Message;return;}
        campaignMenu.Visible=false;
        StartBattleWorld(world);
        if(world.Participants!=null){spectatorOwner=-1;UpdateParticipantView();}
        lastEvent=Loc.T(mission.Title);
    }

    /// <summary>The shipped mission after this one, if it is one of them.</summary>
    private MissionDefinition? NextCampaignMission(MissionDefinition mission)
    {
        if(campaignMissions.Count==0)campaignMissions=MissionCatalog.BuiltIn();
        int index=campaignMissions.ToList().FindIndex(m=>m.Id==mission.Id);
        return index>=0&&index+1<campaignMissions.Count?campaignMissions[index+1]:null;
    }
}
