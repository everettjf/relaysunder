// UiCapture.cs — 捕获界面截图供布局审阅。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditUiCapture。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// `--ui-capture` renders the real interface in each state the player meets and saves one capture per state, so a
// visual pass on the interface can be judged on pixels the way the effects were. It deliberately does NOT call
// SetProcess(false): the sidebar is filled in by UpdateEconomyUI inside _Process, and an audit that stops the
// process captures an uninitialised sidebar with empty catalog cards and unstyled tabs. The simulation is
// frozen with `paused` instead, and terrainComparisonCapture suppresses the pause overlay.
public partial class Main
{
    private async Task AuditUiCapture()
    {
        try
        {
            pauseWhenUnfocused=false;terrainComparisonCapture=true;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();
            async Task Settle()
            {
                for(int i=0;i<4;i++)
                {
                    QueueRedraw();
                    GetWindow().GrabFocus();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                }
            }
            async Task Shot(string name)
            {
                await Settle();
                SaveEffectShot(GetViewport().GetTexture().GetImage(),name);
            }
            await Shot("ui-main-menu");
            SelectMenuTab(true);
            await Shot("ui-advanced-menu");
            SelectMenuTab(false);
            ShowJev();jevKey.Text="";UpdateJevProviderSetup();
            await Shot("ui-jev-setup");
            if(LayaAvailable)
            {
                jevProviderChoice.Select(1);UpdateJevProviderSetup();
                await Shot("ui-laya-setup");
                jevProviderChoice.Select(0);
            }
            jevDialog.Hide();
            // The map picker only opens from the home page, before a match exists.
            ShowMapPicker();
            await Shot("ui-map-picker");
            MapPickerCancel();
            StartMatch();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!running||sim==null)throw new Exception("The UI capture could not start a match");
            // Frozen simulation, live interface.
            paused=true;sim.ComputerEnabled=false;
            sim.Teams[0].Credits=1380;
            var home=sim.Base(0).Position;
            var barracks=sim.Units.FirstOrDefault(u=>u.Kind==Kind.Barracks);
            if(barracks==null)barracks=sim.Spawn(0,Kind.Barracks,home+new Vector2(3,1));
            barracks.Construction=0;
            for(int i=0;i<3;i++)sim.Spawn(0,Kind.Infantry,home+new Vector2(-3+i,3));
            sim.Spawn(0,Kind.Tank,home+new Vector2(-2,4));
            sim.Spawn(0,Kind.Harvester,home+new Vector2(2,4));
            // The field-powers panel only appears once the abilities exist, so the fixture owns a factory and one
            // of each superweapon building.
            sim.Spawn(0,Kind.Factory,home+new Vector2(6,2)).Construction=0;
            sim.Spawn(0,Kind.StormConduit,home+new Vector2(-6,-4)).Construction=0;
            sim.Spawn(0,Kind.MissileSilo,home+new Vector2(-6,0)).Construction=0;
            sim.Spawn(0,Kind.ChronoChamber,home+new Vector2(-6,4)).Construction=0;
            sim.Spawn(0,Kind.FieldEmitter,home+new Vector2(-6,8)).Construction=0;
            SelectCatalog(CatalogSection.Structures);placing=null;
            selected.Clear();
            await Shot("ui-battle-build-none");
            SelectCatalog(CatalogSection.Defenses);
            await Shot("ui-battle-defenses");
            SelectCatalog(CatalogSection.Infantry);
            await Shot("ui-battle-infantry");
            SelectCatalog(CatalogSection.Vehicles);
            await Shot("ui-battle-recruit-none");
            SelectCatalog(CatalogSection.Structures);
            selected.Clear();selected.Add(barracks.Id);
            await Shot("ui-battle-building-selected");
            selected.Clear();
            foreach(var unit in sim.Units.Where(u=>u.Team==0&&u.Kind is Kind.Infantry or Kind.Tank).Take(3))selected.Add(unit.Id);
            await Shot("ui-battle-troops-selected");
            paused=false;strategyPanel.Visible=true;
            await Shot("ui-battle-ai-strategy");
            strategyPanel.Visible=false;BeginGroundTarget(false);
            await Shot("ui-battle-explicit-move");
            attackMove=false;paused=true;
            Loc.SetLanguage(GameLanguage.SimplifiedChinese,ui);RefreshMenuLanguage();UpdateEconomyUI();
            await Shot("ui-battle-troops-selected-zh");
            SelectCatalog(CatalogSection.Vehicles);
            await Shot("ui-battle-recruit-zh");
            Loc.SetLanguage(GameLanguage.English,ui);RefreshMenuLanguage();UpdateEconomyUI();
            SelectCatalog(CatalogSection.Structures);
            // A long move order, so the drawn route is on screen: this is the picture a player judges the
            // planning by, and the one that used to come out as a staircase of right angles.
            var ordered=sim.Units.Where(u=>u.Team==0&&(u.Kind is Kind.Infantry or Kind.Tank)&&selected.Contains(u.Id)).ToArray();
            // Close enough that both legs and the corner between them stay inside the frame.
            var destination=sim.Base(0).Position+new Vector2(7,6);
            foreach(var unit in ordered){sim.Order(unit,"move",-1,destination,Loc.T("Capture the crossing"),true);unit.Path.Clear();}
            // A second queued leg, so the plan turns a corner and the drawn route can be judged on its shape.
            foreach(var unit in ordered)sim.Order(unit,"move",-1,destination+new Vector2(-5,-8),Loc.T("Then fall back"),true,true);
            sim.RefreshVision();
            await Shot("ui-battle-move-order");
            ToggleAudioSettings();
            await Shot("ui-settings");
            ToggleAudioSettings();
            ToggleFieldManual();
            await Shot("ui-field-manual");
            OpenEncyclopedia();
            await Shot("ui-encyclopedia");
            ToggleFieldManual();
            ToggleAiMonitor();
            await Shot("ui-ai-monitor");
            ToggleAiMonitor();
            ShowParticipantLobby();
            await Shot("ui-participant-lobby");
            participantLobby.Hide();
            ShowReplayBrowser();
            await Shot("ui-replay-browser");
            if(replayBrowser!=null&&replayBrowser.Visible)replayBrowser.Visible=false;
            // The debrief is what a finished match shows; force it rather than playing a whole match out.
            running=true;result.Visible=true;sidebar.Visible=false;UpdateDebrief();
            await Shot("ui-debrief");
            result.Visible=false;sidebar.Visible=true;
            GD.Print("UI_CAPTURE_OK");
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
