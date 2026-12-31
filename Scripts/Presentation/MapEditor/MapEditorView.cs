// MapEditorView.cs — 游戏内地图编辑页面、文件选择、问题定位及独立试玩入口。
// 学习顺序：MapEditorSession.cs → MapEditorCanvas.cs → 本文件。
// 使用方式：主线程控件；保存到 user://maps，替换文档前保留恢复草稿，不持有战斗世界。
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace SignalFront;

public partial class MapEditorView : PanelContainer
{
    public event Action<CustomMap,MatchParticipants>? PlayRequested;
    public event Action<MissionDefinition,CustomMap>? MissionPlayRequested;
    public event Action? Closed;
    public MapEditorSession Session { get; private set; } = null!;
    public MapEditorCanvas Canvas { get; private set; } = null!;
    private LineEdit name=null!;
    private TextEdit description=null!;
    private OptionButton style=null!,players=null!,spawn=null!,templates=null!,sizes=null!;
    private Label status=null!,identity=null!;
    private ItemList problems=null!;
    private VBoxContainer seats=null!;
    private readonly List<(OptionButton faction,OptionButton controller,OptionButton alliance)> seatChoices=new();
    private List<MapIssue> issues=new();
    private IReadOnlyList<RedAlert2MapImport.Notice> importWarnings=Array.Empty<RedAlert2MapImport.Notice>();
    private Label issueDetails=null!;
    private FileDialog files=null!;
    private ConfirmationDialog confirm=null!;
    private Action? pending;
    private bool syncing, saveAs;
    private readonly Dictionary<OptionButton,string[]> choiceLabels = new();
    private string? path;
    private double autosaveAt;
    private bool pendingAutosave;
    internal string? StorageDirectory { get; set; }
    private string Root => StorageDirectory ?? ProjectSettings.GlobalizePath("user://maps");
    private string Draft => Path.Combine(Root,"recovery.orbmap");
    private string T(string key)=>Loc.T(key);
    private Button Button(string text,Action action)
    {
        var b=new Button{FocusMode=FocusModeEnum.All}; Loc.Bind(b,text); b.Pressed+=action; return b;
    }
    private Label Label(string text){var label=new Label();Loc.Bind(label,text);return label;}
    private OptionButton Choice(IEnumerable<string> items)
    { var c=new OptionButton();var labels=items.ToArray();choiceLabels[c]=labels;foreach(var item in labels)c.AddItem(T(item));return c; }
    public override void _Ready()
    {
        Theme=(Theme)Theme.Duplicate();Theme.DefaultFontSize=18;
        AddThemeStyleboxOverride("panel",new StyleBoxFlat{BgColor=UiPalette.Panel});
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        VisibilityChanged+=()=>{if(Visible&&Session!=null){Loc.Refresh(this);foreach(var pair in choiceLabels.Where(p=>GodotObject.IsInstanceValid(p.Key)))for(int i=0;i<pair.Value.Length&&i<pair.Key.ItemCount;i++)pair.Key.SetItemText(i,T(pair.Value[i]));missionTabs.SetTabTitle(0,T("Battlefield settings"));missionTabs.SetTabTitle(1,T("Campaign mission"));RefreshTriggerList();}};
        var margin=new MarginContainer(); foreach(var edge in new[]{"left","right","top","bottom"})margin.AddThemeConstantOverride("margin_"+edge,16); AddChild(margin);
        var column=new VBoxContainer(); margin.AddChild(column);
        var toolbar=new HFlowContainer(); column.AddChild(toolbar);
        toolbar.AddChild(Label("MAP EDITOR"));
        toolbar.AddChild(Button("New",()=>ConfirmReplace(()=>Replace(CustomMap.Blank(SizePreset().X,SizePreset().Y),null))));
        toolbar.AddChild(Button("Open",()=>Browse(false)));
        toolbar.AddChild(Button("Import Red Alert 2 map",BrowseRedAlert2));
        toolbar.AddChild(Button("Save",()=>Save(false)));
        toolbar.AddChild(Button("Save as",()=>Save(true)));
        toolbar.AddChild(Button("Undo",()=>{Canvas.Finish();Session.Undo();Sync();}));
        toolbar.AddChild(Button("Redo",()=>{Session.Redo();Sync();}));
        toolbar.AddChild(Button("Validate",Validate));
        toolbar.AddChild(Button("AI assistant",OpenAi));
        toolbar.AddChild(Button("Test map",Test));
        toolbar.AddChild(Button("Close",()=>{Canvas.Finish();ApplyProperties();if(Recover())Closed?.Invoke();}));
        var templateRow=new HBoxContainer();column.AddChild(templateRow);
        sizes=Choice(new[]{"96 × 72","160 × 120","240 × 180","320 × 240"});templateRow.AddChild(sizes);
        templates=Choice(Maps.All.Select(m=>m.Name)); templates.SizeFlagsHorizontal=SizeFlags.ExpandFill; templates.Select(Maps.DefaultIndex);templateRow.AddChild(templates);
        templateRow.AddChild(Button("Copy template",()=>ConfirmReplace(()=>Replace(CustomMap.FromTemplate(Maps.All[templates.Selected]),null))));
        templateRow.AddChild(Button("Recover draft",()=>Try(()=>{var doc=CustomMapStore.ReadWithBackup(Draft,out bool recovered);ConfirmReplace(()=>{Replace(doc,null);status.Text=T(recovered?"Recovered backup draft.":"Recovered draft.");});})));
        var body=new HBoxContainer{SizeFlagsVertical=SizeFlags.ExpandFill}; column.AddChild(body);
        var toolScroll=new ScrollContainer{CustomMinimumSize=new(200,0),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};body.AddChild(toolScroll);
        var tools=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};toolScroll.AddChild(tools);
        Canvas=new MapEditorCanvas{SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new(240,240)};body.AddChild(Canvas);
        var group=new ButtonGroup();
        foreach(var brush in Enum.GetValues<MapBrush>())
        {
            var current=brush;var b=Button(brush.ToString(),()=>Canvas.Brush=current);b.ToggleMode=true;b.ButtonGroup=group;b.ButtonPressed=brush==MapBrush.Rock;tools.AddChild(b);
        }
        tools.AddChild(Label("Brush size"));var size=new SpinBox{MinValue=1,MaxValue=15,Step=1,Value=3};size.ValueChanged+=v=>Canvas.BrushSize=(int)v;tools.AddChild(size);
        tools.AddChild(Label("Height level"));var height=new SpinBox{MinValue=0,MaxValue=3,Step=1,Value=1};height.ValueChanged+=v=>Canvas.HeightLevel=(int)v;tools.AddChild(height);
        var rectangle=new CheckButton();Loc.Bind(rectangle,"Rectangle fill");rectangle.Toggled+=v=>Canvas.Rectangle=v;tools.AddChild(rectangle);
        var symmetry=Choice(new[]{"No symmetry","Mirror horizontal","Mirror vertical","Rotate 180°"});symmetry.ItemSelected+=i=>Canvas.Symmetry=(MapSymmetry)i;tools.AddChild(symmetry);
        tools.AddChild(Label("Spawn slot"));spawn=Choice(new[]{"1","2"});spawn.ItemSelected+=i=>Canvas.SpawnSlot=(int)i;tools.AddChild(spawn);
        foreach(var overlay in new[]{"Grid","Height overlay","Passability"})
        {
            var text=overlay;var toggle=new CheckButton{Text=T(text),ButtonPressed=text=="Grid"};
            Loc.Bind(toggle,text);toggle.Toggled+=v=>{if(text=="Grid")Canvas.Grid=v;else if(text=="Height overlay")Canvas.Heights=v;else Canvas.Passability=v;Canvas.Invalidate();};tools.AddChild(toggle);
        }
        tools.AddChild(Button("Fit map",Canvas.Fit));
        missionTabs=new TabContainer{CustomMinimumSize=new(395,0)};body.AddChild(missionTabs);
        var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};missionTabs.AddChild(scroll);
        var properties=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};scroll.AddChild(properties);
        properties.AddChild(Label("Map name"));name=new LineEdit{MaxLength=100};properties.AddChild(name);name.FocusExited+=ApplyProperties;name.TextSubmitted+=_=>ApplyProperties();
        properties.AddChild(Label("Description"));description=new TextEdit{CustomMinimumSize=new(240,70),WrapMode=TextEdit.LineWrappingMode.Boundary};properties.AddChild(description);description.FocusExited+=ApplyProperties;
        properties.AddChild(Label("Terrain style"));style=Choice(Enum.GetNames<TerrainStyle>());properties.AddChild(style);style.ItemSelected+=_=>ApplyProperties();
        properties.AddChild(Label("Players"));players=Choice(new[]{"2","3","4","5","6"});properties.AddChild(players);players.ItemSelected+=i=>{if(syncing)return;Session.SetPlayers((int)i+2);Sync();};
        identity=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(235,0)};properties.AddChild(identity);
        properties.AddChild(new HSeparator());properties.AddChild(Label("Test battle setup"));
        properties.AddChild(Label("Slot / faction / controller / alliance"));seats=new VBoxContainer();properties.AddChild(seats);
        properties.AddChild(new HSeparator());properties.AddChild(Label("Validation issues"));
        issueDetails=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(240,0),SizeFlagsHorizontal=SizeFlags.ExpandFill};properties.AddChild(issueDetails);
        problems=new ItemList{CustomMinimumSize=new(240,150)};properties.AddChild(problems);problems.ItemSelected+=i=>{if(i>=issues.Count)return;issueDetails.Text=issues[(int)i].Message;if(issues[(int)i].Cell is {} c)Canvas.FocusCell(c);};
        var missionScroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};missionTabs.AddChild(missionScroll);
        var missionProperties=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};missionScroll.AddChild(missionProperties);
        missionTabs.SetTabTitle(0,T("Battlefield settings"));missionTabs.SetTabTitle(1,T("Campaign mission"));
        BuildMissionSection(missionProperties);
        missionTabs.TabChanged+=_=>{Canvas.PickMissionPoint(null);RefreshMissionMarkers();};
        var hint=Label("Wheel: zoom · Right drag: pan · Select: move markers · Ctrl/Cmd+Z: undo");hint.AutowrapMode=TextServer.AutowrapMode.WordSmart;column.AddChild(hint);
        status=Label("");status.AutowrapMode=TextServer.AutowrapMode.WordSmart;column.AddChild(status);
        files=new FileDialog{Access=FileDialog.AccessEnum.Filesystem,UseNativeDialog=DistributionPolicy.MacAppStore,MinSize=new(700,450)};AddChild(files);
        files.FileSelected+=file=>Try(()=>
        {
            // Retire the exclusive file window before opening the unsaved-changes confirmation.
            files.Hide();
            if(files.FileMode==FileDialog.FileModeEnum.SaveFile)SaveTo(file,saveAs);
            else ConfirmReplace(()=>{bool recovered;var map=DistributionPolicy.MacAppStore?CustomMapStore.ReadSelectedFile(file,Path.Combine(Root,"file-backups"),out recovered):CustomMapStore.ReadWithBackup(file,out recovered);Replace(map,file);status.Text=T(recovered?"Recovered backup map.":"Map opened.");});
        });
        files.FilesSelected+=selected=>Try(()=>ImportRedAlert2(selected));
        confirm=new ConfirmationDialog{DialogText=T("Replace the current map? A recovery draft will be kept.")};AddChild(confirm);confirm.Confirmed+=()=>{var action=pending;pending=null;Try(()=>action?.Invoke());};
        Canvas.Hovered+=c=>{if(!pendingAutosave&&!Canvas.PickingMissionPoint)status.Text=$"{c.X}, {c.Y}  ·  {T(Canvas.Brush.ToString())}";};
        Canvas.Edited+=()=>{pendingAutosave=true;autosaveAt=0;};
        Replace(CustomMap.FromTemplate(Maps.All[Maps.DefaultIndex]),null);
        if(File.Exists(Draft)||File.Exists(Draft+".bak"))status.Text=T("A recovery draft is available. Choose Recover draft to reopen it.");
    }
    private Vector2I SizePreset()=>sizes.Selected switch{1=>new(160,120),2=>new(240,180),3=>new(320,240),_=>new(96,72)};
    private void Replace(CustomMap document,string? source,bool dirty=false,bool resetMission=true)
    {
        CancelAi();
        Session=new MapEditorSession(document,dirty); Session.Changed+=()=>{pendingAutosave=true;autosaveAt=0;Canvas.QueueRedraw();};
        Canvas.Session=Session;path=source;pendingAutosave=dirty;autosaveAt=0;
        importWarnings=Array.Empty<RedAlert2MapImport.Notice>();issues.Clear();problems.Clear();issueDetails.Text="";Sync();Canvas.Fit();
        if(resetMission)ResetMissionEditor();
    }
    private void ConfirmReplace(Action action)
    {
        Canvas.Finish();ApplyProperties();
        if(!Session.Dirty&&!missionEdited){Try(action);return;}
        confirm.DialogText=T(missionEdited?"Replace this map and discard unexported mission edits?":
            "Replace the current map? A recovery draft will be kept.");
        pending=()=>{if(Recover())action();};confirm.PopupCentered(new(450,160));
    }
    private void Sync()
    {
        syncing=true;var m=Session.Document.Definition;
        name.Text=m.Name;description.Text=m.Description;style.Select((int)m.Style);players.Select(m.Players-2);
        spawn.Clear();for(int i=0;i<m.Players;i++)spawn.AddItem((i+1).ToString());Canvas.SpawnSlot=Math.Min(Canvas.SpawnSlot,m.Players-1);spawn.Select(Canvas.SpawnSlot);
        identity.Text=$"{m.Width} × {m.Height}\n{T("Custom map — built-in maps are preserved.")}";
        if(seatChoices.Count!=m.Players)
        {
            foreach(var item in seatChoices){choiceLabels.Remove(item.faction);choiceLabels.Remove(item.controller);choiceLabels.Remove(item.alliance);}
            foreach(var child in seats.GetChildren()){seats.RemoveChild(child);child.QueueFree();}seatChoices.Clear();
            for(int i=0;i<m.Players;i++)
            {
                var row=new HBoxContainer();seats.AddChild(row);row.AddChild(Label((i+1).ToString()));
                var faction=Choice(new[]{"Bastion","Veil","Resonance"});faction.Select(i%3);row.AddChild(faction);
                var controller=Choice(new[]{"Human","Rules AI"});controller.Select(i==0?0:1);row.AddChild(controller);
                var alliance=Choice(Enumerable.Range(1,m.Players).Select(n=>n.ToString()));alliance.Select(i);row.AddChild(alliance);
                faction.SizeFlagsHorizontal=SizeFlags.ExpandFill;seatChoices.Add((faction,controller,alliance));
            }
        }
        syncing=false;Canvas.Invalidate();
    }
    private void ApplyProperties()
    {
        if(syncing||Session==null)return;
        var m=Session.Document.Definition;string title=string.IsNullOrWhiteSpace(name.Text)?T("Untitled map"):name.Text;
        string detail=description.Text.Length>2000?description.Text[..2000]:description.Text;
        name.Text=title;description.Text=detail;
        if(title!=m.Name||detail!=m.Description||(TerrainStyle)style.Selected!=m.Style)Session.UpdateProperties(title,detail,(TerrainStyle)style.Selected);
    }
    private void Browse(bool save)
    {
        Try(()=>
        {
            Directory.CreateDirectory(Root);
            files.FileMode=save?FileDialog.FileModeEnum.SaveFile:FileDialog.FileModeEnum.OpenFile;
            files.Title=T(save?"Save":"Open");
            files.Filters=new[]{"*.orbmap ; "+T("RelaySunder map")};
            files.CurrentDir=Root;
            files.CurrentFile=save?Session.Document.Id+".orbmap":"";
            files.PopupCenteredRatio(.8f);
        });
    }
    private void BrowseRedAlert2()
    {
        files.FileMode=FileDialog.FileModeEnum.OpenFiles;
        files.Filters=new[]{"*.map, *.mpr, *.yrm, *.ini, *.tem, *.sno, *.urb, *.ubn, *.lun, *.des ; "+T("Red Alert 2 map and theater files")};
        files.Title=T("Select a map and optional theater files");
        files.CurrentFile="";
        files.PopupCenteredRatio(.8f);
    }
    private void ImportRedAlert2(string[] selected)
    {
        files.Hide();
        static bool IsIni(string file)=>file.EndsWith(".ini",StringComparison.OrdinalIgnoreCase);
        var inis=selected.Where(IsIni).ToArray();
        var tiles=selected.Where(RedAlert2MapImport.IsTerrainTileFile).ToArray();
        var maps=selected.Where(f=>!IsIni(f)&&!RedAlert2MapImport.IsTerrainTileFile(f)).ToArray();
        if(maps.Length!=1||inis.Length>1)
            throw new InvalidDataException("Select one map and at most one theater INI.");
        var result=RedAlert2MapImport.Read(maps[0],inis.FirstOrDefault(),tiles);
        ConfirmReplace(()=>
        {
            Replace(result.Map,null,dirty:true);
            importWarnings=result.Warnings;
            Validate();
            status.Text=T("Red Alert 2 map imported. Review the validation issues before playing.");
        });
    }
    private void Save(bool copy)
    {
        Canvas.Finish();ApplyProperties();saveAs=copy;
        if(path==null||copy)Browse(true);else Try(()=>SaveTo(path,false));
    }
    private void SaveTo(string file,bool copy)
    {
        if(!file.EndsWith(".orbmap",StringComparison.OrdinalIgnoreCase))file+=".orbmap";
        var map=Session.Export();if(copy)map=map with{Id=Guid.NewGuid().ToString("N")};
        if(DistributionPolicy.MacAppStore)CustomMapStore.WriteSelectedFile(file,map,Path.Combine(Root,"file-backups"));else CustomMapStore.Write(file,map);
        if(copy)Replace(map,file,resetMission:false);else path=file;
        Session.MarkSaved();pendingAutosave=false;status.Text=T("Map saved.")+" "+file;
    }
    private bool Recover()
    {
        bool ok=false;Try(()=>{CustomMapStore.Write(Draft,Session.Export());ok=true;pendingAutosave=false;});return ok;
    }
    public override void _Process(double delta)
    {
        PollAi();
        if(!Visible||!pendingAutosave)return;
        autosaveAt+=delta;if(autosaveAt>=2){Canvas.Finish();ApplyProperties();if(Recover())status.Text=T("Recovery draft saved.");autosaveAt=0;}
    }
    private void Validate()
    {
        Canvas.Finish();ApplyProperties();issues=MapPlayability.Check(Session.Export());problems.Clear();
        issues.AddRange(importWarnings.Select(notice=>new MapIssue(false,T(notice.Message),notice.Cell)));
        foreach(var issue in issues){int i=problems.AddItem((issue.Error?"✕ ":"△ ")+issue.Message);problems.SetItemTooltip(i,issue.Message);}
        issueDetails.Text=issues.Count==0?T("Map validation passed."):issues[0].Message;
        status.Text=issues.Count==0?T("Map validation passed."):$"{issues.Count(i=>i.Error)} {T("errors")}, {issues.Count(i=>!i.Error)} {T("warnings")}";
    }
    private void Test()
    {
        Try(()=>
        {
            Validate();if(issues.Any(i=>i.Error))return;
            var config=new MatchParticipants(seatChoices.Select((s,i)=>new ParticipantConfig(i,s.alliance.Selected,s.controller.Selected==0?ParticipantController.LocalHuman:ParticipantController.Computer,Factions.FromChoice(s.faction.Selected),i,i)));
            if(!Recover())return;PlayRequested?.Invoke(Session.Export(),config);
        });
    }
    private void Try(Action action)
    {
        try{action();}catch(Exception e)when(e is InvalidDataException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException){status.Text=T("Map operation failed:")+" "+T(e.Message);}
    }
    public void HandleShortcut(InputEvent e)
    {
        if(files.Visible||confirm.Visible||aiWindow?.Visible==true)return;
        if(e is not InputEventKey k||!k.Pressed||k.Echo||!(k.CtrlPressed||k.MetaPressed))return;
        if(k.Keycode==Key.S){Save(k.ShiftPressed);GetViewport().SetInputAsHandled();}
        if(k.Keycode==Key.Z){Canvas.Finish();if(k.ShiftPressed)Session.Redo();else Session.Undo();Sync();GetViewport().SetInputAsHandled();}
    }
}
