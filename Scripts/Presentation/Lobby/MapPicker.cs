// MapPicker.cs — 提供地图筛选、预览与选择界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupMapPicker、ShowMapPicker、MapPickerSelect、SetPickerView。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// Battlefield choice is a page of its own rather than a dropdown with a small preview next to it:
// the list is on the left, the selected map is drawn large on the right, and the choice only takes
// effect when it is confirmed. The home page keeps one entry that opens this page.
public partial class Main
{
    private Control mapPicker=null!;
    private Control pickerBox=null!;
    private readonly Button[] mapPickerRows=new Button[Maps.All.Length];
    private BattlefieldPreview pickerPreview=null!;
    private TextureRect pickerScenic=null!;
    private readonly Button[] pickerViewButtons=new Button[3];
    private readonly Button[] pickerModeButtons=new Button[3];
    private int pickerView;
    private int pickerMode;
    private string pickerLoadedScenicPath="";
    private Label pickerTitle=null!,pickerDescription=null!,pickerStats=null!,pickerFacts=null!,pickerSize=null!;
    private string pickerFactsBase="";
    private int pickerPending;
    private const float PickerListWidth=300f,PickerListRow=34f;
    private static int FeaturedScenicView(MapDefinition map)=>map.Style==TerrainStyle.Volcanic?1:0;
    private void SetupMapPicker()
    {
        mapPicker=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.88f),Visible=false};ui.AddChild(mapPicker);
        pickerBox=Panel(mapPicker,Vector2.Zero,new(1180,740),new Color(UiPalette.Surface));
        MenuLabel(pickerBox,"SELECT PLANETARY BATTLEFIELD",new(28,16),new(800,36),26,cyan);
        MenuLabel(pickerBox,"Choose a ground theater in the interplanetary war.",new(28,58),new(700,20),12,muted);
        MenuLabel(pickerBox,"MAP",new(28,86),new(PickerListWidth,18),11,muted);
        var list=new ScrollContainer{Position=new(28,106),Size=new(PickerListWidth,480),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};pickerBox.AddChild(list);
        var rows=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};list.AddChild(rows);
        // Curated preview battlefields first; the rest of the atlas sits behind one toggle so the list opens on a
        // short, deliberate choice. Archived pre-atlas maps keep their rows (saves and audits address them by
        // index) but stay hidden, as before.
        var heading=new Label{CustomMinimumSize=new(PickerListWidth-18,22)};heading.AddThemeFontSizeOverride("font_size",11);
        heading.AddThemeColorOverride("font_color",cyan);Loc.BindRender(heading,()=>Loc.T("PREVIEW BATTLEFIELDS"));rows.AddChild(heading);
        Button Row(int index)
        {
            var row=new Button{CustomMinimumSize=new(PickerListWidth-18,PickerListRow-4),ClipText=true};
            row.Pressed+=()=>MapPickerSelect(index);
            row.Disabled=false;
            Loc.BindRender(row,()=>$"{Maps.DisplayName(index)}  /  {Maps.All[index].Players}P  /  {Maps.All[index].Width} x {Maps.All[index].Height}");
            row.ToggleMode=true;row.Alignment=HorizontalAlignment.Left;
            row.AddThemeFontSizeOverride("font_size",12);
            row.TooltipText=Maps.DisplayDescription(index);
            if(Maps.All[index].Players!=2)row.TooltipText+=" / "+Maps.All[index].Players+" players — Custom battle";
            mapPickerRows[index]=row;return row;
        }
        foreach(int index in Maps.Featured)rows.AddChild(Row(index));
        pickerShowAllButton=new Button{CustomMinimumSize=new(PickerListWidth-18,PickerListRow-4),ToggleMode=true,Alignment=HorizontalAlignment.Left};
        pickerShowAllButton.AddThemeFontSizeOverride("font_size",11);
        Loc.BindRender(pickerShowAllButton,()=>Loc.F(pickerShowAll?"Hide other battlefields ({0})":"Show all battlefields ({0})",
            Maps.All.Length-WorldAtlas.FirstIndex-Maps.Featured.Length));
        pickerShowAllButton.Toggled+=on=>SetPickerShowAll(on);
        rows.AddChild(pickerShowAllButton);
        for(int index=WorldAtlas.FirstIndex;index<Maps.All.Length;index++)if(Array.IndexOf(Maps.Featured,index)<0)rows.AddChild(Row(index));
        for(int index=0;index<WorldAtlas.FirstIndex;index++){var row=Row(index);row.Visible=false;rows.AddChild(row);}
        SetPickerShowAll(false);
        pickerSize=MenuLabel(pickerBox,"",new(352,86),new(800,18),11,muted);
        pickerPreview=new BattlefieldPreview{Position=new(352,106),Size=new(800,456),MouseFilter=Control.MouseFilterEnum.Ignore};
        pickerBox.AddChild(pickerPreview);
        pickerPreview.GuiInput+=OnPickerPreviewInput;
        pickerPreview.MouseExited+=()=>pickerFacts.Text=pickerFactsBase;
        pickerScenic=new TextureRect{Position=new(352,106),Size=new(800,456),MouseFilter=Control.MouseFilterEnum.Ignore,
            ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCovered};
        pickerBox.AddChild(pickerScenic);
        pickerBox.MoveChild(pickerPreview,-1);
        string[] modes={"SCENIC","TACTICAL","HEIGHT"};
        for(int mode=0;mode<modes.Length;mode++)
        {
            int captured=mode;
            var button=ButtonAt(pickerBox,modes[mode],new(366+mode*110,116),new(104,28),()=>SetPickerMode(captured));
            button.ToggleMode=true;
            Loc.BindRender(button,()=>Loc.T(modes[captured]));
            pickerModeButtons[mode]=button;
        }
        string[] views={"BASE","CENTER","LANDMARK"};
        for(int view=0;view<views.Length;view++)
        {
            int captured=view;
            var button=ButtonAt(pickerBox,views[view],new(366+view*110,524),new(104,28),()=>SetPickerView(captured));
            button.ToggleMode=true;
            Loc.BindRender(button,()=>Loc.T(views[captured]));
            pickerViewButtons[view]=button;
        }
        pickerTitle=MenuLabel(pickerBox,"",new(352,566),new(800,36),22);
        pickerDescription=MenuLabel(pickerBox,"",new(352,606),new(800,34),13,muted);
        pickerStats=MenuLabel(pickerBox,"",new(352,644),new(800,20),12,cyan);
        pickerFacts=MenuLabel(pickerBox,"",new(352,666),new(800,18),11,muted);
        // Placed from the end of the map list so new battlefields cannot overlap the legend.
        MenuLabel(pickerBox,"Blue: your core   /   Red: enemy core   /   Gold: ore field\nWhite ring: relay   /   Shaded: ridges   /   Faint grid: every 8 tiles",
            new(28,606),new(PickerListWidth,40),10,muted);
        ButtonAt(pickerBox,"Cancel  [Esc]",new(752,690),new(180,30),MapPickerCancel)
            .TooltipText=Loc.T("Keep the battlefield that is already selected.");
        ButtonAt(pickerBox,"DEPLOY ON THIS MAP  →",new(942,690),new(210,30),MapPickerConfirm)
            .TooltipText=Loc.T("Use this battlefield, then press START SKIRMISH on the home page.");
    }
    private bool pickerShowAll;
    private Button pickerShowAllButton=null!;
    private static bool FeaturedMap(int index)=>Array.IndexOf(Maps.Featured,index)>=0;
    /// <summary>Shows or hides the non-featured atlas maps. Selecting one of them (a saved choice, an audit)
    /// opens the full list so the highlighted row is never hidden.</summary>
    private void SetPickerShowAll(bool show)
    {
        pickerShowAll=show;
        pickerShowAllButton.SetPressedNoSignal(show);
        Loc.Refresh(pickerShowAllButton);
        for(int index=WorldAtlas.FirstIndex;index<Maps.All.Length;index++)
            if(!FeaturedMap(index))mapPickerRows[index].Visible=show;
    }
    private void ShowMapPicker()
    {
        if(!menu.Visible||running)return;
        MapPickerSelect(mapChoice.Selected);
        SetPickerMode(0);
        mapPicker.Visible=true;mapPicker.MoveToFront();ApplyResponsiveLayout();
    }
    private void MapPickerSelect(int index)
    {
        if(index<0||index>=Maps.All.Length)return;
        pickerPending=index;
        if(index>=WorldAtlas.FirstIndex&&!FeaturedMap(index)&&!pickerShowAll)SetPickerShowAll(true);
        var map=Maps.All[index];
        for(int i=0;i<mapPickerRows.Length;i++)mapPickerRows[i].ButtonPressed=i==index;
        pickerPreview.Map=map;pickerPreview.QueueRedraw();
        SetPickerView(FeaturedScenicView(map));
        SetPickerMode(pickerMode);
        pickerTitle.Text=Maps.DisplayName(index).ToUpperInvariant();
        pickerDescription.Text=Maps.DisplayDescription(index);
        float separation=map.PlayerStart!.Value.DistanceTo(map.EnemyStart!.Value);
        int water=map.Water?.Length??0;
        pickerSize.Text=Loc.F("MAP {0} OF {1}",index-WorldAtlas.FirstIndex+1,WorldAtlas.Briefs.Length)+" · "+Loc.F("{0} players",map.Players);
        pickerStats.Text=Loc.F("{0} x {1} tiles   ·   core separation {2:0} tiles   ·   {3} ore fields   ·   ",map.Width,map.Height,separation,map.Ore.Length)
            +(water>0?Loc.F("coastal ({0} water tiles)",water):Loc.T("landlocked"));
        pickerFactsBase=Loc.F("Terrain style: {0}   ·   ridge cover: {1} tiles   ·   ",Loc.T(map.Style.ToString()),map.Rocks.Length)
            +Loc.T(water>0?"ships and shipyards available":"no naval access");
        pickerFactsBase=map.Name switch
        {
            "Willowbend Valley"=>Loc.T("Send infantry to the central ford. Use a side bridge if the ford is defended."),
            "Cinder Boulevard"=>Loc.T("Scout the plaza before crossing. The avenue bridges offer two other approaches."),
            "Ironjaw Strait"=>Loc.T("Cross the bridges to take the island relay, or build toward the coast to launch a fleet."),
            _=>pickerFactsBase
        };
        pickerFacts.Text=pickerFactsBase;
    }
    private void SetPickerView(int view)
    {
        pickerView=Math.Clamp(view,0,ScenicViews.Length-1);
        string path=ScenicPath(pickerPending,pickerView);
        if(path!=pickerLoadedScenicPath||pickerScenic.Texture==null)
        {
            var previous=pickerScenic.Texture;
            pickerScenic.Texture=ResourceLoader.Load<Texture2D>(path,"",ResourceLoader.CacheMode.Ignore);
            pickerLoadedScenicPath=pickerScenic.Texture==null?"":path;
            previous?.Dispose();
        }
        for(int i=0;i<pickerViewButtons.Length;i++)pickerViewButtons[i].ButtonPressed=i==pickerView;
        if(pickerScenic.Texture==null&&pickerMode==0)SetPickerMode(1);
    }
    private void SetPickerMode(int mode)
    {
        pickerMode=Math.Clamp(mode,0,2);
        if(pickerMode==0&&pickerScenic.Texture==null)pickerMode=1;
        pickerScenic.Visible=pickerMode==0;
        pickerPreview.Compact=pickerMode==0;
        pickerPreview.Position=pickerMode==0?new(900,384):pickerScenic.Position;
        pickerPreview.Size=pickerMode==0?new(242,168):pickerScenic.Size;
        pickerPreview.MouseFilter=pickerMode==2?Control.MouseFilterEnum.Stop:Control.MouseFilterEnum.Ignore;
        pickerPreview.ShowHeight=pickerMode==2;
        pickerPreview.QueueRedraw();
        pickerFacts.Text=pickerFactsBase;
        for(int i=0;i<pickerModeButtons.Length;i++)pickerModeButtons[i].ButtonPressed=i==pickerMode;
        foreach(var button in pickerViewButtons)button.Visible=pickerMode==0;
    }
    private void OnPickerPreviewInput(InputEvent input)
    {
        if(pickerMode!=2||input is not InputEventMouseMotion motion)return;
        var cell=pickerPreview.CellAt(motion.Position);
        if(cell is not { } tile){pickerFacts.Text=pickerFactsBase;return;}
        var fact=pickerPreview.TerrainAt(tile)!.Value;
        string access=fact.Rock?Loc.T("blocked ridge"):fact.DeepWater?Loc.T("deep water"):
            fact.Ramp?Loc.T("ramp"):fact.Wetland?Loc.T("shallow wetland · walkable"):Loc.T("walkable");
        pickerFacts.Text=$"({tile.X}, {tile.Y})  ·  H{fact.Height}  ·  {access}";
    }
    private void MapPickerConfirm()
    {
        if(WorldAtlas.Contains(pickerPending)&&Maps.All[pickerPending].Players>2)
        {
            participantCount.Select(Maps.All[pickerPending].Players-2);
            RefreshParticipantRows();participantBattlefield.Select(pickerPending-WorldAtlas.FirstIndex+5);
            mapPicker.Visible=false;ClearPickerScenic();ShowParticipantLobby();return;
        }
        mapChoice.Select(pickerPending);
        SyncMapEntry();
        mapPicker.Visible=false;
        ClearPickerScenic();
        UpdateMenuStartHint();
    }
    private void MapPickerCancel(){mapPicker.Visible=false;ClearPickerScenic();}
    private void ClearPickerScenic()
    {
        var previous=pickerScenic.Texture;
        pickerScenic.Texture=null;
        pickerLoadedScenicPath="";
        previous?.Dispose();
    }
    // The home page shows the current battlefield on one button instead of a dropdown and a second
    // button for the preview; the description under it follows the choice.
    private void SyncMapEntry()
    {
        if(mapEntryButton==null)return;
        var map=Maps.All[mapChoice.Selected];
        mapEntryButton.Text=Loc.F("{0}   /   {1} x {2}   ·   change",Maps.DisplayName(mapChoice.Selected),map.Width,map.Height);
        mapEntryButton.TooltipText=Maps.DisplayDescription(mapChoice.Selected)+"\n"+Loc.T("Click to open the battlefield list and briefing.");
        if(mapHint!=null)mapHint.Text=Maps.DisplayDescription(mapChoice.Selected);
    }
}
