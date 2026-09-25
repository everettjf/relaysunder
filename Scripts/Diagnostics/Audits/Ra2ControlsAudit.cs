// Ra2ControlsAudit.cs — 检查停止、守卫、展开、散开等操作。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditRa2Controls。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：检查停止、守卫、展开、散开等操作；与同名 partial 类型共享状态。
public partial class Main
{
    // Verifies the Red Alert 2 style control changes through the real input handlers: a right click
    // orders on release, a right drag scrolls without ordering, edge scrolling only acts along the
    // battlefield edge, Space jumps to the last event, S/G/D/X behave as documented and the zero key
    // reaches the tenth control group.
    private void AuditRa2Controls()
    {
        var previousSim=sim;var previousSelected=selected.ToArray();float previousZoom=camera.Zoom;var previousOffset=camera.Offset;
        bool previousRunning=running,previousPaused=paused;
        var previousEvent=lastEventPosition;
        try
        {
            sim=new Simulation(expandedMap:false){ComputerEnabled=false};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();
            sim.Spawn(0,Kind.Base,new(6,6));
            var tank=sim.Spawn(0,Kind.Tank,new(8,8));
            var mate=sim.Spawn(0,Kind.Tank,new(9,8));
            var siege=sim.Spawn(0,Kind.Artillery,new(10,9));
            var enemy=sim.Spawn(1,Kind.Tank,new(15,8));
            sim.RefreshVision();
            running=true;paused=false;camera.Zoom=1;camera.Offset=Vector2.Zero;placing=null;
            // Edge scrolling is gated on window focus, and a capture or another window can take it.
            GetWindow().GrabFocus();
            lastLeftClickUnit=-1;lastLeftClickAt=0;rightButtonHeld=false;rightButtonDragged=false;
            selected.Clear();selected.Add(tank.Id);

            // A plain right click orders once, on release.
            var goal=new Vector2(11,9);
            var point=Project(goal);
            _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Right,Pressed=true});
            if(tank.Revision!=0)throw new Exception("Right press ordered before release");
            _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Right,Pressed=false});
            if(tank.Revision==0||tank.Goal.DistanceTo(goal)>1.6f)throw new Exception("Right click release did not order");

            // A right drag scrolls and must not order. The point is derived from the battlefield bounds
            // rather than hard-coded, because the audit also runs headless in the packaged verification
            // where the window is smaller and a fixed pixel position can fall outside the battlefield.
            int revisions=tank.Revision;camera.Offset=Vector2.Zero;
            var start=new Vector2(BattleRight*.45f,80+(BattleBottom-80)*.5f);
            if(start.X>=BattleRight||start.Y<80||start.Y>=BattleBottom)
                throw new Exception($"Control audit point {start} is outside the battlefield (right={BattleRight} bottom={BattleBottom})");
            _UnhandledInput(new InputEventMouseButton{Position=start,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseMotion{ButtonMask=MouseButtonMask.Right,Position=start+new Vector2(40,0),Relative=new Vector2(40,0)});
            _UnhandledInput(new InputEventMouseButton{Position=start+new Vector2(40,0),ButtonIndex=MouseButton.Right,Pressed=false});
            if(tank.Revision!=revisions)throw new Exception("Right drag issued an order");
            if(MathF.Abs(camera.Offset.X-40)>0.01f||MathF.Abs(camera.Offset.Y)>0.01f)throw new Exception("Right drag did not scroll the view");

            // A release consumed by the sidebar still clears the drag in _Input.
            RightButtonPressed(start);
            CameraInput(new InputEventMouseMotion{ButtonMask=MouseButtonMask.Right,Position=start+new Vector2(40,0),Relative=new Vector2(40,0)});
            _Input(new InputEventMouseButton{Position=new Vector2(BattleRight+10,400),ButtonIndex=MouseButton.Right,Pressed=false});
            var stoppedOffset=camera.Offset;
            CameraInput(new InputEventMouseMotion{Position=start,Relative=new Vector2(-30,10)});
            if(rightButtonHeld||panningBattle||camera.Offset!=stoppedOffset)throw new Exception("Sidebar release left camera dragging");
            // Missing releases must recover from the next motion's real button mask.
            RightButtonPressed(start);
            CameraInput(new InputEventMouseMotion{ButtonMask=MouseButtonMask.Right,Position=start+new Vector2(40,0),Relative=new Vector2(40,0)});
            stoppedOffset=camera.Offset;
            CameraInput(new InputEventMouseMotion{Position=start,Relative=new Vector2(-30,10)});
            if(rightButtonHeld||panningBattle||camera.Offset!=stoppedOffset)throw new Exception("Missing release left camera dragging");

            // A drag that returns inside the threshold still orders.
            camera.Offset=Vector2.Zero;revisions=tank.Revision;
            _UnhandledInput(new InputEventMouseButton{Position=start,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseMotion{ButtonMask=MouseButtonMask.Right,Position=start+new Vector2(2,0),Relative=new Vector2(2,0)});
            _UnhandledInput(new InputEventMouseButton{Position=start+new Vector2(2,0),ButtonIndex=MouseButton.Right,Pressed=false});
            if(tank.Revision==revisions)
                throw new Exception($"A sub-threshold drag cancelled the order (point={start} right={BattleRight} bottom={BattleBottom} held={rightButtonHeld} dragged={rightButtonDragged} offset={camera.Offset})");

            // Edge scrolling: only the battlefield edge moves the view, and never while suspended.
            camera.Offset=Vector2.Zero;
            EdgeScrollAt(new Vector2(2,400),.5f);
            if(camera.Offset.X<=0||MathF.Abs(camera.Offset.Y)>0.01f)throw new Exception($"Left edge did not scroll left: focused={GetWindow().HasFocus()} running={running} finished={sim.Finished} suspended={BattleSuspended} paused={paused} offset={camera.Offset} viewport={ScreenSize} battleRight={BattleRight} battleBottom={BattleBottom} minimap={MinimapPanel}");
            camera.Offset=Vector2.Zero;
            EdgeScrollAt(new Vector2(BattleRight-2,400),.5f);
            if(camera.Offset.X>=0)throw new Exception("Right edge did not scroll right");
            camera.Offset=Vector2.Zero;
            EdgeScrollAt(new Vector2(400,400),.5f);
            if(camera.Offset!=Vector2.Zero)throw new Exception("Interior pointer scrolled the view");
            camera.Offset=Vector2.Zero;
            EdgeScrollAt(new Vector2(2,400),.5f);
            float scrolled=camera.Offset.X;camera.Offset=Vector2.Zero;paused=true;
            EdgeScrollAt(new Vector2(2,400),.5f);
            if(camera.Offset!=Vector2.Zero)throw new Exception("Edge scrolling ignored suspension");
            paused=false;
            camera.Offset=Vector2.Zero;
            EdgeScrollAt(new Vector2(BattleRight+50,400),.5f);
            if(camera.Offset!=Vector2.Zero)throw new Exception("Edge scrolling acted outside the battlefield");
            if(scrolled<=0)throw new Exception("Edge scrolling produced no movement");

            // Space jumps to the last event.
            lastEventPosition=new Vector2(sim.Width-4,sim.Height-4);
            camera.Offset=Vector2.Zero;
            JumpToLastEvent();
            if(Project(lastEventPosition!.Value).DistanceTo(battleCenter)>.02f)throw new Exception("Space did not centre the last event");

            // Stop, guard and deploy differ where the engine can express the difference.
            selected.Clear();selected.Add(tank.Id);selected.Add(siege.Id);
            StopOrder();
            if(tank.Action!="hold"||!float.IsPositiveInfinity(tank.LockUntil))throw new Exception("Stop did not hold the unit");
            GuardOrder();
            if(tank.Action!="hold"||tank.LockUntil!=0)throw new Exception("Guard did not hold without locking");
            DeployOrder();
            if(siege.Action!="hold"||siege.Path.Count!=0)throw new Exception("Deploy did not stop the siege crawler");

            // Scatter moves a threatened unit a short distance and never crosses impassable ground.
            foreach(var unit in sim.Units.Where(u=>!u.Building))unit.Path.Clear();
            int scatterRevision=tank.Revision;
            ScatterOrder();
            if(tank.Revision==scatterRevision)throw new Exception("Scatter issued no order");
            if(tank.Goal.DistanceTo(tank.Position)>3.1f)throw new Exception("Scatter moved further than its search radius");
            if(!sim.Terrain(Simulation.Cell(tank.Goal)))throw new Exception("Scatter chose impassable ground");

            // The zero key stores and recalls the tenth group.
            selected.Clear();selected.Add(mate.Id);
            _UnhandledInput(new InputEventKey{Keycode=Key.Key0,Pressed=true,MetaPressed=true});
            if(!groups.TryGetValue(9,out var stored)||!stored.Contains(mate.Id))throw new Exception("Ctrl+0 did not store the tenth group");
            if(selectionFeedback!=Loc.F("Group {0} saved: {1}",10,1))throw new Exception("Group save has no battlefield feedback");
            selected.Clear();
            _UnhandledInput(new InputEventKey{Keycode=Key.Key0,Pressed=true});
            if(!selected.Contains(mate.Id))throw new Exception("0 did not recall the tenth group");

            // A double click selects every unit of that kind on screen.
            selected.Clear();
            var clickPoint=UnitScreen(tank);
            _UnhandledInput(new InputEventMouseButton{Position=clickPoint,ButtonIndex=MouseButton.Left,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=clickPoint,ButtonIndex=MouseButton.Left,Pressed=false});
            _UnhandledInput(new InputEventMouseButton{Position=clickPoint,ButtonIndex=MouseButton.Left,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=clickPoint,ButtonIndex=MouseButton.Left,Pressed=false});
            if(!selected.Contains(tank.Id)||!selected.Contains(mate.Id))throw new Exception("Double click did not select all tanks on screen");
            if(selectionFeedback!=Loc.F("Same type selected: {0}",selected.Count))throw new Exception("Same-type selection has no battlefield feedback");
            _UnhandledInput(new InputEventKey{Keycode=Key.Tab,Pressed=true});
            if(selectionFeedback!=Loc.F("Army selected: {0}",selected.Count))throw new Exception("Tab selection has no battlefield feedback");

            // Shift + right click queues behind the current order instead of replacing it, and a plain
            // right click drops the queued plan again.
            selected.Clear();selected.Add(tank.Id);tank.Orders.Clear();
            var firstLeg=Project(new Vector2(11,9));
            _UnhandledInput(new InputEventMouseButton{Position=firstLeg,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=firstLeg,ButtonIndex=MouseButton.Right,Pressed=false});
            var secondLeg=Project(new Vector2(13,9));
            _UnhandledInput(new InputEventMouseButton{Position=secondLeg,ButtonIndex=MouseButton.Right,Pressed=true,ShiftPressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=secondLeg,ButtonIndex=MouseButton.Right,Pressed=false,ShiftPressed=true});
            if(tank.Orders.Count!=1)throw new Exception("Shift + right click did not queue an order");
            if(tank.Goal.DistanceTo(new Vector2(11,9))>1.6f)throw new Exception("Shift + right click replaced the running order");
            _UnhandledInput(new InputEventMouseButton{Position=secondLeg,ButtonIndex=MouseButton.Right,Pressed=true});
            _UnhandledInput(new InputEventMouseButton{Position=secondLeg,ButtonIndex=MouseButton.Right,Pressed=false});
            if(tank.Orders.Count!=0)throw new Exception("A plain right click did not clear the queued plan");

            // The Pause key takes over explicit pause. Escape opens the suspending battle menu; that
            // path is asserted in AuditBattleMenu, which can wait for the deferred popup.
            _UnhandledInput(new InputEventKey{Keycode=Key.Pause,Pressed=true});
            if(!paused)throw new Exception("Pause key did not pause");
            TogglePause();
            if(paused)throw new Exception("Pause key did not resume");
            GD.Print("RA2_CONTROLS_OK: right-click release ordering, right-drag scrolling, edge scrolling, last-event jump, stop/guard/deploy/scatter, tenth control group, double-click kind select, shift-queued orders and Pause key");
        }
        finally
        {
            battleOptions.GetPopup().Hide();
            sim=previousSim;selected.Clear();foreach(int id in previousSelected)selected.Add(id);
            camera.Zoom=previousZoom;camera.Offset=previousOffset;running=previousRunning;paused=previousPaused;lastEventPosition=previousEvent;
            placing=null;dragging=false;panningBattle=false;rightButtonHeld=false;rightButtonDragged=false;
        }
    }
}
