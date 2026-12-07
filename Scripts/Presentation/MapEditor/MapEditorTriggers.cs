// MapEditorTriggers.cs — 编辑任务条件、消息和增援，选择地图坐标并预览触发半径。
// 学习顺序：MissionDefinition.cs → MapEditorMission.cs → 当前文件。
// 使用方式：游戏线程界面，只写待导出的任务列表，不执行触发器或覆盖地图。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public partial class MapEditorView
{
    private const string MissionTriggerPrefix="editor-trigger-";
    private static readonly Kind[] ReinforcementKinds={Kind.Infantry,Kind.Rocket,Kind.Tank,Kind.Artillery,Kind.Medic,Kind.Engineer};
    private readonly List<MissionTrigger> authoredTriggers=new();
    private ItemList triggerList=null!;
    private OptionButton triggerCondition=null!,triggerTeam=null!,reinforcementTeam=null!,reinforcementKind=null!;
    private SpinBox triggerSeconds=null!,triggerRadius=null!,reinforcementCount=null!;
    private LineEdit triggerMessage=null!;
    private CheckButton reinforce=null!;
    private VBoxContainer timeFields=null!,areaFields=null!,reinforcementFields=null!;
    private Label areaPointText=null!,reinforcementPointText=null!;
    private MissionPoint? triggerPoint,reinforcementPoint;
    private int editedTrigger=-1;

    private void BuildTriggersSection(VBoxContainer properties)
    {
        properties.AddChild(new HSeparator());
        properties.AddChild(Label("Mission triggers"));
        triggerList=new ItemList{CustomMinimumSize=new(0,104)};
        properties.AddChild(triggerList);
        triggerList.ItemSelected+=i=>LoadTrigger((int)i);
        var listActions=new HFlowContainer();properties.AddChild(listActions);
        listActions.AddChild(Button("New trigger",ResetTriggerForm));
        listActions.AddChild(Button("Remove trigger",RemoveTrigger));

        properties.AddChild(Label("Trigger condition"));
        triggerCondition=Choice(new[]{"Elapsed time","Team enters area"});properties.AddChild(triggerCondition);
        triggerCondition.ItemSelected+=_=>RefreshTriggerForm();
        timeFields=new VBoxContainer();properties.AddChild(timeFields);
        triggerSeconds=Number(timeFields,"Seconds after mission start",0,7200,30);
        areaFields=new VBoxContainer();properties.AddChild(areaFields);
        areaFields.AddChild(Button("Pick trigger area",()=>ChooseMissionPoint(p=>{triggerPoint=p;RefreshTriggerForm();})));
        areaPointText=Label("");areaFields.AddChild(areaPointText);
        triggerTeam=Choice(new[]{"Player","Enemy"});areaFields.AddChild(triggerTeam);
        triggerRadius=Number(areaFields,"Trigger radius (cells)",1,64,4);
        triggerRadius.ValueChanged+=_=>RefreshMissionMarkers();

        properties.AddChild(Label("Trigger message"));
        triggerMessage=new LineEdit{MaxLength=240};properties.AddChild(triggerMessage);
        reinforce=new CheckButton();Loc.Bind(reinforce,"Send reinforcements");properties.AddChild(reinforce);
        reinforce.Toggled+=_=>RefreshTriggerForm();
        reinforcementFields=new VBoxContainer();properties.AddChild(reinforcementFields);
        reinforcementFields.AddChild(Button("Pick reinforcement point",()=>ChooseMissionPoint(p=>{reinforcementPoint=p;RefreshTriggerForm();})));
        reinforcementPointText=Label("");reinforcementFields.AddChild(reinforcementPointText);
        reinforcementTeam=Choice(new[]{"Player","Enemy"});reinforcementFields.AddChild(reinforcementTeam);
        reinforcementKind=Choice(ReinforcementKinds.Select(kind=>Content.Get(kind).Name));reinforcementFields.AddChild(reinforcementKind);
        reinforcementCount=Number(reinforcementFields,"Reinforcement count",1,20,2);
        properties.AddChild(Button("Apply trigger",ApplyTrigger));
        RefreshTriggerForm();
    }

    private SpinBox Number(VBoxContainer panel,string label,int min,int max,int value)
    {
        panel.AddChild(Label(label));
        var box=new SpinBox{MinValue=min,MaxValue=max,Value=value};
        panel.AddChild(box);
        return box;
    }

    private void RefreshTriggerForm()
    {
        if(reinforcementFields==null)return;
        timeFields.Visible=triggerCondition.Selected==0;
        areaFields.Visible=triggerCondition.Selected==1;
        reinforcementFields.Visible=reinforce.ButtonPressed;
        areaPointText.Text=MissionPointLabel(triggerPoint);
        reinforcementPointText.Text=MissionPointLabel(reinforcementPoint);
        RefreshMissionMarkers();
    }

    private void ResetTriggerForm()
    {
        editedTrigger=-1;
        triggerList.DeselectAll();
        triggerCondition.Select(0);triggerTeam.Select(0);triggerSeconds.Value=30;triggerRadius.Value=4;
        triggerPoint=reinforcementPoint=null;
        triggerMessage.Text="";reinforce.ButtonPressed=false;
        reinforcementTeam.Select(1);reinforcementKind.Select(0);reinforcementCount.Value=2;
        RefreshTriggerForm();
    }

    private void LoadTrigger(int index)
    {
        editedTrigger=index;
        var trigger=authoredTriggers[index];
        triggerCondition.Select(trigger.When.Type=="time"?0:1);
        triggerSeconds.Value=trigger.When.Seconds;triggerRadius.Value=trigger.When.Radius;
        triggerTeam.Select(trigger.When.Team);triggerPoint=trigger.When.At;
        triggerMessage.Text=trigger.Actions.FirstOrDefault(action=>action.Type=="message")?.Text??"";
        var wave=trigger.Actions.FirstOrDefault(action=>action.Type=="reinforce");
        reinforce.ButtonPressed=wave!=null;
        reinforcementPoint=wave?.At;
        reinforcementTeam.Select(wave?.Team??1);
        reinforcementKind.Select(wave==null?0:Math.Max(0,Array.FindIndex(ReinforcementKinds,kind=>kind.ToString()==wave.Kind)));
        reinforcementCount.Value=wave?.Count??2;
        RefreshTriggerForm();
    }

    private void ApplyTrigger()
    {
        if(triggerCondition.Selected==1&&triggerPoint==null){status.Text=T("Pick the trigger area on the map.");return;}
        if(reinforce.ButtonPressed&&reinforcementPoint==null){status.Text=T("Pick the reinforcement point on the map.");return;}
        var actions=new List<MissionAction>();
        if(reinforce.ButtonPressed)
            actions.Add(new("reinforce",Team:reinforcementTeam.Selected,Kind:ReinforcementKinds[reinforcementKind.Selected].ToString(),
                Count:(int)reinforcementCount.Value,At:reinforcementPoint));
        if(!string.IsNullOrWhiteSpace(triggerMessage.Text))
            actions.Add(new("message",Text:triggerMessage.Text.Trim()));
        if(actions.Count==0){status.Text=T("Enter a message or enable reinforcements.");return;}
        if(editedTrigger<0&&authoredTriggers.Count>=32){status.Text=T("A mission can have up to 32 editor triggers.");return;}
        var condition=triggerCondition.Selected==0?new MissionCondition("time",Seconds:(float)triggerSeconds.Value):
            new MissionCondition("area",Team:triggerTeam.Selected,At:triggerPoint,Radius:(float)triggerRadius.Value);
        if(editedTrigger<0)
        {
            int id=1;
            while(authoredTriggers.Any(t=>t.Id==MissionTriggerPrefix+id))id++;
            editedTrigger=authoredTriggers.Count;
            authoredTriggers.Add(new(MissionTriggerPrefix+id,condition,actions.ToArray()));
        }
        else authoredTriggers[editedTrigger]=authoredTriggers[editedTrigger] with {When=condition,Actions=actions.ToArray()};
        missionEdited=true;
        RefreshTriggerList();
        status.Text=T("Trigger applied.");
    }

    private void RemoveTrigger()
    {
        if(editedTrigger<0)return;
        authoredTriggers.RemoveAt(editedTrigger);
        missionEdited=true;
        ResetTriggerForm();RefreshTriggerList();
    }

    private void RefreshTriggerList()
    {
        triggerList.Clear();
        foreach(var trigger in authoredTriggers)
        {
            string condition=trigger.When.Type=="time"?
                Loc.F("After {0} s",trigger.When.Seconds):Loc.F("Enter area at {0}",MissionPointLabel(trigger.When.At));
            string detail=condition+"  ·  "+string.Join(" / ",trigger.Actions.Select(action=>T(action.Type=="message"?"Message":"Reinforcements")));
            var index=triggerList.AddItem(detail);
            var message=trigger.Actions.FirstOrDefault(action=>action.Type=="message")?.Text;
            triggerList.SetItemTooltip(index,string.IsNullOrEmpty(message)?detail:detail+"\n"+message);
        }
        if(editedTrigger>=0)triggerList.Select(editedTrigger);
        RefreshMissionMarkers();
    }

    private void AddTriggerMarkers(List<MapEditorCanvas.MissionMarker> markers)
    {
        for(int i=0;i<authoredTriggers.Count;i++)
        {
            if(i==editedTrigger)continue;
            var trigger=authoredTriggers[i];
            AddMissionMarker(markers,trigger.When.At,trigger.When.Radius,"c5a2f0","Trigger area");
            foreach(var action in trigger.Actions.Where(action=>action.Type=="reinforce"))
                AddMissionMarker(markers,action.At,0,"eab979","Reinforcements");
        }
        if(triggerCondition?.Selected==1)AddMissionMarker(markers,triggerPoint,(float)triggerRadius.Value,"d6b3ff","Trigger area");
        if(reinforce?.ButtonPressed==true)AddMissionMarker(markers,reinforcementPoint,0,"ffc789","Reinforcements");
    }
}
