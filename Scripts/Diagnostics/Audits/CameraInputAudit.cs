// CameraInputAudit.cs — 验证镜头变换后命令落点、触控板操作与建筑点击。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditCameraOrders、AuditTrackpadCamera、AuditBuildingPicking。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：验证镜头变换后命令落点、触控板操作与建筑点击；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditCameraOrders()
    {
        AuditTrackpadCamera();
        AuditBuildingPicking();
        paused=false;selected.Clear();
        var troop=sim.Units.First(u=>u.Team==0&&!u.Building&&u.Alive);
        camera.Zoom=2;
        camera.Offset=Vector2.Zero;
        camera.Offset=new Vector2(440,350)-UnitScreen(troop);
        var point=UnitScreen(troop);
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true});
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=false});
        if(selected.Count!=1||!selected.Contains(troop.Id))throw new Exception("Zoomed input did not select troop");
        _UnhandledInput(new InputEventKey{Keycode=Key.Key1,Pressed=true,MetaPressed=true});
        selected.Clear();
        _UnhandledInput(new InputEventKey{Keycode=Key.Key1,Pressed=true});
        if(selected.Count!=1||!selected.Contains(troop.Id))throw new Exception("Mac Cmd group save/recall failed");
        if(selectionFeedbackWorld!=sim||selectionFeedback!=Loc.F("Group {0} selected: {1}",1,1)||selectionFeedbackUntil<=Time.GetTicksMsec())
            throw new Exception("Group recall has no immediate battlefield feedback");
        var storedMembers=selected.ToArray();var groupOffset=camera.Offset;var groupZoom=camera.Zoom;
        lastRecalledGroup=-1;
        UseControlGroup(0,false,1000);UseControlGroup(0,false,1500);
        if(camera.Offset!=groupOffset)throw new Exception("Slow group recall moved the camera");
        UseControlGroup(0,false,1700);
        var groupCenter=Vector2.Zero;foreach(int id in storedMembers)groupCenter+=sim.Get(id)!.Position;groupCenter/=storedMembers.Length;
        if(Project(groupCenter).DistanceTo(battleCenter)>.1f||camera.Zoom!=groupZoom)throw new Exception("Double group recall did not center without changing zoom");
        camera.Offset=groupOffset;lastRecalledGroup=-1;
        GD.Print("CONTROL_GROUP_FOCUS_OK timed recall, centered camera and preserved zoom");
        groups.Remove(1);
        if(Selection.Pick(new[]{troop},point+new Vector2(35,0),UnitScreen,camera.Zoom)!=troop)
            throw new Exception("Zoomed selection radius does not match visible size");
        var site=(from x in Enumerable.Range(0,sim.Width)
                  from y in Enumerable.Range(0,sim.Height)
                  let tile=new Vector2I(x,y)
                  where sim.CanBuild(0,Kind.PowerPlant,tile)==""
                  select tile).First();
        camera.Offset=Vector2.Zero;
        camera.Offset=new Vector2(480,400)-Project(site);
        point=Project(site);placing=Kind.PowerPlant;
        int count=sim.Units.Count;
        var invalidPoint=point;sim.Rocks.Add(site);
        EconomyInput(new InputEventMouseButton{Position=invalidPoint,ButtonIndex=MouseButton.Left,Pressed=true});
        if(placing!=Kind.PowerPlant||sim.Units.Count!=count||commandRejection.Length==0||
            commandRejectionPosition!=invalidPoint||commandRejection!=Loc.T(lastEvent))
            throw new Exception("Rejected construction did not explain the failed click beside the cursor");
        sim.Rocks.Remove(site);
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true});
        if(placing!=null||sim.Units.Count!=count+1||sim.Units[^1].Kind!=Kind.PowerPlant||sim.Units[^1].Position.DistanceTo(site)>.01f)
            throw new Exception("Zoomed build input placed wrong tile");
        camera.Zoom=1;camera.Offset=Vector2.Zero;selected.Clear();
        _Input(new InputEventKey{Keycode=Key.Equal,Pressed=true});
        if(camera.Zoom<=1)throw new Exception("Keyboard zoom did not reach camera");
        var previousOffset=camera.Offset;
        _Input(new InputEventKey{Keycode=Key.Right,Pressed=true});
        if(camera.Offset.X>=previousOffset.X)throw new Exception("Keyboard pan failed");
        _Input(new InputEventKey{Keycode=Key.Home,Pressed=true});
        if(camera.Zoom!=DefaultBattleZoom||Project(sim.Base(0).Position+new Vector2(3,0)).DistanceTo(battleCenter)>.02f)throw new Exception("Keyboard reset did not restore the opening view on the home core");
        placing=Kind.PowerPlant;selected.Add(troop.Id);
        int revision=troop.Revision,unitCount=sim.Units.Count;
        var mapTarget=new Vector2(14,10);
        point=minimapOrigin+mapTarget*minimapCell;
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true});
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=false});
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Right,Pressed=true});
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Right,Pressed=false});
        if(Project(mapTarget).DistanceTo(battleCenter)>.01f||troop.Revision!=revision||sim.Units.Count!=unitCount||placing!=Kind.PowerPlant||!selected.Contains(troop.Id)||dragging)
            throw new Exception("Minimap navigation leaked an order, placement or selection input");
        placing=null;selected.Clear();camera.Offset=Vector2.Zero;
        // Sidebar GUI consumes a left release; an interrupted selection rectangle must end
        // before the next click. A lost release is recovered from the next motion mask.
        selected.Add(troop.Id);
        point=UnitScreen(troop);
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true});
        _Input(new InputEventMouseButton{Position=new Vector2(BattleRight+10,BattleBottom*.5f),ButtonIndex=MouseButton.Left,Pressed=false});
        if(dragging||!selected.SetEquals(new[]{troop.Id}))throw new Exception("Sidebar release left selection drag active or changed selection");
        _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true});
        _Input(new InputEventMouseMotion{Position=point+new Vector2(20,0),ButtonMask=0});
        if(dragging)throw new Exception("Missing left release left selection drag active");
        GD.Print("SELECTION_DRAG_RECOVERY_OK: sidebar release and lost release clear the rectangle without selecting");
        selected.Clear();
        GD.Print("CAMERA_INPUT_OK: zoomed troop selection, scaled hit radius and actual power-plant placement");
    }

    private void AuditTrackpadCamera()
    {
        var oldOffset=camera.Offset;float oldZoom=camera.Zoom;
        try
        {
            var point=new Vector2(440,350);camera.Zoom=1;camera.Offset=Vector2.Zero;
            var anchor=CameraInverse(point);var delta=new Vector2(1.5f,-.75f);
            _UnhandledInput(new InputEventMagnifyGesture{Position=point,Factor=1.4f});
            if(Math.Abs(camera.Zoom-1.4f)>.001||CameraPoint(anchor).DistanceTo(point)>.01f)
                throw new Exception("Trackpad pinch lost its cursor anchor");
            var offset=camera.Offset;
            _UnhandledInput(new InputEventPanGesture{Position=point,Delta=delta});
            if(camera.Offset.DistanceTo(offset-delta*35)>.01f)throw new Exception("Trackpad pan failed");
            offset=camera.Offset;float zoom=camera.Zoom;
            foreach(var excluded in new[]{new Vector2(BattleRight+20,300),new Vector2(300,-1),minimapOrigin+new Vector2(10,10),new Vector2(300,BattleBottom+10)})
            {
                _UnhandledInput(new InputEventPanGesture{Position=excluded,Delta=delta});
                _UnhandledInput(new InputEventMagnifyGesture{Position=excluded,Factor=1.2f});
            }
            if(camera.Offset!=offset||camera.Zoom!=zoom)throw new Exception("Trackpad gesture over HUD moved the battlefield");
            _UnhandledInput(new InputEventMagnifyGesture{Position=point,Factor=float.NaN});
            if(camera.Zoom!=zoom||camera.Offset!=offset)throw new Exception("Invalid pinch corrupted camera");
            GD.Print("TRACKPAD_CAMERA_OK: pan, anchored pinch, HUD/minimap isolation and invalid-factor guard");
        }
        finally{camera.Offset=oldOffset;camera.Zoom=oldZoom;}
    }

    private void AuditBuildingPicking()
    {
        var previous=sim;var previousZoom=camera.Zoom;var previousOffset=camera.Offset;
        try
        {
            sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.MutableUnits.Clear();paused=false;placing=null;
            var factory=sim.Spawn(0,Kind.Factory,new(8,10));
            var enemy=sim.Spawn(1,Kind.Factory,new(12,8));
            var tank=sim.Spawn(0,Kind.Tank,new(10,9));sim.RefreshVision();
            foreach(float zoom in new[]{.75f,1f,2.5f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;
                camera.Offset=new Vector2(450,400)-UnitScreen(factory);
                var roof=UnitScreen(factory)+new Vector2(0,-50)*zoom;
                _UnhandledInput(new InputEventMouseButton{Position=roof,ButtonIndex=MouseButton.Left,Pressed=true});
                _UnhandledInput(new InputEventMouseButton{Position=roof,ButtonIndex=MouseButton.Left,Pressed=false});
                if(selected.Count!=1||!selected.Contains(factory.Id))throw new Exception("Factory roof click failed at zoom "+zoom);
                if(BattleHit(factory,UnitScreen(factory)+new Vector2(-53,-79)*zoom))throw new Exception("Transparent sprite corner consumed click");
                selected.Clear();selected.Add(tank.Id);
                var targetRoof=UnitScreen(enemy)+new Vector2(0,-50)*zoom;
                _UnhandledInput(new InputEventMouseButton{Position=targetRoof,ButtonIndex=MouseButton.Right,Pressed=true});
                _UnhandledInput(new InputEventMouseButton{Position=targetRoof,ButtonIndex=MouseButton.Right,Pressed=false});
                if(tank.Target!=enemy.Id)throw new Exception("Right-click factory roof did not target enemy at zoom "+zoom);
            }
            GD.Print("BUILDING_PICK_OK: roof selection, transparent corner rejection and enemy roof attack at three zoom levels");
            sim.MutableUnits.Clear();sim.Rocks.Clear();
            var rear=sim.Spawn(0,Kind.Factory,new(8,9));var front=sim.Spawn(0,Kind.Factory,new(8,10));
            foreach(float zoom in new[]{.75f,1f,2.5f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=new Vector2(450,400)-UnitScreen(front);
                var point=(from x in Enumerable.Range(-50,101) from y in Enumerable.Range(-75,76)
                    let p=UnitScreen(front)+new Vector2(x,y)*zoom where BattleHit(front,p)&&BattleHit(rear,p) select p).First();
                void Click(bool alternate)
                {
                    _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true,AltPressed=alternate});
                    _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=false,AltPressed=alternate});
                }
                selected.Clear();Click(false);
                if(!selected.SetEquals(new[]{front.Id}))throw new Exception("Ordinary overlapping building pick changed");
                Click(true);if(!selected.SetEquals(new[]{rear.Id}))throw new Exception("Option-click did not reach rear building");
                Click(true);if(!selected.SetEquals(new[]{front.Id}))throw new Exception("Option-click did not wrap to front building");
                rear.Hp=0;Click(true);if(!selected.SetEquals(new[]{front.Id}))throw new Exception("Option-click included destroyed building");rear.Hp=rear.MaxHp;
            }
            GD.Print("BUILDING_CYCLE_OK actual Alt/Option input reaches rear, wraps and excludes destroyed buildings at three zooms");
            sim.MutableUnits.Clear();sim.Rocks.Clear();
            var yard=sim.Spawn(0,Kind.Shipyard,new(10,10));
            foreach(var direction in new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right})
            {
                sim.Water.Clear();sim.Water.Add(new Vector2I(10,10)+direction);sim.RefreshVision();
                foreach(float zoom in new[]{.75f,1f,2.5f})
                {
                    camera.Zoom=zoom;camera.Offset=Vector2.Zero;
                    camera.Offset=new Vector2(450,400)-UnitScreen(yard);
                    Vector2 Screen(float x,float y,float z=0)=>UnitScreen(yard)+ShipyardPoint(direction,x,y,z)*zoom;
                    foreach(var solid in new[]{Screen(-8,-6,24),Screen(-16,29,4),Screen(16,29,4),Screen(0,14,32)})
                    {
                        selected.Clear();
                        _UnhandledInput(new InputEventMouseButton{Position=solid,ButtonIndex=MouseButton.Left,Pressed=true});
                        _UnhandledInput(new InputEventMouseButton{Position=solid,ButtonIndex=MouseButton.Left,Pressed=false});
                        if(!selected.Contains(yard.Id))throw new Exception($"Shipyard solid click failed: {direction} / {zoom} / {solid}");
                    }
                    // Farther down the channel, the raised gantry pillar projects over the water.
                    // This point is visibly clear in all four orientations.
                    if(BattleHit(yard,Screen(0,20)))throw new Exception($"Shipyard open channel consumed water click: {direction} / {zoom}");
                    if(BattleHit(yard,UnitScreen(yard)+new Vector2(-54,-63)*zoom))throw new Exception("Shipyard empty bounds corner consumed click");
                }
            }
            GD.Print("SHIPYARD_PICK_OK: roof, two piers and gantry selected through input; channel and empty corner rejected at four orientations and three zooms");
        }
        finally{sim=previous;camera.Zoom=previousZoom;camera.Offset=previousOffset;selected.Clear();}
    }
    // Native-window audit through Godot's input dispatch, with a visible hull-only
    // rectangle that excludes the ground anchor. Does not touch the player's save.
    private async System.Threading.Tasks.Task AuditTankControls()
    {
        try
        {
            ProductionRallyTests.Run((ok,name)=>{if(!ok)throw new Exception(name);GD.Print("PASS "+name);});
            StartAirControlsFixture();SetProcess(false);SetProcessInput(true);SetProcessUnhandledInput(true);pauseWhenUnfocused=false;paused=false;
            GetWindow().Mode=Window.ModeEnum.Windowed;GetWindow().Size=new(1280,800);
            await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
            sim=new Simulation(expandedMap:false,playerFaction:Faction.Bastion){ComputerEnabled=false};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();
            sim.Spawn(0,Kind.Base,new(1,1));sim.Spawn(1,Kind.Base,new(22,18));
            var tank=sim.Spawn(0,Kind.Tank,new(8,8));
            var enemy=sim.Spawn(1,Kind.Tank,new(8,8));
            sim.Spawn(0,Kind.Factory,new(8,9));sim.RefreshVision();
            async System.Threading.Tasks.Task Mouse(Vector2 point,bool pressed)
            {
                GetViewport().PushInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=pressed,ButtonMask=pressed?MouseButtonMask.Left:0},true);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            foreach(float zoom in new[]{.75f,1.5f,3f})foreach(int direction in new[]{0,2,4,6})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=new Vector2(480,360)-UnitScreen(tank);
                tank.Facing=Vector2.FromAngle(direction*Mathf.Tau/8);enemy.Facing=tank.Facing;
                var bounds=UnitSelectionBounds(tank);Vector2? visible=null;
                for(float y=bounds.Position.Y;y<bounds.End.Y&&visible==null;y+=zoom)
                    for(float x=bounds.Position.X;x<bounds.End.X;x+=zoom)
                    {
                        var p=new Vector2(x,y);
                        if(p.DistanceTo(UnitScreen(tank))>24*zoom&&FactionTankHit(tank,p)){visible=p;break;}
                    }
                if(visible==null)throw new Exception("Tank fixture has no visible body outside old click radius");
                selected.Clear();lastLeftClickUnit=-1;
                // Keep synthetic press/release within one dispatch turn: real mouse motion
                // between frames correctly cancels a drag whose physical button is not held.
                GetViewport().PushInput(new InputEventMouseButton{Position=visible.Value,ButtonIndex=MouseButton.Left,Pressed=true,ButtonMask=MouseButtonMask.Left},true);
                await Mouse(visible.Value,false);
                if(!selected.SetEquals(new[]{tank.Id}))throw new Exception($"Visible tank click failed zoom={zoom} direction={direction} selected={string.Join(",",selected)} expected={tank.Id} paused={paused} running={running} size={ScreenSize} point={visible.Value} hover={GetViewport().GuiGetHoveredControl()?.GetPath()} input={IsProcessingUnhandledInput()} hit={PickBattleUnit(sim.Units.Where(u=>u.Team==LocalOwner),visible.Value)?.Id} dragging={dragging}");
                selected.Clear();var from=visible.Value-new Vector2(5,5);var to=visible.Value+new Vector2(5,5);
                if(new Rect2(from,to-from).HasPoint(UnitScreen(tank)))throw new Exception("Tank drag fixture includes ground pivot");
                GetViewport().PushInput(new InputEventMouseButton{Position=from,ButtonIndex=MouseButton.Left,Pressed=true,ButtonMask=MouseButtonMask.Left},true);
                GetViewport().PushInput(new InputEventMouseMotion{Position=to,Relative=to-from,ButtonMask=MouseButtonMask.Left},true);
                await Mouse(to,false);
                if(!selected.SetEquals(new[]{tank.Id})||dragging)throw new Exception($"Visible tank drag failed zoom={zoom} direction={direction}");
            }
            sim.MutableUnits.Remove(enemy);
            sim.Units.First(u=>u.Kind==Kind.Factory).Position=new(12,12);
            var buddy=sim.Spawn(0,Kind.Tank,new(10,8));buddy.Facing=Vector2.Right;
            camera.Zoom=1.5f;camera.Offset=Vector2.Zero;camera.Offset=new Vector2(480,360)-UnitScreen(tank);
            var group=UnitSelectionBounds(tank).Merge(UnitSelectionBounds(buddy)).Grow(5);
            selected.Clear();
            GetViewport().PushInput(new InputEventMouseButton{Position=group.End,ButtonIndex=MouseButton.Left,Pressed=true,ButtonMask=MouseButtonMask.Left},true);
            GetViewport().PushInput(new InputEventMouseMotion{Position=group.Position,Relative=-group.Size,ButtonMask=MouseButtonMask.Left},true);
            await Mouse(group.Position,false);
            if(!selected.SetEquals(new[]{tank.Id,buddy.Id})||selectionFeedback!=Loc.F("Units selected: {0}",2))throw new Exception("Reverse group drag did not select both tanks");
            UpdateEconomyUI();QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            string folder=ProjectSettings.GlobalizePath("res://.build-cache/tank-controls");System.IO.Directory.CreateDirectory(folder);
            image.SavePng(System.IO.Path.Combine(folder,"tank-selection.png"));
            GD.Print("TANK_CONTROLS_OK: native input dispatch, hull click and box selection at three zooms/four directions and reverse group drag; enemy and building excluded");
            QuitWithAudio();
        }
        catch(Exception error)
        {
            GD.PrintErr(error);using var capture=GetViewport().GetTexture().GetImage();
            capture.SavePng(ProjectSettings.GlobalizePath("res://.build-cache/tank-controls-failure.png"));GetTree().Quit(1);
        }
    }

    // Native viewport input and screenshots exercise the six usability improvements together.
    private async System.Threading.Tasks.Task AuditBattleUsability()
    {
        try
        {
            StartAirControlsFixture();SetProcess(false);SetProcessInput(true);SetProcessUnhandledInput(true);pauseWhenUnfocused=false;paused=false;
            GetWindow().Mode=Window.ModeEnum.Windowed;GetWindow().Size=new(1280,800);
            await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
            sim=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=23};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();sim.Teams[0].Credits=10000;
            sim.Spawn(0,Kind.Base,new(3,3));sim.Spawn(1,Kind.Base,new(40,40));
            var a=sim.Spawn(0,Kind.Tank,new(8,8));var b=sim.Spawn(0,Kind.Tank,new(11,8));
            var factory=sim.Spawn(0,Kind.Factory,new(11,11));factory.Queue.Add(new Production(Kind.Tank));
            sim.RefreshVision();camera.Zoom=1.5f;camera.Offset=Vector2.Zero;camera.Offset=new Vector2(430,320)-UnitScreen(a);
            string folder=ProjectSettings.GlobalizePath("res://.build-cache/usability");System.IO.Directory.CreateDirectory(folder);
            void Check(bool ok,string label){if(!ok)throw new Exception(label);GD.Print("PASS USABILITY "+label);}
            // A stray GUI focus owner (or an OS focus-loss pause) would take keys meant for the battle; the audit
            // checks the game's handling of each key, so it starts every press from a clean focus state.
            void KeyPress(Key key,bool ctrl=false){GetViewport().GuiReleaseFocus();GetViewport().PushInput(new InputEventKey{Keycode=key,Pressed=true,CtrlPressed=ctrl},true);}
            void Click(Vector2 point)=>GetViewport().PushInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true,ButtonMask=MouseButtonMask.Left},true);
            void Release(Vector2 point)=>GetViewport().PushInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=false},true);
            async System.Threading.Tasks.Task Capture(string name)
            {
                UpdateEconomyUI();QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();image.SavePng(System.IO.Path.Combine(folder,name+".png"));
            }
            var box=UnitSelectionBounds(a).Merge(UnitSelectionBounds(b)).Grow(6);
            Click(box.Position);GetViewport().PushInput(new InputEventMouseMotion{Position=box.End,Relative=box.Size,ButtonMask=MouseButtonMask.Left},true);
            // Freeze this preview explicitly; physical OS pointer motion must not cancel the screenshot fixture.
            dragging=true;dragStart=box.Position;mouse=box.End;await Capture("box-preview");
            dragging=true;dragStart=box.Position;Release(box.End);
            Check(selected.SetEquals(new[]{a.Id,b.Id}),"box selection excludes producer");
            KeyPress(Key.Key0,true);selected.Clear();KeyPress(Key.Key0);
            Check(selected.Count==2&&selectionFeedback.Contains("0"),"group zero stores and recalls with correct label");
            KeyPress(Key.Key0);Check(!dragging,"double group recall focuses");
            BeginGroundTarget(false);KeyPress(Key.Escape);Check(groundTarget==GroundTarget.None,"Escape cancels move target");
            BeginGroundTarget(true);var destination=SurfacePoint(new Vector2(15,8));Click(destination);Release(destination);
            Check(a.Action=="advance"&&b.Action=="advance"&&a.Goal!=b.Goal,"attack-move uses distinct destinations");
            await Capture("orders");
            KeyPress(Key.G);Check(a.Guarding&&b.Guarding,"guard hotkey anchors both units");await Capture("guard");
            KeyPress(Key.S);Check(!a.Guarding&&a.Action=="hold","stop clears guard");
            TrackLastEvent();sim.Time+=.2f;sim.ApplyDamage(b,5,1);TrackLastEvent();KeyPress(Key.Space);
            Check(lastEventPosition==b.Position,"Space tracks damage before destruction");
            selected.Clear();selected.Add(factory.Id);SelectCatalog(CatalogSection.Vehicles);UpdateEconomyUI();
            float credits=sim.Teams[0].Credits;cancelQueueButton.EmitSignal(Button.SignalName.Pressed);
            Check(factory.Queue.Count==0&&sim.Teams[0].Credits>credits,"queue button refunds last paid production");
            placing=Kind.PowerPlant;mouse=SurfacePoint(new Vector2(15,11));
            Check(sim.CanBuild(0,Kind.PowerPlant,new(15,11))==""&&PlacementNarrowsPassage(new(15,11)),"valid placement warns about nearby production exit");
            await Capture("passage-warning");KeyPress(Key.Escape);
            salvageControlButton.EmitSignal(Button.SignalName.Pressed);Check(factory.Alive,"first salvage click does not sell");
            KeyPress(Key.Escape);
            string escapeState=$"pending={pendingSalvage} paused={paused} menu={battleOptions.GetPopup().Visible} mode={buildingCursorMode} placing={placing} focus={GetViewport().GuiGetFocusOwner()?.Name}";
            salvageControlButton.EmitSignal(Button.SignalName.Pressed);Check(factory.Alive,"Escape cancels salvage confirmation ("+escapeState+")");
            await Capture("confirm-salvage");
            salvageControlButton.EmitSignal(Button.SignalName.Pressed);Check(!factory.Alive,"second salvage click confirms");
            placing=Kind.PowerPlant;mouse=SurfacePoint(new Vector2(6,4));await Capture("placement");
            KeyPress(Key.Escape);Check(placing==null,"Escape cancels construction");
            Check(moveControlButton.TooltipText.Length>10&&guardControlButton.TooltipText.Length>10,"command semantics exposed in tooltips");
            var originalLanguage=Loc.Language;
            Loc.SetLanguage(Loc.IsChinese?GameLanguage.English:GameLanguage.SimplifiedChinese,ui);UpdateEconomyUI();
            Check(moveControlButton.TooltipText==Loc.T("Move: travel to the destination; do not stop to chase enemies.")&&
                cancelQueueButton.TooltipText==Loc.T("Cancel the last paid unit at the displayed producer. Full refund."),"live language switch refreshes command and refund tooltips");
            Loc.SetLanguage(originalLanguage,ui);UpdateEconomyUI();
            GD.Print("USABILITY_AUDIT_OK");QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);GetTree().Quit(1);}
    }

}
