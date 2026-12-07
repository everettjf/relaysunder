// MapEditorHost.cs — 主菜单、独立编辑页与试玩会话之间的组合边界。
// 学习顺序：Main.cs → Runtime/BattleTransition.cs → MapEditorView.cs。
// 使用方式：只在主线程开关页面；试玩沿正常换局路径取消旧工作，草稿不随模拟推进。
using Godot;
namespace SignalFront;

public partial class Main
{
    private MapEditorView? mapEditor;
    private bool editorPlaytest;
    private void ShowMapEditor()
    {
        if(mapEditor==null)
        {
            mapEditor=new MapEditorView{Theme=CreateInterfaceTheme()};ui.AddChild(mapEditor);
            mapEditor.Closed+=()=>{mapEditor.Hide();menu.Show();};
            mapEditor.PlayRequested+=(document,participants)=>
            {
                // Validate/build before retiring the editor so failures leave its draft visible.
                var world=MapPlayability.CreateWorld(document,participants,startingFunds);
                StartEditorPlaytest(world);
            };
            mapEditor.MissionPlayRequested+=(mission,map)=>StartEditorPlaytest(Simulation.ForMission(mission,map));
        }
        menu.Hide();mapEditor.Show();
    }

    private void StartEditorPlaytest(Simulation world)
    {
        StartBattleWorld(world);
        model=RulesOnlyModel;battle.ConfigureStartingAi(tactical);spectatorOwner=-1;
        editorPlaytest=true;mapEditor!.Hide();ResetBattleCamera();RefreshTerrainStyle();UpdateParticipantView();
    }
}
