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
    private Label pickerTitle=null!,pickerDescription=null!,pickerStats=null!,pickerFacts=null!,pickerSize=null!;
    private int pickerPending;
    private const float PickerListWidth=300f,PickerListRow=34f;
    private void SetupMapPicker()
    {
        mapPicker=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.88f),Visible=false};ui.AddChild(mapPicker);
        pickerBox=Panel(mapPicker,Vector2.Zero,new(1180,740),ink);
        MenuLabel(pickerBox,"SELECT BATTLEFIELD",new(28,16),new(600,36),26,cyan);
        MenuLabel(pickerBox,"Pick a map on the left; the briefing on the right follows the selection.",new(28,58),new(700,20),12,muted);
        MenuLabel(pickerBox,"MAP",new(28,86),new(PickerListWidth,18),11,muted);
        for(int index=0;index<Maps.All.Length;index++)
        {
            int captured=index;
            var row=ButtonAt(pickerBox,"",
                new(28,106+index*PickerListRow),new(PickerListWidth,PickerListRow-4),()=>MapPickerSelect(captured));
            Loc.BindRender(row,()=>$"{Maps.DisplayName(captured)}  /  {Maps.All[captured].Width} x {Maps.All[captured].Height}");
            row.ToggleMode=true;row.Alignment=HorizontalAlignment.Left;
            row.AddThemeFontSizeOverride("font_size",12);
            row.TooltipText=Maps.DisplayDescription(index);
            mapPickerRows[index]=row;
        }
        pickerSize=MenuLabel(pickerBox,"",new(352,86),new(800,18),11,muted);
        pickerPreview=new BattlefieldPreview{Position=new(352,106),Size=new(800,456),MouseFilter=Control.MouseFilterEnum.Ignore};
        pickerBox.AddChild(pickerPreview);
        pickerTitle=MenuLabel(pickerBox,"",new(352,566),new(800,36),22);
        pickerDescription=MenuLabel(pickerBox,"",new(352,606),new(800,34),13,muted);
        pickerStats=MenuLabel(pickerBox,"",new(352,644),new(800,20),12,cyan);
        pickerFacts=MenuLabel(pickerBox,"",new(352,666),new(800,18),11,muted);
        // Placed from the end of the map list rather than at a fixed y: with eleven maps the list reaches 480 and
        // the hint used to sit at 470, overlapping the last row by six pixels.
        MenuLabel(pickerBox,"Blue: your core   /   Red: enemy core   /   Gold: ore field\nWhite ring: relay   /   Shaded: ridges   /   Faint grid: every 8 tiles",
            new(28,110+Maps.All.Length*PickerListRow),new(PickerListWidth,40),10,muted);
        ButtonAt(pickerBox,"Cancel  [Esc]",new(752,690),new(180,30),MapPickerCancel)
            .TooltipText=Loc.T("Keep the battlefield that is already selected.");
        ButtonAt(pickerBox,"DEPLOY ON THIS MAP  →",new(942,690),new(210,30),MapPickerConfirm)
            .TooltipText=Loc.T("Use this battlefield, then press START SKIRMISH on the home page.");
    }
    private void ShowMapPicker()
    {
        if(!menu.Visible||running)return;
        MapPickerSelect(mapChoice.Selected);
        mapPicker.Visible=true;mapPicker.MoveToFront();ApplyResponsiveLayout();
    }
    private void MapPickerSelect(int index)
    {
        if(index<0||index>=Maps.All.Length)return;
        pickerPending=index;
        var map=Maps.All[index];
        for(int i=0;i<mapPickerRows.Length;i++)mapPickerRows[i].ButtonPressed=i==index;
        pickerPreview.Map=map;pickerPreview.QueueRedraw();
        pickerTitle.Text=Maps.DisplayName(index).ToUpperInvariant();
        pickerDescription.Text=Maps.DisplayDescription(index);
        float separation=map.PlayerStart!.Value.DistanceTo(map.EnemyStart!.Value);
        int water=map.Water?.Length??0;
        pickerSize.Text=Loc.F("MAP {0} OF {1}",index+1,Maps.All.Length);
        pickerStats.Text=Loc.F("{0} x {1} tiles   ·   core separation {2:0} tiles   ·   {3} ore fields   ·   ",map.Width,map.Height,separation,map.Ore.Length)
            +(water>0?Loc.F("coastal ({0} water tiles)",water):Loc.T("landlocked"));
        pickerFacts.Text=Loc.F("Terrain style: {0}   ·   ridge cover: {1} tiles   ·   ",Loc.T(map.Style.ToString()),map.Rocks.Length)
            +Loc.T(water>0?"ships and shipyards available":"no naval access");
    }
    private void MapPickerConfirm()
    {
        mapChoice.Select(pickerPending);
        SyncMapEntry();
        mapPicker.Visible=false;
        UpdateMenuStartHint();
    }
    private void MapPickerCancel()=>mapPicker.Visible=false;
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
