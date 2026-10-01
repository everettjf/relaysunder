// MapEditorMission.cs — 地图编辑器的任务模式：为当前双人地图填写任务标题、简报、目标（摧毁核心或坚守）、时长与敌方模式，导出为战役页面里的自定义任务。
// 学习顺序：Scripts/Application/MapEditing/MissionTemplate.cs → MapEditorView.cs → 当前文件。
// 使用方式：主线程控件；导出前先做地图校验，地图与任务一同写入容器内的 user://missions，不覆盖内置战役。
// 阅读入口：BuildMissionSection、ExportMission。
// 项目导航与修改验证：docs/MAP_EDITOR.md、docs/CAMPAIGN.md。
using Godot;
using System.Linq;
namespace SignalFront;
public partial class MapEditorView
{
    private LineEdit missionTitle=null!;
    private TextEdit missionBriefing=null!;
    private OptionButton missionGoal=null!;
    private SpinBox missionMinutes=null!;
    private CheckButton missionEnemyBuilds=null!;

    private void BuildMissionSection(VBoxContainer properties)
    {
        properties.AddChild(new HSeparator());properties.AddChild(Label("Mission (campaign export)"));
        properties.AddChild(Label("Mission title"));missionTitle=new LineEdit{MaxLength=80};properties.AddChild(missionTitle);
        properties.AddChild(Label("Briefing"));missionBriefing=new TextEdit{CustomMinimumSize=new(240,60),WrapMode=TextEdit.LineWrappingMode.Boundary};properties.AddChild(missionBriefing);
        properties.AddChild(Label("Goal"));missionGoal=Choice(new[]{"Destroy the enemy command core","Hold out against attack waves"});properties.AddChild(missionGoal);
        properties.AddChild(Label("Minutes to hold out"));missionMinutes=new SpinBox{MinValue=1,MaxValue=30,Step=1,Value=5};properties.AddChild(missionMinutes);
        missionEnemyBuilds=new CheckButton{ButtonPressed=true};Loc.Bind(missionEnemyBuilds,"Enemy builds a base and attacks");properties.AddChild(missionEnemyBuilds);
        missionGoal.ItemSelected+=i=>{missionEnemyBuilds.ButtonPressed=i==0;};
        var hint=Label("Factions come from slots 1 (you) and 2 (enemy) above. Exported missions appear under Campaign on the main menu.");
        hint.AutowrapMode=TextServer.AutowrapMode.WordSmart;hint.CustomMinimumSize=new(240,0);properties.AddChild(hint);
        properties.AddChild(Button("Export mission",ExportMission));
    }

    private void ExportMission()
    {
        Try(()=>
        {
            Canvas.Finish();ApplyProperties();Validate();
            if(issues.Any(i=>i.Error)){status.Text=T("Fix the map errors before exporting a mission.");return;}
            var map=Session.Export();
            Faction Seat(int index)=>index<seatChoices.Count?Factions.FromChoice(seatChoices[index].faction.Selected):Factions.Playable[index%3];
            var mission=MissionTemplate.Build(map,missionTitle.Text,missionBriefing.Text,(MissionGoal)missionGoal.Selected,(int)missionMinutes.Value,
                missionEnemyBuilds.ButtonPressed,Seat(0),Seat(1),out var problem);
            if(mission==null){status.Text=T("Mission not exported:")+" "+T(problem);return;}
            if(!MissionCatalog.SaveCustom(mission,out var message,map)){status.Text=T("Mission not exported:")+" "+T(message);return;}
            status.Text=T("Mission exported. Open Campaign on the main menu to play it.");
        });
    }
}
