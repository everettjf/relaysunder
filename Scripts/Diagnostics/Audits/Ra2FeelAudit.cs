// Ra2FeelAudit.cs — 检查上下文光标、强制移动、同类选择、编组追加、镜头书签、出售模式、左键下令、摇杆滚屏与 revision 30 的 Ctrl 强制攻击。
// 学习顺序：Scripts/Diagnostics/Audits/Ra2ControlsAudit.cs → Scripts/Presentation/Input/ContextCursor.cs → 当前诊断。
// 使用方式：在开发构建中由 --ui-layout-audit 调用；只使用真实输入处理函数，结束后恢复世界、选择、镜头与操控设置。
// 阅读入口：AuditRa2Feel。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：检查红警式操控细节与光标预测；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditRa2Feel()
    {
        var previousSim=sim;var previousSelected=selected.ToArray();float previousZoom=camera.Zoom;var previousOffset=camera.Offset;
        bool previousRunning=running,previousPaused=paused,previousJoystick=rightDragJoystick,previousLeftClick=leftClickOrders,previousCursors=contextCursorsEnabled,previousSidebarBuild=buildReadyThenPlace;
        try
        {
            sim=new Simulation(expandedMap:false){ComputerEnabled=false};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();
            sim.Spawn(0,Kind.Base,new(6,6));
            var tank=sim.Spawn(0,Kind.Tank,new(8,8));
            var mate=sim.Spawn(0,Kind.Tank,new(9,9));
            var rifle=sim.Spawn(0,Kind.Infantry,new(7,9));
            var power=sim.Spawn(0,Kind.PowerPlant,new(4,9));
            var enemy=sim.Spawn(1,Kind.Tank,new(12,8));
            sim.RefreshVision();
            running=true;paused=false;camera.Zoom=1;camera.Offset=Vector2.Zero;placing=null;
            rightDragJoystick=false;leftClickOrders=false;contextCursorsEnabled=true;
            SetBuildingCursorMode(BuildingCursorMode.None);groundTarget=GroundTarget.None;
            rightButtonHeld=rightButtonDragged=false;edgeScrollDirection=Vector2.Zero;

            // The cursor predicts the order a right click would send.
            selected.Clear();selected.Add(tank.Id);
            var interior=Project(new Vector2(10,11));
            if(ResolveBattleCursor(UnitScreen(enemy))!="attack")throw new Exception("Cursor over a visible enemy is not attack: "+ResolveBattleCursor(UnitScreen(enemy)));
            if(ResolveBattleCursor(interior)!="move")throw new Exception("Cursor over open ground is not move: "+ResolveBattleCursor(interior));
            if(ResolveBattleCursor(UnitScreen(mate))!="select")throw new Exception("Cursor over an own unit is not select");
            sim.Rocks.Add(new Vector2I(10,11));
            if(ResolveBattleCursor(interior)!="nomove")throw new Exception("Cursor over known blocked ground is not no-go");
            sim.Rocks.Remove(new Vector2I(10,11));
            selected.Clear();
            if(ResolveBattleCursor(interior)!="pointer")throw new Exception("Cursor without a selection is not the pointer");
            selected.Add(power.Id);
            if(ResolveBattleCursor(interior)!="pointer")throw new Exception("A power plant predicted a rally point");
            rightButtonDragged=true;rightButtonPressAt=interior;
            if(!ResolveBattleCursor(interior+new Vector2(-60,0)).StartsWith("scroll_"))throw new Exception("Right drag does not show a scroll cursor");
            rightButtonDragged=false;

            // Alt + right click forces a move even onto an enemy.
            selected.Clear();selected.Add(tank.Id);
            var enemyPoint=UnitScreen(enemy);
            _UnhandledInput(new InputEventMouseButton{Position=enemyPoint,ButtonIndex=MouseButton.Right,Pressed=true,AltPressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=enemyPoint,ButtonIndex=MouseButton.Right,Pressed=false,AltPressed=true});
            if(tank.Action!="move"||tank.Target==enemy.Id)throw new Exception($"Alt + right click did not force a move: {tank.Action} target={tank.Target}");

            // E selects the same kind on screen, and again across the map.
            selected.Clear();selected.Add(tank.Id);
            _UnhandledInput(new InputEventKey{Keycode=Key.E,Pressed=true});
            if(!selected.Contains(mate.Id)||selected.Contains(rifle.Id))throw new Exception("E did not select the same kind");

            // Shift + number appends to a group.
            selected.Clear();selected.Add(tank.Id);
            _UnhandledInput(new InputEventKey{Keycode=Key.Key4,Pressed=true,MetaPressed=true});
            selected.Clear();selected.Add(rifle.Id);
            _UnhandledInput(new InputEventKey{Keycode=Key.Key4,Pressed=true,ShiftPressed=true});
            if(!groups.TryGetValue(3,out var stored)||!stored.Contains(tank.Id)||!stored.Contains(rifle.Id))throw new Exception("Shift + number did not append to the group");

            // Camera bookmarks return to the saved view.
            camera.Offset=new Vector2(-120,40);
            _UnhandledInput(new InputEventKey{Keycode=Key.F2,Pressed=true,MetaPressed=true});
            var savedOffset=camera.Offset;camera.Offset=Vector2.Zero;
            _UnhandledInput(new InputEventKey{Keycode=Key.F2,Pressed=true});
            if(camera.Offset.DistanceTo(savedOffset)>.5f)throw new Exception($"F2 did not return to the bookmark: {camera.Offset} vs {savedOffset}");
            camera.Offset=Vector2.Zero;

            // Sell mode: Z arms it, a click on an own structure sells it, right click ends it.
            selected.Clear();
            _UnhandledInput(new InputEventKey{Keycode=Key.Z,Pressed=true});
            if(buildingCursorMode!=BuildingCursorMode.Sell)throw new Exception("Z did not arm sell mode");
            var plant=UnitScreen(power);
            if(ResolveBattleCursor(plant)!="sell")throw new Exception("Sell cursor missing over an own structure: "+ResolveBattleCursor(plant));
            if(ResolveBattleCursor(UnitScreen(sim.Base(0)))!="nosell")throw new Exception("Core does not show no-sell");
            _UnhandledInput(new InputEventMouseButton{Position=plant,ButtonIndex=MouseButton.Left,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=plant,ButtonIndex=MouseButton.Left,Pressed=false});
            if(power.Alive&&sim.Units.Contains(power))throw new Exception("Sell mode click did not sell the structure");
            _UnhandledInput(new InputEventMouseButton{Position=interior,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=interior,ButtonIndex=MouseButton.Right,Pressed=false});
            if(buildingCursorMode!=BuildingCursorMode.None)throw new Exception("Right click did not end sell mode");

            // Left-click scheme: left click on ground orders, right click deselects.
            leftClickOrders=true;
            selected.Clear();selected.Add(mate.Id);int revision=mate.Revision;
            var ground=Project(new Vector2(11,12));
            _UnhandledInput(new InputEventMouseButton{Position=ground,ButtonIndex=MouseButton.Left,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=ground,ButtonIndex=MouseButton.Left,Pressed=false});
            if(mate.Revision==revision||!selected.Contains(mate.Id))throw new Exception("Left-click scheme did not order the selection");
            _UnhandledInput(new InputEventMouseButton{Position=ground,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=ground,ButtonIndex=MouseButton.Right,Pressed=false});
            if(selected.Count!=0)throw new Exception("Right click did not deselect in the left-click scheme");
            leftClickOrders=false;

            // Joystick right drag keeps scrolling from the pull distance while held.
            rightDragJoystick=true;camera.Offset=Vector2.Zero;
            RightButtonPressed(interior);
            CameraInput(new InputEventMouseMotion{ButtonMask=MouseButtonMask.Right,Position=interior+new Vector2(60,0),Relative=new Vector2(60,0)});
            if(camera.Offset!=Vector2.Zero)throw new Exception("Joystick drag moved the map with the pointer");
            // Revision 24 custom battle: sidebar construction, batch recruitment and card cancellation.
            sim=new Simulation(participants:MatchParticipants.FreeForAll(2,true),adaptiveParticipantLayout:true){ComputerEnabled=false};
            sim.Teams[0].Credits=5000;sim.RefreshVision();buildReadyThenPlace=true;
            buildButtons[Kind.PowerPlant].EmitSignal(BaseButton.SignalName.Pressed);
            if(sim.Teams[0].LaneKind[0]!=(int)Kind.PowerPlant||placing!=null)throw new Exception("Build card did not start sidebar construction: "+lastEvent);
            ResetAnnouncer();UpdateAnnouncer();announcementNextAt.Clear();
            for(int i=0;i<9*30;i++)sim.Tick(1f/30);
            UpdateAnnouncer();
            if(!announcerCaption.Visible||announcerCaption.Text!=Loc.T("Structure ready"))throw new Exception("A finished lane was not announced: "+announcerCaption.Text);
            buildButtons[Kind.PowerPlant].EmitSignal(BaseButton.SignalName.Pressed);
            if(placing!=Kind.PowerPlant||!PlacingReadyStructure)throw new Exception("Ready card did not pick the structure up for placement");
            var home=sim.Base(0).Position;
            var site=Enumerable.Range(-6,13).SelectMany(x=>Enumerable.Range(-6,13).Select(y=>home+new Vector2(x,y)))
                .Where(p=>sim.BuildSiteRequirement(0,Kind.PowerPlant,p)=="").OrderBy(p=>p.DistanceSquaredTo(home)).ThenBy(p=>p.X).ThenBy(p=>p.Y).First();
            camera.Offset+=battleCenter-Project(site);
            int structures=sim.Units.Count(u=>u.Building);
            EconomyInput(new InputEventMouseButton{Position=Project(site),ButtonIndex=MouseButton.Left,Pressed=true});
            if(sim.Units.Count(u=>u.Building)!=structures+1||placing!=null||sim.Teams[0].LaneKind[0]!=-1)throw new Exception("Placing the ready structure failed: "+lastEvent);
            var barracks=sim.Spawn(0,Kind.Barracks,home+new Vector2(-3,3));
            RecruitFromCard(Kind.Infantry,batch:true);
            if(barracks.Queue.Count!=5)throw new Exception($"Shift-click queued {barracks.Queue.Count}, not five");
            CancelFromCard(Kind.Infantry);
            if(!barracks.ProductionHeld||barracks.Queue.Count!=5)throw new Exception("First right-click on the card did not put production on hold");
            float credits=sim.Teams[0].Credits;
            CancelFromCard(Kind.Infantry);
            if(barracks.Queue.Count!=4||sim.Teams[0].Credits<=credits)throw new Exception("Second right-click on the card did not cancel one unit with a refund");
            RecruitFromCard(Kind.Infantry);
            if(barracks.ProductionHeld||barracks.Queue.Count!=4)throw new Exception("Clicking a held card did not resume production");
            var doomed=sim.Spawn(0,Kind.Tank,home+new Vector2(4,-3));
            UpdateAnnouncer();announcementNextAt.Clear();
            sim.ApplyDamage(doomed,100000,1);
            UpdateAnnouncer();
            if(announcerCaption.Text!=Loc.T("Unit lost"))throw new Exception("A destroyed tank was not announced as lost: "+announcerCaption.Text);

            // Revision 30 force fire through the real input path: Ctrl/Cmd + right-click on an own squad attacks it, and on
            // open ground only the siege crawler fires while the tank is refused with a reason.
            var spot=Enumerable.Range(-9,19).SelectMany(x=>Enumerable.Range(-9,19).Select(y=>home+new Vector2(x,y)))
                .Where(p=>p.DistanceTo(home)>=5&&Enumerable.Range(-1,3).All(dx=>Enumerable.Range(-1,3).All(dy=>sim.Walkable(Simulation.Cell(p+new Vector2(dx*2,dy*2)))))&&!sim.Units.Any(u=>u.Position.DistanceTo(p)<4))
                .OrderBy(p=>p.DistanceSquaredTo(home)).ThenBy(p=>p.X).ThenBy(p=>p.Y).First();
            var gunner=sim.Spawn(0,Kind.Artillery,spot+new Vector2(-2,0));var escort=sim.Spawn(0,Kind.Tank,spot+new Vector2(-2,2));var squad=sim.Spawn(0,Kind.Infantry,spot+new Vector2(2,-2));
            sim.RefreshVision();camera.Offset+=battleCenter-Project(spot);
            selected.Clear();selected.Add(gunner.Id);selected.Add(escort.Id);
            var squadPoint=UnitScreen(squad);var groundPoint=Project(spot+new Vector2(2,2));
            _UnhandledInput(new InputEventMouseButton{Position=squadPoint,ButtonIndex=MouseButton.Right,Pressed=true,CtrlPressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=squadPoint,ButtonIndex=MouseButton.Right,Pressed=false,CtrlPressed=true});
            if(escort.Action!="attack"||escort.Target!=squad.Id||squad.Action!="hold")throw new Exception($"Ctrl + right click on an own squad did not order an attack on it: {escort.Action} target={escort.Target} squad={squad.Action}");
            _UnhandledInput(new InputEventMouseButton{Position=groundPoint,ButtonIndex=MouseButton.Right,Pressed=true,CtrlPressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=groundPoint,ButtonIndex=MouseButton.Right,Pressed=false,CtrlPressed=true});
            if(gunner.Action!="attack-ground"||escort.Action!="attack")throw new Exception($"Ctrl + right click on the ground did not order ground fire for the crawler alone: crawler={gunner.Action} tank={escort.Action}");
            if(commandRejectionUntil<=CommandFeedbackNow||commandRejection!=Loc.F("{0} units cannot fire at the ground (siege units only)",1))throw new Exception("The tank's refusal of ground fire was not shown: "+commandRejection);
            // The cursor reads the live Ctrl key; a synthetic press only counts where the engine registers it.
            string forceCursors="force-fire cursors skipped (synthetic Ctrl not registered)";
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Ctrl,PhysicalKeycode=Key.Ctrl,Pressed=true});Input.FlushBufferedEvents();
            if(Input.IsKeyPressed(Key.Ctrl))
            {
                if(ResolveBattleCursor(squadPoint)!="force_fire")throw new Exception("Ctrl over an own squad is not force fire: "+ResolveBattleCursor(squadPoint));
                if(ResolveBattleCursor(groundPoint)!="force_fire")throw new Exception("Ctrl over open ground with a crawler selected is not force fire: "+ResolveBattleCursor(groundPoint));
                selected.Clear();selected.Add(escort.Id);
                if(ResolveBattleCursor(groundPoint)!="nomove")throw new Exception("Ctrl over open ground with only a tank selected is not no-go: "+ResolveBattleCursor(groundPoint));
                Input.ParseInputEvent(new InputEventKey{Keycode=Key.Ctrl,PhysicalKeycode=Key.Ctrl,Pressed=false});Input.FlushBufferedEvents();
                forceCursors="force-fire cursors";
            }
            GD.Print("RA2_FEEL_OK: announcer, context cursors, Alt force-move, E type select, Shift group append, F2 bookmark, sell mode, left-click scheme, joystick drag, sidebar construction, batch recruit, card hold/cancel/resume, Ctrl force fire on own unit and ground, "+forceCursors);
        }
        finally
        {
            sim=previousSim;selected.Clear();foreach(int id in previousSelected)selected.Add(id);
            camera.Zoom=previousZoom;camera.Offset=previousOffset;running=previousRunning;paused=previousPaused;
            rightDragJoystick=previousJoystick;leftClickOrders=previousLeftClick;contextCursorsEnabled=previousCursors;buildReadyThenPlace=previousSidebarBuild;
            SetBuildingCursorMode(BuildingCursorMode.None);groundTarget=GroundTarget.None;
            placing=null;dragging=false;panningBattle=false;rightButtonHeld=false;rightButtonDragged=false;
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Ctrl,PhysicalKeycode=Key.Ctrl,Pressed=false});Input.FlushBufferedEvents();
            ApplyCursor("");
        }
    }
}
