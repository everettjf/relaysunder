// CompactBattleControlsAudit.cs — 检查紧凑窗口中的战斗控件交互。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditCompactBattleControls。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：检查紧凑窗口中的战斗控件交互；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditCompactBattleControls()
    {
        var oldSim=sim;var oldSelection=selected.ToArray();var oldOffset=camera.Offset;float oldZoom=camera.Zoom;
        bool oldRunning=running,oldPaused=paused;var oldPlacement=placing;bool oldAttack=attackMove;
        try
        {
            sim=new Simulation(expandedMap:false){ComputerEnabled=false};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();sim.Ores.Clear();
            sim.Spawn(0,Kind.Base,new(6,6));sim.Spawn(1,Kind.Base,new(24,24));
            var tank=sim.Spawn(0,Kind.Tank,new(8,8));var mate=sim.Spawn(0,Kind.Tank,new(9,8));
            var factory=sim.Spawn(0,Kind.Factory,new(6,9));
            sim.Spawn(0,Kind.PowerPlant,new(5,9));
            var enemy=sim.Spawn(1,Kind.Tank,new(11,8));
            sim.Teams[0].Credits=10000;sim.RefreshVision();
            running=true;paused=false;placing=null;attackMove=false;camera.Zoom=1;
            camera.Offset=Vector2.Zero;camera.Offset=new Vector2(500,380)-Project(tank.Position);
            selected.Clear();selected.Add(tank.Id);UpdateEconomyUI();
            void Check(bool good,string reason){if(!good)throw new Exception(reason);}
            void Click(Vector2 point,MouseButton button,bool shift=false)
            {
                _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=button,Pressed=true,ShiftPressed=shift});
                _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=button,Pressed=false,ShiftPressed=shift});
            }
            Vector2 Map(Vector2 world)=>minimapOrigin+world*minimapCell;
            void AssertSelection()=>Check(selected.SetEquals(new[]{tank.Id}),"Recruitment or command changed frontline selection");

            trainButtons[Kind.Tank].EmitSignal(Button.SignalName.Pressed);UpdateEconomyUI();
            Check(factory.Queue.Count==1,"Recruit button failed to enqueue");AssertSelection();
            Check(queueInfo.Text==ProductionSummary(factory),"Queue readout did not follow unselected producer");
            Check(!fieldManualButton.Visible&&!aiStatusButton.Visible,"Secondary tools still cover combat controls");
            // Real selected-state layout, across parents: the old no-selection audit missed this overlap.
            var controls=sidebar.GetChildren().OfType<Control>().Where(c=>c.Visible&&c is Button or Label)
                .Concat(new Control[]{fieldManualButton,aiStatusButton,feed}.Where(c=>c.Visible)).ToArray();
            for(int i=0;i<controls.Length;i++)for(int j=i+1;j<controls.Length;j++)
                Check(!controls[i].GetGlobalRect().Intersects(controls[j].GetGlobalRect()),
                    $"Selected-state controls overlap: {controls[i].Name} / {controls[j].Name}");
            // Multi-producer progress must remain on the active job even when another factory is empty.
            var secondFactory=sim.Spawn(0,Kind.Factory,new(4,12));
            factory.Queue[0].Remaining=Content.Get(Kind.Tank).Seconds*.5f;
            UpdateEconomyUI();
            Check(activeByKind[Kind.Tank]==factory&&Math.Abs(catalogProgress[trainButtons[Kind.Tank]].Value-.5)<.001,"Empty factory hid active production progress");
            trainButtons[Kind.Tank].EmitSignal(Button.SignalName.Pressed);UpdateEconomyUI();
            Check(secondFactory.Queue.Count==1&&queuedByKind[Kind.Tank]==2&&queueBadges[trainButtons[Kind.Tank]].Text=="×2","Multi-factory queue badge is not aggregated");
            Check(activeByKind[Kind.Tank]==factory,"Progress jumped to the newest producer");
            locateProductionButton.EmitSignal(Button.SignalName.Pressed);
            Check(selected.SetEquals(new[]{secondFactory.Id}),"Locate production did not select the last recruited producer");
            selected.Clear();selected.Add(tank.Id);camera.Offset=Vector2.Zero;camera.Offset=new Vector2(500,380)-Project(tank.Position);
            secondFactory.Queue.Clear();
            foreach(var section in Enum.GetValues<CatalogSection>())
            {
                SelectCatalog(section);UpdateEconomyUI();
                Check(buildButtons.Concat(trainButtons).Where(p=>p.Value.Visible).All(p=>SectionFor(p.Key)==section),"Catalog leaks another category");
            }
            SelectCatalog(CatalogSection.Structures);
            int beforeCancel=tank.Revision;
            placing=Kind.PowerPlant;Click(Project(new(12,11)),MouseButton.Right);
            Check(placing==null&&tank.Revision==beforeCancel&&!swallowRightRelease,"Placement cancellation leaked a movement order");
            var site=(from x in Enumerable.Range(0,sim.Width) from y in Enumerable.Range(0,sim.Height)
                let point=new Vector2(x,y) where sim.CanBuild(0,Kind.PowerPlant,point)==""&&Project(point).X<BattleRight select point).First();
            placing=Kind.PowerPlant;Click(Project(site),MouseButton.Left);AssertSelection();
            Check(placing==null&&sim.Units.Any(u=>u.Kind==Kind.PowerPlant&&u.Position==site),"Building placement failed");
            selected.Clear();selected.Add(factory.Id);var priorRally=factory.Rally;
            var dragPoint=Project(new(12,11));
            _UnhandledInput(new InputEventMouseButton{Position=dragPoint,ButtonIndex=MouseButton.Right,Pressed=true});
            Check(factory.Rally==priorRally,"Right press changed rally before release");
            _UnhandledInput(new InputEventMouseMotion{Position=dragPoint+new Vector2(40,0),Relative=new(40,0),ButtonMask=MouseButtonMask.Right});
            _UnhandledInput(new InputEventMouseButton{Position=dragPoint+new Vector2(40,0),ButtonIndex=MouseButton.Right,Pressed=false});
            Check(factory.Rally==priorRally,"Right-drag changed the factory rally");
            selected.Clear();selected.Add(tank.Id);
            moveControlButton.EmitSignal(Button.SignalName.Pressed);Click(Project(enemy.Position),MouseButton.Left);
            Check(tank.Action=="move"&&groundTarget==GroundTarget.None,"Explicit Move attacked an enemy instead");
            UpdateEconomyUI();Check(controlState.Text.Contains("Manual 1"),"Manual control indicator is incorrect");
            guardControlButton.EmitSignal(Button.SignalName.Pressed);UpdateEconomyUI();
            Check(controlState.Text.Contains("Guard 1"),"Guard indicator is incorrect");
            strategyButton.EmitSignal(Button.SignalName.Pressed);Check(strategyPanel.Visible,"AI strategy does not open");
            strategyButton.EmitSignal(Button.SignalName.Pressed);Check(!strategyPanel.Visible,"AI strategy does not close");
            // Radar is inside a GUI sidebar: exercise its _Input route as well as unhandled input.
            _Input(new InputEventMouseButton{Position=Map(new(12,10)),ButtonIndex=MouseButton.Right,Pressed=true});
            _Input(new InputEventMouseButton{Position=Map(new(12,10)),ButtonIndex=MouseButton.Right,Pressed=false});
            Check(tank.Action=="move"&&tank.Goal.DistanceTo(new Vector2(12,10))<1.6f,"Sidebar consumed radar commands");
            GD.Print("UNIFIED_SIDEBAR_OK: four categories, multi-factory counts/stable progress, locate producer, placement selection/cancel, rally drag, explicit move, manual/guard state, policy panel and GUI radar input");
            sim.Teams[0].Credits=0;
            trainButtons[Kind.Tank].EmitSignal(Button.SignalName.Pressed);AssertSelection();
            Check(factory.Queue.Count==1,"Rejected recruitment changed queue");
            sim.Teams[0].Credits=10000;

            // Shift toggles only the clicked unit, even on successive clicks within the double-click window.
            Click(UnitScreen(mate),MouseButton.Left,true);
            Check(selected.SetEquals(new[]{tank.Id,mate.Id}),"Shift-click did not add the unit");
            Click(UnitScreen(mate),MouseButton.Left,true);AssertSelection();
            Click(UnitScreen(mate),MouseButton.Left,true);
            Check(selected.Count==2,"Rapid Shift-click incorrectly selected all or lost the unit");
            selected.Clear();selected.Add(tank.Id);

            var destination=new Vector2(12,10);int revision=tank.Revision;
            var fieldPoint=Project(destination);var sidebarPoint=new Vector2(BattleRight+40,350);
            _Input(new InputEventMouseButton{Position=sidebarPoint,ButtonIndex=MouseButton.Right,Pressed=true});
            _Input(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            _UnhandledInput(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            Check(tank.Revision==revision,"Sidebar-to-battlefield release issued an order without a battlefield press");
            _Input(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=true});
            _Input(new InputEventMouseButton{Position=sidebarPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            _Input(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            _UnhandledInput(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            Check(tank.Revision==revision,"Battlefield-to-sidebar release left a pending order");
            var beforeSidebarDrag=camera.Offset;
            _Input(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=true});
            _Input(new InputEventMouseMotion{Position=sidebarPoint,Relative=sidebarPoint-fieldPoint,ButtonMask=MouseButtonMask.Right});
            Check(rightButtonDragged&&camera.Offset!=beforeSidebarDrag,"Right drag stopped at the sidebar boundary");
            _Input(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            _UnhandledInput(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            Check(tank.Revision==revision,"Right drag crossing sidebar issued an order");
            camera.Offset=beforeSidebarDrag;
            _Input(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=true});
            _Input(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            _UnhandledInput(new InputEventMouseButton{Position=fieldPoint,ButtonIndex=MouseButton.Right,Pressed=false});
            Check(tank.Revision>revision,"Battlefield right-click was lost after crossing sidebar");
            revision=tank.Revision;
            Click(Map(destination),MouseButton.Right);
            Check(tank.Revision>revision&&tank.Action=="move"&&tank.Goal.DistanceTo(destination)<1.6f,"Minimap move failed");AssertSelection();
            var first=tank.Goal;
            Click(Map(new(14,10)),MouseButton.Right,true);
            Check(tank.Goal==first&&tank.Orders.Count==1,"Minimap Shift command did not preserve and queue");
            Click(Map(destination),MouseButton.Right);
            Check(tank.Orders.Count==0,"Plain minimap command retained old queue");
            _UnhandledInput(new InputEventKey{Keycode=Key.A,Pressed=true});
            Click(Map(new(13,10)),MouseButton.Left);
            Check(tank.Action=="advance"&&!attackMove&&!dragging,"A + minimap left-click did not attack-move");AssertSelection();
            _UnhandledInput(new InputEventKey{Keycode=Key.A,Pressed=true});
            Click(Project(new(12,11)),MouseButton.Left);
            Check(tank.Action=="advance"&&!attackMove,"A + battlefield left-click did not attack-move");AssertSelection();
            Click(Map(enemy.Position),MouseButton.Right);
            Check(tank.Action=="attack"&&tank.Target==enemy.Id,"Visible minimap enemy was not attacked");
            enemy.Position=new(sim.Width-3,sim.Height-3);sim.RefreshVision();
            Check(!CanView(enemy),"Fog fixture is visible");
            Click(Map(enemy.Position),MouseButton.Right);
            Check(tank.Action=="move"&&tank.Target!=enemy.Id,"Minimap acquired an enemy in fog");

            selected.Clear();selected.Add(factory.Id);var rallyGoal=new Vector2(10,12);
            Click(Map(rallyGoal),MouseButton.Right);
            Check(factory.Rally.DistanceTo(rallyGoal)<.01f,"Minimap producer rally failed");
            selected.Add(tank.Id);var rally=factory.Rally;revision=tank.Revision;
            Click(Map(destination),MouseButton.Right);
            Check(tank.Revision>revision&&factory.Rally==rally,"Mixed selection changed rally instead of commanding troops");
            selected.Clear();selected.Add(tank.Id);
            revision=tank.Revision;paused=true;Click(Map(destination),MouseButton.Right);
            Check(tank.Revision==revision,"Paused minimap issued an order");paused=false;
            placing=Kind.PowerPlant;Click(Map(destination),MouseButton.Right);
            Check(tank.Revision==revision&&placing==Kind.PowerPlant,"Minimap leaked through construction mode");placing=null;
            targetingSupport=true;Click(Map(destination),MouseButton.Right);
            Check(tank.Revision==revision&&targetingSupport,"Minimap leaked through support targeting");targetingSupport=false;
            // Press outside the map, release inside: navigation must not create an unrelated command.
            _UnhandledInput(new InputEventMouseButton{Position=Project(destination),ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=Map(destination),ButtonIndex=MouseButton.Right,Pressed=false});
            Check(tank.Revision==revision,"Outside-to-minimap release issued an order");
            _UnhandledInput(new InputEventMouseButton{Position=Map(destination),ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=Project(destination),ButtonIndex=MouseButton.Right,Pressed=false});
            Check(tank.Revision==revision,"Minimap-to-battlefield release issued an order");
            _UnhandledInput(new InputEventMouseButton{Position=Map(new(10,10)),ButtonIndex=MouseButton.Left,Pressed=true});
            _UnhandledInput(new InputEventMouseMotion{Position=Map(new(15,14)),ButtonMask=MouseButtonMask.Left});
            Check(Project(new Vector2(15,14)).DistanceTo(battleCenter)<.01f,"Minimap drag did not track camera");
            _Input(new InputEventMouseButton{Position=new(BattleRight+30,300),ButtonIndex=MouseButton.Left,Pressed=false});
            var offset=camera.Offset;
            _UnhandledInput(new InputEventMouseMotion{Position=Map(new(12,12)),ButtonMask=MouseButtonMask.Left});
            Check(camera.Offset==offset&&!minimapDragging,"Sidebar release left minimap dragging");
            sim=new Simulation(participants:MatchParticipants.FreeForAll(3,false)){ComputerEnabled=false};
            var watched=sim.Units.First(u=>u.Team==0&&!u.Building);selected.Clear();selected.Add(watched.Id);
            revision=watched.Revision;
            Check(IsParticipantSpectator,"Spectator fixture owns a human seat");
            Click(Map(watched.Position+new Vector2(2,2)),MouseButton.Right);
            Check(watched.Revision==revision,"Spectator minimap issued an order");
            GD.Print("COMPACT_BATTLE_CONTROLS_OK: recruit selection/queue, selected-state layout, Shift toggle, both attack-move surfaces, minimap move/queue/visible attack/fog/rally/mixed selection, pause/targeting/spectator isolation and drag release");
        }
        finally
        {
            sim=oldSim;selected.Clear();foreach(var id in oldSelection)selected.Add(id);
            camera.Offset=oldOffset;camera.Zoom=oldZoom;running=oldRunning;paused=oldPaused;placing=oldPlacement;attackMove=oldAttack;
            minimapDragging=minimapRightHeld=rightButtonHeld=rightButtonDragged=dragging=panningBattle=targetingSupport=false;
            UpdateEconomyUI();
        }
    }
}
