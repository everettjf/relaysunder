// MapEditorMission.cs — 用当前双人地图编辑战役目标、护送点与触发器，导出或独立试玩。
// 学习顺序：Scripts/Application/MapEditing/MissionTemplate.cs → MapEditorView.cs → 当前文件。
// 使用方式：主线程控件；导出前先做地图校验，地图与任务一同写入容器内的 user://missions，不覆盖内置战役。
// 阅读入口：BuildMissionSection、ExportMission。
// 项目导航与修改验证：docs/MAP_EDITOR.md、docs/CAMPAIGN.md。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public partial class MapEditorView
{
    private TabContainer missionTabs=null!;
    private LineEdit missionTitle=null!;
    private TextEdit missionBriefing=null!;
    private OptionButton missionGoal=null!;
    private SpinBox missionMinutes=null!;
    private CheckButton missionEnemyBuilds=null!;
    private VBoxContainer escortFields=null!;
    private SpinBox escortRadius=null!;
    private MissionPoint? escortStart,escortDestination;
    private Label escortStartText=null!,escortDestinationText=null!;
    private bool missionEdited;
    internal string MissionStorageDirectory { get; set; }=MissionCatalog.CustomDirectory;

    private void BuildMissionSection(VBoxContainer properties)
    {
        properties.AddChild(Label("Mission title"));missionTitle=new LineEdit{MaxLength=80};properties.AddChild(missionTitle);
        properties.AddChild(Label("Briefing"));missionBriefing=new TextEdit{CustomMinimumSize=new(240,60),WrapMode=TextEdit.LineWrappingMode.Boundary};properties.AddChild(missionBriefing);
        missionTitle.TextChanged+=_=>missionEdited=true;
        missionBriefing.TextChanged+=()=>missionEdited=true;
        properties.AddChild(Label("Goal"));missionGoal=Choice(new[]{"Destroy the enemy command core","Hold out against attack waves","Escort the cargo vehicle"});properties.AddChild(missionGoal);
        var holdOut=new VBoxContainer();properties.AddChild(holdOut);
        holdOut.AddChild(Label("Minutes to hold out"));missionMinutes=new SpinBox{MinValue=1,MaxValue=30,Step=1,Value=5};holdOut.AddChild(missionMinutes);
        missionMinutes.ValueChanged+=_=>missionEdited=true;
        escortFields=new VBoxContainer();properties.AddChild(escortFields);
        escortFields.AddChild(Button("Pick escort start",()=>ChooseMissionPoint(p=>escortStart=p)));
        escortStartText=Label("");escortFields.AddChild(escortStartText);
        escortFields.AddChild(Button("Pick delivery area",()=>ChooseMissionPoint(p=>escortDestination=p)));
        escortDestinationText=Label("");escortFields.AddChild(escortDestinationText);
        escortFields.AddChild(Label("Delivery radius (cells)"));
        escortRadius=new SpinBox{MinValue=1,MaxValue=16,Value=3};escortFields.AddChild(escortRadius);
        escortRadius.ValueChanged+=_=>{missionEdited=true;RefreshMissionMarkers();};
        missionEnemyBuilds=new CheckButton{ButtonPressed=true};Loc.Bind(missionEnemyBuilds,"Enemy builds a base and attacks");properties.AddChild(missionEnemyBuilds);
        missionEnemyBuilds.Toggled+=_=>missionEdited=true;
        void RefreshGoal()
        {
            holdOut.Visible=missionGoal.Selected==(int)MissionGoal.HoldOut;
            escortFields.Visible=missionGoal.Selected==(int)MissionGoal.Escort;
            RefreshMissionMarkers();
        }
        missionGoal.ItemSelected+=i=>{missionEdited=true;missionEnemyBuilds.ButtonPressed=i==0;RefreshGoal();};
        var hint=Label("Factions use slots 1 and 2 in Battlefield settings. Exported missions appear under Campaign.");
        hint.AutowrapMode=TextServer.AutowrapMode.WordSmart;hint.CustomMinimumSize=new(240,0);properties.AddChild(hint);
        var actions=new HFlowContainer();properties.AddChild(actions);
        actions.AddChild(Button("Test mission",()=>RunMission(export:false)));
        actions.AddChild(Button("Export mission",()=>RunMission(export:true)));
        actions.AddChild(Button("Load exported mission",LoadExportedMission));
        BuildTriggersSection(properties);
        RefreshGoal();
    }

    private void RunMission(bool export)
    {
        Try(()=>
        {
            Canvas.Finish();ApplyProperties();Validate();
            if(issues.Any(i=>i.Error)){status.Text=T("Fix the map errors before exporting a mission.");return;}
            var map=Session.Export();
            Faction Seat(int index)=>index<seatChoices.Count?Factions.FromChoice(seatChoices[index].faction.Selected):Factions.Playable[index%3];
            var goal=(MissionGoal)missionGoal.Selected;
            var escort=goal==MissionGoal.Escort&&escortStart!=null&&escortDestination!=null?
                new MissionEscort(escortStart,escortDestination,(float)escortRadius.Value):null;
            var mission=MissionTemplate.Build(map,missionTitle.Text,missionBriefing.Text,goal,(int)missionMinutes.Value,
                missionEnemyBuilds.ButtonPressed,Seat(0),Seat(1),out var problem,escort,authoredTriggers);
            if(mission==null){status.Text=T(problem);return;}
            if(export)
            {
                if(!MissionCatalog.SaveCustom(mission,out var message,map,MissionStorageDirectory)){status.Text=T("Mission not exported:")+" "+T(message);return;}
                missionEdited=false;
                status.Text=T("Mission exported. Open Campaign on the main menu to play it.");
            }
            else if(Recover())MissionPlayRequested?.Invoke(mission,map);
        });
    }

    private void ChooseMissionPoint(Action<MissionPoint> selected)
    {
        status.Text=T("Click a cell on the map to place this point.");
        Canvas.PickMissionPoint(cell=>
        {
            selected(new MissionPoint(X:cell.X,Y:cell.Y));
            missionEdited=true;
            RefreshMissionMarkers();
            status.Text=$"{cell.X}, {cell.Y}";
        });
    }

    private string MissionPointLabel(MissionPoint? point)=>point==null?T("No point selected"):$"{point.X}, {point.Y}";

    private void RefreshMissionMarkers()
    {
        var markers=new List<MapEditorCanvas.MissionMarker>();
        if(missionTabs.CurrentTab==1)
        {
            if(missionGoal.Selected==(int)MissionGoal.Escort)
            {
                AddMissionMarker(markers,escortStart,0,"8bd3c7","Escort start");
                AddMissionMarker(markers,escortDestination,(float)escortRadius.Value,"96da93","Delivery area");
            }
            AddTriggerMarkers(markers);
        }
        escortStartText.Text=MissionPointLabel(escortStart);
        escortDestinationText.Text=MissionPointLabel(escortDestination);
        Canvas.MissionMarkers=markers;Canvas.QueueRedraw();
    }

    private void AddMissionMarker(List<MapEditorCanvas.MissionMarker> markers,MissionPoint? point,float radius,string color,string label)
    {
        if(point is {Anchor:"map"})
            markers.Add(new(new Vector2(point.X,point.Y),radius,new Color(color),T(label)));
    }

    private void ResetMissionEditor()
    {
        Canvas.PickMissionPoint(null);
        missionTitle.Text=missionBriefing.Text="";
        missionGoal.Select(0);
        missionGoal.EmitSignal(OptionButton.SignalName.ItemSelected,0);
        missionMinutes.Value=5;missionEnemyBuilds.ButtonPressed=true;
        escortStart=escortDestination=null;escortRadius.Value=3;
        authoredTriggers.Clear();ResetTriggerForm();RefreshTriggerList();
        missionEdited=false;
    }

    private void LoadExportedMission()
    {
        Try(()=>
        {
            string mapId=Session.Document.Id;
            string file=MissionStorageDirectory.TrimEnd('/')+"/"+MissionTemplate.IdForMap(mapId)+".json";
            if(!Godot.FileAccess.FileExists(file)){status.Text=T("This map has no exported mission.");return;}
            var mission=MissionCatalog.Parse(Godot.FileAccess.GetFileAsString(file),out var error);
            if(mission==null)throw new System.IO.InvalidDataException(error);
            if(mission.CustomMapId!=mapId)throw new System.IO.InvalidDataException("This mission belongs to another map.");
            ResetMissionEditor();
            missionTitle.Text=mission.Title;missionBriefing.Text=mission.Briefing;
            var objective=mission.Objectives.FirstOrDefault(o=>o.Primary);
            MissionGoal goal=objective?.Type switch{"survive"=>MissionGoal.HoldOut,"reach" when objective.Tag!=null=>MissionGoal.Escort,_=>MissionGoal.DestroyCore};
            missionGoal.Select((int)goal);missionGoal.EmitSignal(OptionButton.SignalName.ItemSelected,(int)goal);
            missionEnemyBuilds.ButtonPressed=mission.EnemyComputer;
            if(goal==MissionGoal.HoldOut)missionMinutes.Value=objective!.Seconds/60;
            if(goal==MissionGoal.Escort)
            {
                escortStart=mission.Spawns.FirstOrDefault(s=>s.Tag==objective!.Tag)?.At;
                escortDestination=objective!.At;escortRadius.Value=objective.Radius;
            }
            if(seatChoices.Count==2)
            {
                seatChoices[0].faction.Select(Factions.ChoiceOf(Enum.Parse<Faction>(mission.PlayerFaction)));
                seatChoices[1].faction.Select(Factions.ChoiceOf(Enum.Parse<Faction>(mission.EnemyFaction)));
            }
            authoredTriggers.AddRange(mission.Triggers.Where(t=>t.Id.StartsWith(MissionTriggerPrefix,StringComparison.Ordinal)));
            RefreshTriggerList();
            missionEdited=false;
            status.Text=T("Exported mission loaded.");
        });
    }
}
