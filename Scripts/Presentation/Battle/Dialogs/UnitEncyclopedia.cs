// UnitEncyclopedia.cs — 显示单位图鉴、角色与选中单位的详细资料。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupEncyclopedia、OpenEncyclopedia、RefreshEncyclopedia、EncyclopediaRole。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;

// 本分文件负责：显示单位图鉴、角色与选中单位的详细资料；与同名 partial 类型共享状态。
public partial class Main
{
    private Control encyclopedia=null!;
    private ItemList encyclopediaList=null!;
    private OptionButton encyclopediaFaction=null!;
    private RichTextLabel encyclopediaDetails=null!;
    private TextureRect encyclopediaImage=null!;
    private CatalogGlyph encyclopediaGlyph=null!;
    private Simulation encyclopediaRules=null!;
    private Kind[] encyclopediaKinds=Array.Empty<Kind>();
    private void SetupEncyclopedia(Control box)
    {
        ButtonAt(box,"Unit encyclopedia",new(920,22),new(230,36),OpenEncyclopedia);
        encyclopedia=new Control{Position=new(24,132),Size=new(1130,390),Visible=false};box.AddChild(encyclopedia);
        encyclopediaFaction=new OptionButton{Position=Vector2.Zero,Size=new(260,36)};encyclopedia.AddChild(encyclopediaFaction);
        encyclopediaFaction.ItemSelected+=_=>RefreshEncyclopedia();
        encyclopediaList=new ItemList{Position=new(0,48),Size=new(260,342)};encyclopedia.AddChild(encyclopediaList);
        encyclopediaList.ItemSelected+=index=>ShowEncyclopediaUnit((int)index);
        encyclopediaImage=new TextureRect{Position=new(280,60),Size=new(124,104),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered};encyclopedia.AddChild(encyclopediaImage);
        encyclopediaGlyph=new CatalogGlyph{Position=new(290,70),Size=new(34,28),Scale=new(3,3),MouseFilter=Control.MouseFilterEnum.Ignore};encyclopedia.AddChild(encyclopediaGlyph);
        encyclopediaDetails=new RichTextLabel{Position=new(430,0),Size=new(700,390),BbcodeEnabled=false,ScrollActive=true};
        encyclopediaDetails.AddThemeFontSizeOverride("normal_font_size",16);encyclopediaDetails.AddThemeColorOverride("default_color",new Color(UiPalette.Ink));encyclopedia.AddChild(encyclopediaDetails);
    }
    private void OpenEncyclopedia()
    {
        encyclopediaRules=running?sim:new Simulation(participants:MatchParticipants.FreeForAll(2,true),adaptiveParticipantLayout:true){ComputerEnabled=false};
        encyclopediaFaction.Clear();foreach(var faction in Factions.Playable)encyclopediaFaction.AddItem(Factions.Name(faction));
        encyclopediaFaction.Select(Factions.ChoiceOf(sim.Teams[LocalOwner].Faction));
        manualText.Visible=false;encyclopedia.Visible=true;
        foreach(var tab in manualTabs)tab.SetPressedNoSignal(false);
        RefreshEncyclopedia();
    }
    private void RefreshEncyclopedia()
    {
        int selected=encyclopediaList.GetSelectedItems().FirstOrDefault(-1);
        Kind? previous=selected>=0&&selected<encyclopediaKinds.Length?encyclopediaKinds[selected]:null;
        var faction=Factions.FromChoice(encyclopediaFaction.Selected);
        encyclopediaKinds=Content.Definitions.Keys.Where(kind=>FactionRoster.Get(faction,kind).Available).OrderBy(kind=>Content.Get(kind).Producer!=null).ThenBy(kind=>(int)kind).ToArray();
        encyclopediaList.Clear();foreach(var kind in encyclopediaKinds)encyclopediaList.AddItem(Factions.UnitName(kind,faction));
        int index=previous.HasValue?Array.IndexOf(encyclopediaKinds,previous.Value):0;if(index<0)index=0;
        encyclopediaList.Select(index);encyclopediaList.EnsureCurrentIsVisible();ShowEncyclopediaUnit(index);
    }
    private string EncyclopediaRole(Faction faction,Kind kind)
    {
        string role=encyclopediaRules.UnitRoleDescription(faction,kind);if(role.Length>0)return role;
        return Loc.T(kind switch
        {
            Kind.Base=>"Command core / keep it alive to remain in the battle. Establishes your initial construction area.",
            Kind.PowerPlant=>"Power supply / supports production and defenses. Protect it to avoid low-power penalties.",
            Kind.Refinery=>"Ore delivery and harvester production / place near reachable deposits and keep access clear.",
            Kind.Barracks=>"Infantry production / trains rifle and rocket teams for scouting, relay capture and combat.",
            Kind.Factory=>"Vehicle production / unlocks armor, siege and repair vehicles and advanced technology.",
            Kind.DroneBay=>"Aircraft production and paid servicing / repairs one nearby aircraft while powered.",
            Kind.Shipyard=>"Naval production and paid servicing / requires a valid shoreline and open water exits.",
            Kind.Turret=>"Ground defense / protects nearby structures. Aircraft and long-range siege can bypass its fire.",
            Kind.Sentinel=>"Air and missile defense / needs full power. Ground forces can overwhelm it.",
            _=>""
        });
    }
    private void ShowEncyclopediaUnit(int index)
    {
        if(index<0||index>=encyclopediaKinds.Length)return;
        var kind=encyclopediaKinds[index];var faction=Factions.FromChoice(encyclopediaFaction.Selected);
        var variant=FactionRoster.Get(faction,kind);var definition=variant.Economy;
        encyclopediaGlyph.Kind=kind;encyclopediaGlyph.TurretPlatform=turretPlatformTexture;SetFactionGlyph(encyclopediaGlyph,faction);encyclopediaGlyph.QueueRedraw();
        encyclopediaImage.Texture=variant.Movement==MovementClass.Static?BuildingSprite(kind,faction).Texture:null;
        encyclopediaImage.Visible=encyclopediaImage.Texture!=null;encyclopediaGlyph.Visible=!encyclopediaImage.Visible;
        var lines=new System.Collections.Generic.List<string>{Factions.UnitName(kind,faction),Factions.Name(faction),"",
            Loc.F("Cost: ${0} / Build time: {1}s",definition.Cost,definition.Seconds),
            Loc.F("Health: {0} / Speed: {1:0.##} / Range: {2:0.##}",variant.Health,variant.Speed,variant.Range)};
        if(definition.Producer is {} producer)lines.Add(Loc.F("Produced at: {0}",Factions.UnitName(producer,faction)));
        if(definition.Prereq is {} prerequisite)lines.Add(Loc.F("Requires: {0}",Factions.UnitName(prerequisite,faction)));
        if(definition.Power!=0)lines.Add(Loc.F("Power: {0}",definition.Power));
        lines.Add("");lines.Add(EncyclopediaRole(faction,kind));
        lines.AddRange(encyclopediaRules.UnitAbilities(faction,kind).Select(Loc.T));
        lines.Add("");lines.Add(Loc.T(running?"Abilities follow this battle's saved rules.":"Abilities shown for new battles."));
        encyclopediaDetails.Text=string.Join("\n",lines);encyclopediaDetails.ScrollToLine(0);
    }
}
