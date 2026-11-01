// InputFeelAudit.cs — 固定六类手感夹具、原生视口输入与反馈计时；不改变模拟规则。
// 学习顺序：MainInput.cs → BattleOrders.cs → CommandFeedback.cs → 当前审计。
// 使用：开发构建 --input-feel-audit；必须有原生渲染，截图和 JSONL 写入 --capture-dir。
// 所有世界和输入均由游戏线程持有；固定步指标与真实帧反馈分开，合成输入不代表硬件输入延迟。
using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    // Live Windows-input fixture: no injected events, real fixed-step processing.
    // Saving/model work stays disabled by the established manual-fixture policy.
    private async Task StartMovementControlsFixture()
    {
        StartAirControlsFixture();
        sim=new Simulation(0,Faction.Bastion,Faction.Veil){ComputerEnabled=false,ModernControls=true,SurfaceMovementRecovery=true};
        sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();sim.Ores.Clear();Array.Clear(sim.Elevation);
        sim.Spawn(0,Kind.Base,new(8,8));sim.Spawn(1,Kind.Base,new(50,50));
        for(int i=0;i<20;i++)sim.Spawn(0,Kind.Tank,new(16+i%5*2,18+i/5*2));
        for(int y=0;y<sim.Height;y++)if(y<18||y>21)sim.Rocks.Add(new(26,y));
        sim.RefreshVision();selected.Clear();leftClickOrders=false;running=true;paused=false;
        menu.Hide();sidebar.Show();GetWindow().Mode=Window.ModeEnum.Windowed;GetWindow().Size=new(1280,800);
        await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
        camera.Zoom=1.2f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(24,21));
        traceOfficeControls=true;officeInputTracePath=ProjectSettings.GlobalizePath("res://.build-cache/movement-polish/system-input.log");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(officeInputTracePath)!);
        lastEvent="Manual movement fixture: select tanks and right-click beyond the opening. Saving and AI disabled.";
        GetWindow().GrabFocus();GD.Print("MOVEMENT_CONTROLS_READY");
    }

    private async Task AuditInputFeel()
    {
        string folder=ProjectSettings.GlobalizePath(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--capture-dir="))?["--capture-dir=".Length..]??"res://.build-cache/input-feel");
        Directory.CreateDirectory(folder);
        var rows=new List<object>();
        void Record(object row){rows.Add(row);GD.Print("INPUT_FEEL "+JsonSerializer.Serialize(row));}
        void Check(bool condition,string name){if(!condition)throw new Exception("Input feel: "+name);}
        async Task Frame(){UpdateEconomyUI();QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
        // Submit embedder pixels, so Godot must apply the real stretch transform on
        // the return path; passing local coordinates would bypass the scale mapping.
        void Send(InputEvent input)
        {
            using(input)
            using(var embedded=input.XformedBy(GetViewport().GetFinalTransform()))
                GetViewport().PushInput(embedded,false);
        }
        void Click(Vector2 point,MouseButton button=MouseButton.Left,bool shift=false,bool ctrl=false)
        {
            Send(new InputEventMouseButton{Position=point,ButtonIndex=button,Pressed=true,ButtonMask=button==MouseButton.Left?MouseButtonMask.Left:MouseButtonMask.Right,ShiftPressed=shift,CtrlPressed=ctrl});
            Send(new InputEventMouseButton{Position=point,ButtonIndex=button,Pressed=false,ShiftPressed=shift,CtrlPressed=ctrl});
        }
        async Task Shot(string name){await Frame();using var image=GetViewport().GetTexture().GetImage();Check(image.SavePng(Path.Combine(folder,name+".png"))==Error.Ok,"save screenshot");}
        void Center(Vector2 world)
        {camera.Offset=Vector2.Zero;camera.Offset=new Vector2(BattleRight*.45f,BattleBottom*.46f)-Project(world);}
        Simulation Fixture()
        {
            sim=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ModernControls=true,ParticipantRulesRevision=32,SurfaceMovementRecovery=true};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();sim.Ores.Clear();Array.Clear(sim.Elevation);
            sim.Spawn(0,Kind.Base,new(3,3));sim.Spawn(1,Kind.Base,new(60,60));sim.Teams[0].Credits=20000;
            selected.Clear();selection.OfficeId=-1;dragging=false;CancelRightButtonGesture();lastLeftClickUnit=-1;
            commandFeedbackUntil=commandRejectionUntil=-1;camera.Zoom=1;Center(new(20,20));return sim;
        }
        Unit[] Army(int count)=>Enumerable.Range(0,count).Select(i=>sim.Spawn(0,Kind.Tank,new(16+i%5*2,18+i/5*2))).ToArray();
        void Select(IEnumerable<Unit> units){selected.Clear();foreach(var unit in units)selected.Add(unit.Id);}
        void Step(int ticks){for(int i=0;i<ticks;i++){unitPoses.CaptureBeforeTick(sim);sim.Tick(1f/30);unitPoses.BeginFrame(sim,1,1f/30);}}
        try
        {
            Check(DisplayServer.GetName()!="headless","native renderer required");
            StartAirControlsFixture();SetProcess(false);SetProcessInput(true);SetProcessUnhandledInput(true);
            pauseWhenUnfocused=false;paused=false;leftClickOrders=false;mutedAudio=true;terrainComparisonCapture=true;
            var window=GetWindow();window.Mode=Window.ModeEnum.Windowed;window.Size=new(1280,800);
            await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
            if(OS.GetCmdlineUserArgs().Contains("--input-feel-demo"))
            {
                Fixture();var demo=Army(10);Select(demo);sim.RefreshVision();
                for(int frame=0;frame<300;frame++)
                {
                    if(frame%100==0)Click(Project(frame==0?new(28,20):frame==100?new(16,26):new(24,14)),MouseButton.Right);
                    if(frame%2==0)Step(1);
                    await Frame();
                }
                GD.Print("INPUT_FEEL_DEMO_OK 300 rendered frames, deterministic scripted movement; movie timing is not a latency measurement");QuitWithAudio();return;
            }
            Record(new{type="environment",engine=Engine.GetVersionInfo()["string"].AsString(),renderer=RenderingServer.GetVideoAdapterName(),refreshHz=DisplayServer.ScreenGetRefreshRate(),dpi=DisplayServer.ScreenGetDpi(),note="viewport synthetic input; FramePostDraw is not physical display presentation; scales below are Godot content scales, not Windows desktop DPI"});

            // 1. Logical-pixel picking, stable overlap, forward/reverse box, dispatch repetition.
            var handleTimes=new List<double>();var frameTimes=new List<double>();
            foreach(bool full in new[]{false,true})foreach(float scale in new[]{1f,1.5f,2f})
            {
                window.Mode=full?Window.ModeEnum.Fullscreen:Window.ModeEnum.Windowed;
                // Grow the reference canvas with scale so the logical play area stays usable.
                window.ContentScaleSize=new((int)(1280*scale),(int)(800*scale));
                window.ContentScaleFactor=scale;
                if(!full)window.Size=new((int)(1280*scale),(int)(800*scale));
                await ToSignal(GetTree().CreateTimer(.3),SceneTreeTimer.SignalName.Timeout);
                Fixture();var soldier=sim.Spawn(0,Kind.Infantry,new(20,20));var buddy=sim.Spawn(0,Kind.Tank,new(24,20));
                sim.Spawn(0,Kind.Factory,new(20,20));sim.RefreshVision();camera.Zoom=.45f;Center(soldier.Position);await Frame();
                var point=UnitScreen(soldier)+PickCenterOffset(soldier)*camera.Zoom+new Vector2(12,0);
                Check(PickBattleUnit(sim.Units.Where(u=>u.Team==0),point)==soldier,"minimum target and troop priority");
                int received=0;
                for(int i=0;i<100;i++)
                {
                    selected.Clear();lastLeftClickUnit=-1;long began=Stopwatch.GetTimestamp();Click(point);
                    handleTimes.Add(Stopwatch.GetElapsedTime(began).TotalMilliseconds);
                    Check(selected.SetEquals(new[]{soldier.Id})&&!dragging,"one selection per press/release");received++;
                    await Frame();frameTimes.Add(Stopwatch.GetElapsedTime(began).TotalMilliseconds);
                }
                camera.Zoom=1;Center(soldier.Position);
                var bounds=UnitSelectionBounds(soldier).Merge(UnitSelectionBounds(buddy)).Grow(5);
                foreach(bool reverse in new[]{false,true})
                {
                    selected.Clear();var from=reverse?bounds.End:bounds.Position;var to=reverse?bounds.Position:bounds.End;
                    Send(new InputEventMouseButton{Position=from,ButtonIndex=MouseButton.Left,Pressed=true,ButtonMask=MouseButtonMask.Left});
                    Send(new InputEventMouseMotion{Position=to,Relative=to-from,ButtonMask=MouseButtonMask.Left});
                    Send(new InputEventMouseButton{Position=to,ButtonIndex=MouseButton.Left,Pressed=false});
                    Check(selected.SetEquals(new[]{soldier.Id,buddy.Id})&&!dragging,"box both directions excludes building");
                }
                Record(new{type="selection",full,contentScale=scale,physical=window.Size.ToString(),viewport=ScreenSize.ToString(),received,legacyZoomedRadius=22*.45,minimumRadius=14});
                await Shot($"selection-{(full?"full":"window")}-{scale.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            }
            window.Mode=Window.ModeEnum.Windowed;window.ContentScaleFactor=1;window.ContentScaleSize=new(1280,800);window.Size=new(1280,800);
            await ToSignal(GetTree().CreateTimer(.3),SceneTreeTimer.SignalName.Timeout);
            Fixture();var overlapA=sim.Spawn(0,Kind.Infantry,new(20,20));var overlapB=sim.Spawn(0,Kind.Infantry,new(20,20));sim.RefreshVision();
            var overlapPoint=UnitScreen(overlapA)+PickCenterOffset(overlapA);
            Check(PickBattleUnit(new[]{overlapA,overlapB},overlapPoint)==PickBattleUnit(new[]{overlapB,overlapA},overlapPoint),"overlap independent of enumeration");
            // Out-of-window presses and releases consumed by HUD cannot start or finish selection.
            Click(new(-5,100));Check(!dragging,"outside press ignored");
            Send(new InputEventMouseButton{Position=overlapPoint,ButtonIndex=MouseButton.Left,Pressed=true,ButtonMask=MouseButtonMask.Left});
            Send(new InputEventMouseButton{Position=new(BattleRight+10,100),ButtonIndex=MouseButton.Left,Pressed=false});
            Check(!dragging,"sidebar release clears selection gesture");
            dragging=true;rightButtonHeld=true;minimapDragging=true;lastLeftClickUnit=overlapA.Id;OnFocusLost();
            Check(!dragging&&!rightButtonHeld&&!minimapDragging&&lastLeftClickUnit==-1,"focus loss clears held gestures before deferred pause");
            Click(overlapPoint);Check(selected.SetEquals(new[]{overlapB.Id}),"return from focus does not double-select");
            handleTimes.Sort();frameTimes.Sort();
            Record(new{type="latency",samples=handleTimes.Count,dispatchP95Ms=handleTimes[(int)Math.Ceiling(handleTimes.Count*.95)-1],framePostDrawP95Ms=frameTimes[(int)Math.Ceiling(frameTimes.Count*.95)-1],frameMaxMs=frameTimes[^1],note="includes viewport dispatch plus UI update and redraw; no hardware/OS queue latency"});

            Fixture();var repeated=sim.Spawn(0,Kind.Tank,new(20,20));Select(new[]{repeated});sim.RefreshVision();
            int initialRevision=repeated.Revision;
            var commandTimes=new List<double>();var commandFrames=new List<double>();
            for(int i=0;i<100;i++)
            {
                long began=Stopwatch.GetTimestamp();Click(Project(new(24+i%2,22)),MouseButton.Right);
                commandTimes.Add(Stopwatch.GetElapsedTime(began).TotalMilliseconds);
                Check(commandFeedbackUntil>CommandFeedbackNow,"accepted command has immediate marker");
                await Frame();commandFrames.Add(Stopwatch.GetElapsedTime(began).TotalMilliseconds);
            }
            commandTimes.Sort();commandFrames.Sort();
            Check(repeated.Revision-initialRevision==100,"100 commands exactly once");
            Record(new{type="command-repetition",sent=100,accepted=repeated.Revision-initialRevision,dispatchP95Ms=commandTimes[94],framePostDrawP95Ms=commandFrames[94]});

            // 2. Ten tanks, three replacement orders, first turn/movement measured in fixed ticks.
            Fixture();var tanks=Army(10);Select(tanks);sim.RefreshVision();await Frame();
            var before=tanks.Select(u=>(u.Position,u.Facing)).ToArray();
            foreach(var goal in new[]{new Vector2(28,20),new Vector2(20,28),new Vector2(30,24)})Click(Project(goal),MouseButton.Right);
            Check(tanks.All(u=>u.Action=="move"&&u.Orders.Count==0),"replacement orders do not queue");
            int firstTurn=tanks.Where((u,i)=>u.Facing!=before[i].Facing).Any()?0:-1;
            int firstMove=tanks.Where((u,i)=>u.Position.DistanceTo(before[i].Position)>.001f).Any()?0:-1;
            for(int tick=1;tick<=90;tick++)
            {
                Step(1);
                if(firstTurn<0&&tanks.Where((u,i)=>u.Facing!=before[i].Facing).Any())firstTurn=tick;
                if(firstMove<0&&tanks.Where((u,i)=>u.Position.DistanceTo(before[i].Position)>.001f).Any())firstMove=tick;
            }
            Record(new{type="replacement",units=tanks.Length,orders=3,firstTurnTick=firstTurn,firstMoveTick=firstMove,stepHz=30,revision=sim.ParticipantRulesRevision,recovery=sim.SurfaceMovementRecovery});await Shot("replacement");

            // 3/4. Through one four-cell opening, then settle near a blocked destination.
            foreach(string scenario in new[]{"passage"})
            {
                Fixture();tanks=Army(20);Select(tanks);
                for(int y=0;y<sim.Height;y++)if(y<18||y>21)sim.Rocks.Add(new Vector2I(26,y));
                sim.RefreshVision();Click(Project(new(32,20)),MouseButton.Right);
                int acceptedAtIssue=tanks.Count(u=>u.Action=="move");
                int arrivedAt=-1;for(int tick=1;tick<=900;tick++){Step(1);if(tanks.All(u=>u.Position.X>27)){arrivedAt=tick;break;}}
                var settled=tanks.Select(u=>u.Position).ToArray();Step(150);
                Record(new{type=scenario,units=tanks.Length,acceptedAtIssue,refusal=commandRejection,crossed=tanks.Count(u=>u.Position.X>27),crossingTick=arrivedAt,movedDuringNextFiveSeconds=tanks.Where((u,i)=>u.Position.DistanceTo(settled[i])>.1f).Count(),positions=tanks.Select(u=>new{u.Id,x=u.Position.X,y=u.Position.Y,u.Action,path=u.Path.Count,gx=u.Goal.X,gy=u.Goal.Y}).ToArray(),note="short historical x>27 observation; movement-recovery-audit separately checks the wall cell and completed orders after 80 seconds"});
                await Shot(scenario);
            }
            Fixture();tanks=Army(10);Select(tanks);sim.Spawn(0,Kind.Factory,new(30,20));sim.RefreshVision();
            Click(Project(new(30,20)),MouseButton.Right);Step(600);var parked=tanks.Select(u=>u.Position).ToArray();Step(150);
            Record(new{type="blocked-arrival",units=10,movedInFiveSeconds=tanks.Where((u,i)=>u.Position.DistanceTo(parked[i])>.1f).Count()});await Shot("blocked-arrival");

            // 5. Focus fire, retreat, and an explicit partial-result case.
            Fixture();tanks=Army(10);Select(tanks);var enemy=sim.Spawn(1,Kind.Tank,new(25,20));sim.RefreshVision();
            Click(UnitScreen(enemy),MouseButton.Right);Check(tanks.All(u=>u.Target==enemy.Id),"focus-fire target");
            Click(Project(new(12,24)),MouseButton.Right);Check(tanks.All(u=>u.Action=="move"&&u.Target<0),"retreat replaces attack");
            var gun=sim.Spawn(0,Kind.Artillery,new(20,22));Select(new[]{tanks[0],gun});sim.RefreshVision();
            Click(Project(new(26,24)),MouseButton.Right,ctrl:true);
            Check(commandPartiallyAccepted&&gun.Action=="attack-ground"&&commandFeedbackUntil>CommandFeedbackNow&&commandRejectionUntil>CommandFeedbackNow,$"partial result partial={commandPartiallyAccepted} action={gun.Action} rejection={commandRejection} at={Project(new(26,24))}");
            Record(new{type="combat",focusFire=10,retreat=10,partialAccepted=1,partialRefused=1});await Shot("partial-command");
            var feedbackExpiry=commandFeedbackUntil;float simulationTime=sim.Time;paused=true;
            await ToSignal(GetTree().CreateTimer(1.6),SceneTreeTimer.SignalName.Timeout);
            Check(sim.Time==simulationTime&&CommandFeedbackNow>feedbackExpiry&&CommandFeedbackNow>commandRejectionUntil,"feedback expires while world paused");paused=false;

            // 6. Production cards, rally and mining; fixture metrics are not manual acceptance.
            Fixture();var factory=sim.Spawn(0,Kind.Factory,new(20,20));sim.Spawn(0,Kind.PowerPlant,new(15,15));sim.RefreshVision();
            Select(new[]{factory});UpdateEconomyUI();
            for(int i=0;i<5;i++)trainButtons[Kind.Tank].EmitSignal(Button.SignalName.Pressed);
            Check(factory.Queue.Count==5,"five production card callbacks accepted once");
            CancelFromCard(Kind.Tank);CancelFromCard(Kind.Tank);
            Check(factory.Queue.Count==4,"hold then cancel removes one queued unit");
            var rally=new Vector2(24,24);Check(battle.Commands.Execute(new RallyCommand(0,factory.Id,rally),out _),"rally accepted");
            var refinery=sim.Spawn(0,Kind.Refinery,new(14,20));var worker=sim.Spawn(0,Kind.Harvester,new(11,20));
            sim.Ores.Add(new Ore(900,new(10,20)));sim.RefreshVision();
            Check(battle.Commands.Execute(new MiningCommand(0,worker.Id,900),out _),"mining accepted");
            Step(600);
            Record(new{type="economy",queuedByCard=5,remainingAfterCancel=4,earned=sim.Teams[0].Earned,workerAction=worker.Action,rally=rally.ToString(),note="card signals plus command gateways; no hardware input claim"});await Shot("economy");
            // Existing audit covers capped voice acknowledgement and refuses external service calls.
            File.WriteAllLines(Path.Combine(folder,"metrics.jsonl"),rows.Select(row=>JsonSerializer.Serialize(row)));
            GD.Print("INPUT_FEEL_OK six scenario families, selection repetitions, partial results, focus boundaries and pause-independent feedback");QuitWithAudio();
        }
        catch(Exception error)
        {
            File.WriteAllLines(Path.Combine(folder,"metrics.jsonl"),rows.Select(row=>JsonSerializer.Serialize(row)));
            GD.PrintErr(error);QuitWithAudio(1);
        }
    }
}
