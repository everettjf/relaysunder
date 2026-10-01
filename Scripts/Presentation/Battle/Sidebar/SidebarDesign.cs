// SidebarDesign.cs — 统一目录卡片、阵营图标和侧栏文本样式。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：StyleCatalogButton、SetFactionGlyph、SetCatalogContent、ShortProducer。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：统一目录卡片、阵营图标和侧栏文本样式；与同名 partial 类型共享状态。
public partial class Main
{
    private Button buildModeButton=null!,trainModeButton=null!,aiControlButton=null!,holdControlButton=null!,repairControlButton=null!,salvageControlButton=null!,cancelControlButton=null!,armyControlButton=null!;
    private Label selectionCaption=null!,selectionHelp=null!;
    private MenuButton battleOptions=null!;
    private bool BattleSuspended=>paused||(battleOptions?.GetPopup().Visible??false);
    private readonly System.Collections.Generic.Dictionary<Button,(Label Name,Label Price,Label Status)> catalogLabels=new();
    private readonly System.Collections.Generic.Dictionary<Button,CatalogProgress> catalogProgress=new();
    private readonly System.Collections.Generic.Dictionary<Button,CatalogClock> catalogClocks=new();
    private readonly System.Collections.Generic.Dictionary<Button,(Kind Kind,TextureRect Image)> catalogImages=new();
    private void StyleCatalogButton(Button button,Kind kind)
    {
        button.Alignment=HorizontalAlignment.Left;button.ClipContents=true;button.ClipText=true;
        // The classic sidebar acts when the button goes down, so rapid clicks queue at the speed they are made.
        button.ActionMode=BaseButton.ActionModeEnum.Press;
        button.AddThemeFontSizeOverride("font_size",11);
        foreach(var state in new[]{"normal","hover","pressed","disabled"})
        {
            var surface=InterfaceSurface(state switch{"hover"=>UiPalette.Hover,"pressed"=>UiPalette.Hover,"disabled"=>UiPalette.Surface,_=>UiPalette.Raised},"00000000",4);
            if(state is "normal" or "hover")AddLift(surface,3,.14f);
            surface.BorderWidthLeft=2;surface.BorderWidthRight=surface.BorderWidthTop=surface.BorderWidthBottom=0;
            surface.BorderColor=new Color(state is "hover" or "pressed"?UiPalette.Orange:"00000000");
            button.AddThemeStyleboxOverride(state,surface);
        }
        foreach(var state in new[]{"font_color","font_hover_color","font_pressed_color","font_disabled_color","font_focus_color"})button.AddThemeColorOverride(state,Colors.Transparent);
        var thumbnail=kind switch
        {
            Kind.PowerPlant=>fusionTexture,Kind.Refinery=>refineryTexture,Kind.Barracks=>barracksTexture,
            Kind.Factory=>factoryTexture,Kind.DroneBay=>droneBayTexture,Kind.PhotonArray=>photonTexture,
            Kind.StormConduit=>FactionBuildingTexture(kind,Faction.Bastion),
            Kind.MissileSilo=>FactionBuildingTexture(kind,Faction.Veil),
            Kind.SignalSpire=>FactionBuildingTexture(kind,Faction.Resonance),_=>null
        };
        if(thumbnail!=null)
        {
            var image=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Texture=CatalogThumbnail(kind,sim.Teams[LocalOwner].Faction)??thumbnail,Position=new(6,2),Size=new(70,38),
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter=Control.MouseFilterEnum.Ignore};
            button.AddChild(image);catalogImages[button]=(kind,image);
        }
        else button.AddChild(new CatalogGlyph{Kind=kind,TurretPlatform=kind==Kind.Turret?turretPlatformTexture:null,Position=new(6,2),Size=new(70,38),MouseFilter=Control.MouseFilterEnum.Ignore});
        var name=LabelAt(button,"",new(6,40),new(116,20),11,UiPalette.Foreground);
        name.AutowrapMode=TextServer.AutowrapMode.Off;name.MaxLinesVisible=1;name.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        var price=LabelAt(button,"",new(76,5),new(46,14),10,UiPalette.Foreground);price.HorizontalAlignment=HorizontalAlignment.Right;
        var status=LabelAt(button,"",new(6,61),new(116,13),9,Colors.White);
        status.AutowrapMode=TextServer.AutowrapMode.Off;status.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;status.Size=new(116,13);
        var clock=new CatalogClock{Position=Vector2.Zero,Size=new(CatalogCardWidth,CatalogCardHeight),MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false};
        button.AddChild(clock);catalogClocks[button]=clock;
        var progress=new CatalogProgress{Position=new(6,75),Size=new(116,2),MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false};
        button.AddChild(progress);catalogProgress[button]=progress;
        catalogLabels[button]=(name,price,status);
        queueBadges[button]=LabelAt(button,"",new(80,23),new(42,16),11,UiPalette.Foreground);
    }
    private void SetFactionGlyph(CatalogGlyph glyph,Faction faction)
    {
                // Static faction structures use the same art as their battlefield and encyclopedia.
                // The conventional turret retains its live gun-over-platform composition.
                glyph.SetBuildingTexture(glyph.Kind==Kind.Turret?null:CatalogThumbnail(glyph.Kind,faction));
                if(glyph.Faction!=faction){glyph.Faction=faction;glyph.QueueRedraw();}
                if(glyph.Kind==Kind.Tank&&factionTankAtlases.TryGetValue(faction,out var tank))glyph.SetAtlas(tank.Hull,tank.Turret,tank.Frame);
                else if(glyph.Kind==Kind.Artillery&&factionArtilleryAtlases.TryGetValue(faction,out var siege))glyph.SetAtlas(siege.Hull,siege.Turret,siege.Frame);
                else if(glyph.Kind==Kind.Hornet&&factionAircraftAtlases.TryGetValue(faction,out var aircraft))glyph.SetAtlas(aircraft.Body,null,aircraft.Frame);
                else if(factionRenderedBodies.TryGetValue((faction,glyph.Kind),out var body))glyph.SetAtlas(body.Body,null,body.Frame);
                else if(glyph.Kind==Kind.Medic&&factionRepairAtlases.TryGetValue(faction,out var repair))glyph.SetAtlas(repair.Body,null,repair.Frame);
                else if(glyph.Kind==Kind.Harvester&&factionHarvesterAtlases.TryGetValue(faction,out var harvester))glyph.SetAtlas(harvester.Body,null,harvester.Frame);
                else glyph.SetAtlas(null,null,0);
    }
    private void SetCatalogContent(Button button,string name,int price,CatalogStatus status,bool unavailable)
    {
        if(catalogImages.TryGetValue(button,out var icon))
            icon.Image.Texture=CatalogThumbnail(icon.Kind,sim.Teams[LocalOwner].Faction)??icon.Image.Texture;
        foreach(var child in button.GetChildren())
            if(child is CatalogGlyph glyph)
            {
                SetFactionGlyph(glyph,sim.Teams[LocalOwner].Faction);
            }
        string shown=status.Text();
        string compact=CompactCatalogStatus(status);
        button.Text=Loc.F("{0}   ${1}\n{2}",name,price,shown);button.AccessibilityName=Loc.F("{0}, {1} credits. {2}",name,price,shown);
        var labels=catalogLabels[button];labels.Name.Text=name;labels.Price.Text=$"${price}";labels.Status.Text=status.Key=="{0}s / Queue {1}/5"?Loc.F("Queue {0}/5",status.Args[1]):compact;
        // The warning colour keys off the template, not the rendered words, so it survives a language switch.
        labels.Status.AddThemeColorOverride("font_color",unavailable||status.Key.StartsWith("BLACKOUT")||status.Key.StartsWith("LOW POWER")?new Color(UiPalette.Warning):new Color(UiPalette.Muted));
        labels.Name.AddThemeColorOverride("font_color",new Color(unavailable?UiPalette.Muted:UiPalette.Text));
        labels.Price.AddThemeColorOverride("font_color",new Color(unavailable?UiPalette.Muted:UiPalette.Text));
    }
    // A catalog line is a template plus its values: the button needs the short form, the tooltip needs the
    // full one, and both have to be rendered in the language that is active when they are drawn.
    internal readonly record struct CatalogStatus(string Key,object[] Args)
    {
        public string Text()=>Loc.F(Key,Args);
    }
    private static string ShortProducer(Kind kind)=>kind switch
    {
        Kind.Factory=>"Factory",Kind.Shipyard=>"Shipyard",Kind.Barracks=>"Barracks",
        Kind.DroneBay=>"Drone bay",Kind.Refinery=>"Refinery",_=>Content.Get(kind).Name
    };
    private static string CompactCatalogStatus(CatalogStatus status)
    {
        if(status.Key=="Needs completed {0}")return Loc.F("Needs {0}",status.Args[0]);
        string? shortForm=status.Key switch
        {
            "Requires completed photon array."=>"Needs Photon array",
            "Requires completed vehicle factory."=>"Needs Factory",
            "Bastion technology only."=>"Needs Bastion tech",
            "Veil technology only."=>"Needs Veil tech",
            "Resonance technology only."=>"Needs Resonance tech",
            "Requires completed barracks."=>"Needs Barracks",
            "This map has no navigable sea."=>"No sea on this map",
            "Unit cap includes queued units"=>"Unit cap reached",
            "BLACKOUT / orders will wait"=>"Blackout / waiting",
            "LOW POWER / 35% speed"=>"Low power / 35%",
            "Queue full (5)."=>"Queue full / 5",
            "Match has ended."=>"Match ended",
            _=>null
        };
        return shortForm!=null?Loc.T(shortForm):status.Text();
    }
    private void SetupBattleOptions()
    {
        battleOptions=new MenuButton{Text=Loc.T("Menu"),Position=new(219,20),Size=new(55,26),FocusMode=Control.FocusModeEnum.None};
        battleOptions.AddThemeFontSizeOverride("font_size",11);sidebar.AddChild(battleOptions);Loc.Bind(battleOptions,"Menu");
        battleOptions.AboutToPopup+=()=>{dragging=false;panningBattle=false;minimapDragging=minimapRightHeld=false;};
        var popup=battleOptions.GetPopup();popup.AddThemeFontSizeOverride("font_size",13);
        void AddItem(string text,int id)
        {popup.AddItem(Loc.T(text),id);popup.SetItemMetadata(popup.ItemCount-1,text);}
        popup.FocusExited+=()=>Callable.From(CheckBattleMenuFocus).CallDeferred();
        AddItem("Pause / resume   Pause",0);popup.AddSeparator();
        AddItem("Save game   F5",1);AddItem("Load game   F9",2);AddItem("Settings   F10",3);
        AddItem("Field manual [F1]",7);AddItem("AI monitor [F8]",8);
        popup.AddSeparator();AddItem("Main menu",4);AddItem("Surrender",5);AddItem("Quit game",6);
        popup.IdPressed+=id=>{switch(id){case 0:TogglePause();break;case 1:QuickSave();break;case 2:QuickLoad();break;case 3:ToggleAudioSettings();break;case 4:RequestMainMenu();break;case 5:if(running&&!sim.Finished&&!IsParticipantSpectator)battle.Commands.Execute(new SurrenderCommand(LocalOwner),out _);break;case 6:RequestQuit();break;case 7:ToggleFieldManual();break;case 8:if(running&&!drillMode&&!sim.Finished)ToggleAiMonitor();break;}};
    }
    private void RefreshBattleMenuLanguage()
    {
        if(battleOptions==null)return;
        var popup=battleOptions.GetPopup();
        for(int i=0;i<popup.ItemCount;i++)
            if(!popup.IsItemSeparator(i))popup.SetItemText(i,Loc.T(popup.GetItemMetadata(i).AsString()));
    }
    private void UpdateSidebarSelection()
    {
        var troops=sim.Units.Count(u=>u.Alive&&u.Team==LocalOwner&&!u.Building&&selected.Contains(u.Id));
        var building=SelectedBuilding();bool hasTroops=troops>0,hasBuilding=building!=null&&!hasTroops;
        var firstTroop=hasTroops?sim.Units.First(u=>u.Alive&&u.Team==LocalOwner&&!u.Building&&selected.Contains(u.Id)):null;
        selectionCaption.Text=troops==1?Loc.F("{0} / UNIT COMMAND",firstTroop!.Name.ToUpperInvariant()):hasTroops?Loc.F("UNIT COMMAND / {0} SELECTED",troops):hasBuilding?building!.Name.ToUpperInvariant():Loc.T("FIELD COMMAND");
        selectionHelp.Visible=true;
        selectionHelp.Size=new(268,hasTroops?16:34);
        foreach(var button in new[]{aiControlButton,holdControlButton,unitAiLevelButton,retreatPolicyButton})button.Visible=hasTroops;
        repairControlButton.Visible=salvageControlButton.Visible=hasBuilding&&building!.Ready;
        repairControlButton.Text=Loc.T(building?.RepairEnabled==true?"Repair: on":"Repair");
        bool commandsUnavailable=!running||sim.Finished||BattleSuspended;
        aiControlButton.Disabled=holdControlButton.Disabled=commandsUnavailable||!hasTroops;
        repairControlButton.Disabled=cancelControlButton.Disabled=commandsUnavailable||!hasBuilding;
        salvageControlButton.Disabled=commandsUnavailable||!hasBuilding||building?.Kind==Kind.Base;
        cancelControlButton.Visible=hasBuilding&&(!building!.Ready||building.Queue.Count>0);
        cancelControlButton.Text=Loc.T(building?.Ready==false?"Cancel build / 75% refund":"Cancel last unit / full refund");
        UpdateManualControls(hasTroops,commandsUnavailable);
    }
}
