// ControlFeelCapture.cs — 原生窗口中测量插值前后单位逐帧位移抖动，并输出叠加情境光标的截图。
// 学习顺序：Scripts/Presentation/Rendering/UnitPoseCache.cs → Scripts/Presentation/Input/ContextCursor.cs → 当前诊断。
// 使用方式：--control-feel-capture [--capture-dir=.build-cache/control-feel]；需要原生渲染窗口，只写截图目录。
// 阅读入口：AuditControlFeel、MeasureMotion、CaptureCursor。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：原生手感测量与光标截图；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditControlFeel()
    {
        int exit=0;
        try
        {
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1440,900));
            StartMatch(modernControls:true);
            async Task Frame(){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            for(int i=0;i<8;i++)await Frame();
            var core=sim.Base(LocalOwner);
            var tanks=Enumerable.Range(0,4).Select(i=>sim.Spawn(LocalOwner,Kind.Tank,core.Position+new Vector2(3+i%2,2+i/2))).ToArray();
            var enemy=sim.Spawn(sim.Teams.Select((t,i)=>i).First(i=>i!=LocalOwner&&sim.AreHostile(LocalOwner,i)),Kind.Tank,core.Position+new Vector2(7,5));
            sim.RefreshVision();
            camera.Offset+=battleCenter-Project(core.Position+new Vector2(4,3));ClampBattleCamera();
            for(int i=0;i<4;i++)await Frame();

            // Revision 25 radar: dark map without a station, online once a powered station stands.
            if(MinimapAvailable)throw new Exception("A quick skirmish without a radar station showed the battlefield map");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-radar-offline");
            sim.Spawn(LocalOwner,Kind.Refinery,core.Position+new Vector2(-4,-3));
            for(int i=0;i<2;i++)sim.Spawn(LocalOwner,Kind.PowerPlant,core.Position+new Vector2(-6+i*2,4));
            var station=sim.Spawn(LocalOwner,Kind.Radar,core.Position+new Vector2(-1,-4));
            camera.Offset+=battleCenter-Project(core.Position+new Vector2(-1,-2));ClampBattleCamera();
            for(int i=0;i<4;i++)await Frame();
            if(!MinimapAvailable)throw new Exception("A powered radar station did not bring the map online");
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-radar-online");
            camera.Offset+=battleCenter-Project(core.Position+new Vector2(4,3));ClampBattleCamera();
            // Revision 26: an engineer, a tech site, the capture cursor and the captured site.
            for(int i=0;i<3;i++)await Frame();
            if(sim.TechSites.Count==0)throw new Exception("A quick skirmish placed no tech sites");
            var nearestSite=sim.TechSites.OrderBy(t=>t.Position.DistanceSquaredTo(core.Position)).First();
            for(int x=-3;x<=3;x++)for(int y=-3;y<=3;y++)sim.Explored[LocalOwner,Math.Clamp((int)nearestSite.Position.X+x,0,sim.Width-1),Math.Clamp((int)nearestSite.Position.Y+y,0,sim.Height-1)]=true;
            var engineerUnit=sim.Spawn(LocalOwner,Kind.Engineer,nearestSite.Position+new Vector2(-3,2));
            var helper=sim.Spawn(LocalOwner,Kind.Infantry,nearestSite.Position+new Vector2(-4,2.5f));
            sim.RefreshVision();
            camera.Offset+=battleCenter-Project(nearestSite.Position+new Vector2(-1,1));ClampBattleCamera();
            selected.Clear();selected.Add(engineerUnit.Id);
            for(int i=0;i<4;i++)await Frame();
            var sitePoint=TechSiteScreenRect(nearestSite).GetCenter();
            string siteCursor=ResolveBattleCursor(sitePoint);
            if(siteCursor!="capture")throw new Exception("Engineer over a tech site did not show the capture cursor: "+siteCursor);
            var siteImage=GetViewport().GetTexture().GetImage();siteImage.Convert(Image.Format.Rgba8);
            if(cursorArt.TryGetValue(siteCursor,out var capArt)){var icon=capArt.Texture.GetImage();icon.Convert(Image.Format.Rgba8);siteImage.BlendRect(icon,new Rect2I(Vector2I.Zero,icon.GetSize()),(Vector2I)(sitePoint-capArt.Hotspot));}
            SaveEffectShot(siteImage,"control-feel-engineer-target");
            IssueBattleOrder(SurfaceUnproject(sitePoint),new InputEventMouseButton{Position=sitePoint,ButtonIndex=MouseButton.Right},false);
            float sentAt=sim.Time;
            while(nearestSite.Owner!=LocalOwner&&sim.Time-sentAt<12)await Frame();
            if(nearestSite.Owner!=LocalOwner)throw new Exception("The engineer did not capture the tech site");
            for(int i=0;i<4;i++)await Frame();
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-engineer-captured");
            // Revision 27: a bonus crate beside the helper, then the helper rolls over it.
            if(sim.Rules.BonusCrates)
            {
                var crateSpot=helper.Position+new Vector2(2,0);
                var crate=new Crate(Simulation.CrateIdBase+999,CrateKind.Money,crateSpot);sim.Crates.Add(crate);
                for(int i=0;i<6;i++)await Frame();
                SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-crate");
                float creditsBefore=sim.Teams[LocalOwner].Credits;
                battle.Commands.Execute(new PlayerUnitOrder(LocalOwner,helper.Id,UnitAction.Move,-1,crateSpot,"Take crate"),out _);
                float crateSent=sim.Time;
                while(sim.Crates.Contains(crate)&&sim.Time-crateSent<8)await Frame();
                if(sim.Crates.Contains(crate)||sim.Teams[LocalOwner].Credits<creditsBefore+Simulation.CrateMoney)throw new Exception("The infantry did not take the crate");
                for(int i=0;i<12;i++)await Frame();
                SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-crate-taken");
            }
            // Revision 28: lay a wall line from the sidebar with one real drag.
            if(sim.Rules.Walls)
            {
                if(!sim.Units.Any(u=>u.Team==LocalOwner&&u.Kind==Kind.PowerPlant&&u.Ready))sim.Spawn(LocalOwner,Kind.PowerPlant,core.Position+new Vector2(-5,-5));
                sim.Teams[LocalOwner].Credits+=1000;
                bool previousSidebarBuild=buildReadyThenPlace;buildReadyThenPlace=true;
                if(!battle.Commands.Execute(new PrepareStructureCommand(LocalOwner,Kind.Wall),out var prepared))throw new Exception("Wall could not be prepared: "+prepared);
                float preparedAt=sim.Time;
                while(sim.Teams[LocalOwner].LaneRemaining[1]>0&&sim.Time-preparedAt<8)await Frame();
                Vector2? lineStart=null;
                for(int r=3;r<10&&lineStart==null;r++)for(int dy=-r;dy<=r&&lineStart==null;dy++)for(int dx=-r;dx<=r&&lineStart==null;dx++)
                {
                    var cell=(Vector2)Simulation.Cell(core.Position+new Vector2(dx,dy));
                    if(Enumerable.Range(0,5).All(i=>sim.BuildSiteRequirement(LocalOwner,Kind.Wall,cell+new Vector2(i,0))==""))lineStart=cell;
                }
                if(lineStart is not {} wallStart)throw new Exception("No room for a wall line beside the core");
                camera.Offset+=battleCenter-Project(wallStart+new Vector2(2,0));ClampBattleCamera();
                placing=Kind.Wall;
                for(int i=0;i<3;i++)await Frame();
                int wallsBefore=sim.Units.Count(u=>u.Kind==Kind.Wall);
                var from=GetViewport().GetFinalTransform()*SurfacePoint(wallStart);var to=GetViewport().GetFinalTransform()*SurfacePoint(wallStart+new Vector2(4,0));
                Input.WarpMouse(from);await Frame();
                Input.ParseInputEvent(new InputEventMouseButton{Position=from,GlobalPosition=from,ButtonIndex=MouseButton.Left,ButtonMask=MouseButtonMask.Left,Pressed=true});
                await Frame();
                Input.WarpMouse(to);
                Input.ParseInputEvent(new InputEventMouseMotion{Position=to,GlobalPosition=to,Relative=to-from,ButtonMask=MouseButtonMask.Left});
                for(int i=0;i<3;i++)await Frame();
                SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-wall-drag");
                Input.ParseInputEvent(new InputEventMouseButton{Position=to,GlobalPosition=to,ButtonIndex=MouseButton.Left,Pressed=false});
                float laidAt=sim.Time;while(sim.Time-laidAt<1.2f)await Frame();
                int laid=sim.Units.Count(u=>u.Kind==Kind.Wall)-wallsBefore;
                if(laid!=5)throw new Exception($"One drag laid {laid} wall segments instead of five: {lastEvent}");
                SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-wall");
                buildReadyThenPlace=previousSidebarBuild;
                camera.Offset+=battleCenter-Project(core.Position+new Vector2(4,3));ClampBattleCamera();
                for(int i=0;i<3;i++)await Frame();
            }
            camera.Offset+=battleCenter-Project(core.Position+new Vector2(4,3));ClampBattleCamera();
            // One real right click (press and release through the viewport, as the OS delivers them) must move
            // the selection: no second click, no waiting.
            async Task<string> RealRightClick(Unit unit,Vector2 goal)
            {
                selected.Clear();selected.Add(unit.Id);
                var start=unit.Position;var point=Project(goal);
                Input.WarpMouse(point);await Frame();
                Input.ParseInputEvent(new InputEventMouseButton{Position=point,GlobalPosition=point,ButtonIndex=MouseButton.Right,ButtonMask=MouseButtonMask.Right,Pressed=true});
                await Frame();
                // Ordinary hand jitter during the click must not turn it into a scroll.
                var jitter=point+new Vector2(5,3);
                Input.ParseInputEvent(new InputEventMouseMotion{Position=jitter,GlobalPosition=jitter,Relative=jitter-point,ButtonMask=MouseButtonMask.Right});
                await Frame();
                Input.ParseInputEvent(new InputEventMouseButton{Position=jitter,GlobalPosition=jitter,ButtonIndex=MouseButton.Right,Pressed=false});
                for(int i=0;i<15;i++)await Frame();
                return $"{unit.Kind} action={unit.Action} src={unit.Source} lock={unit.LockUntil} path={unit.Path.Count} next={(unit.Path.Count>0?unit.Path[0]:Vector2.Zero)} pos={unit.Position} moved={unit.Position.DistanceTo(start):F2} goal={unit.Goal} modern={sim.ModernControls} near="+string.Join(";",sim.Units.Where(u=>u!=unit&&u.Alive&&!u.Building&&u.Position.DistanceTo(unit.Position)<2.5f).Select(u=>$"{u.Kind}@{u.Position.X:F2},{u.Position.Y:F2}/{u.Action}/t{u.Target}/p{u.Path.Count}/team{u.Team}"));
            }
            var rifle=sim.Spawn(LocalOwner,Kind.Infantry,core.Position+new Vector2(-2,4));sim.RefreshVision();
            for(int i=0;i<3;i++)await Frame();
            string rifleResult=await RealRightClick(rifle,core.Position+new Vector2(-4,8));
            string tankResult=await RealRightClick(tanks[3],core.Position+new Vector2(7,8));
            GD.Print("CONTROL_FEEL_SINGLE_RIGHT_CLICK "+rifleResult+" | "+tankResult);
            if(rifleResult.Contains("moved=0.00")||tankResult.Contains("moved=0.00"))throw new Exception("One right click did not set the selection moving: "+rifleResult+" | "+tankResult);
            var trace=new System.Collections.Generic.List<string>();var tracked=tanks[3];
            for(int i=0;i<90;i++){await Frame();if(i%10==0)trace.Add($"{sim.Time:F1}:{tracked.Position.X:F2},{tracked.Position.Y:F2} p{tracked.Path.Count} next={(tracked.Path.Count>0?tracked.Path[0]:Vector2.Zero)}");}
            GD.Print("CONTROL_FEEL_TANK_TRACE "+string.Join(" ",trace)+" neighbours="+string.Join(";",sim.Units.Where(u=>u!=tracked&&u.Alive&&!u.Building&&u.Position.DistanceTo(tracked.Position)<2.5f).Select(u=>$"{u.Kind}@{u.Position.X:F1},{u.Position.Y:F1}/{u.Action}/p{u.Path.Count}")));
            // Motion: order the tanks across open ground and sample the drawn screen point of one tank every frame.
            async Task<(double Mean,double Deviation,int Frames,int Still)> MeasureMotion(bool smoothing)
            {
                unitPoses.Enabled=smoothing;
                var tank=tanks[0];
                battle.Orders.Issue(LocalOwner,new HashSet<int>{tank.Id},tank.Position+new Vector2(0,-9),-1,-1,false,false,false);
                for(int i=0;i<6;i++)await Frame();
                var steps=new List<double>();Vector2? previous=null;
                for(int i=0;i<90;i++)
                {
                    await Frame();
                    var point=UnitScreen(tank);
                    if(previous is {} last)steps.Add(point.DistanceTo(last));
                    previous=point;
                }
                double mean=steps.Average();
                double deviation=Math.Sqrt(steps.Sum(s=>(s-mean)*(s-mean))/steps.Count);
                return (mean,deviation,steps.Count,steps.Count(s=>s<.01));
            }
            var raw=await MeasureMotion(false);
            var smooth=await MeasureMotion(true);
            GD.Print($"CONTROL_FEEL_MOTION raw mean={raw.Mean:F3}px sd={raw.Deviation:F3}px still={raw.Still}/{raw.Frames} | smooth mean={smooth.Mean:F3}px sd={smooth.Deviation:F3}px still={smooth.Still}/{smooth.Frames} fps={Engine.GetFramesPerSecond()}");
            if(smooth.Mean>.05&&smooth.Deviation>=raw.Deviation)throw new Exception("Smoothing did not reduce frame-to-frame motion jitter");

            // Cursors: resolve each context at a real pointer position and composite the art into a capture.
            selected.Clear();selected.Add(tanks[1].Id);
            // The sections above run long enough for the enemy tank to die or drive off; bring a fresh one and hold it.
            var enemySpot=core.Position+new Vector2(7,5);
            if(!enemy.Alive||enemy.Position.DistanceTo(enemySpot)>1.5f)
            {
                enemy=sim.Spawn(enemy.Team,Kind.Tank,enemySpot);sim.Order(enemy,"hold",-1,enemySpot,"Capture hold",true);
                sim.RefreshVision();for(int i=0;i<3;i++)await Frame();
            }
            var ground=Project(core.Position+new Vector2(5,0));
            var shots=new List<(string Expected,Vector2 Point)>{("attack",UnitScreen(enemy)),("move",ground),("select",UnitScreen(tanks[2]))};
            foreach(var (expected,point) in shots)
            {
                await Frame();
                string cursor=ResolveBattleCursor(point);
                if(cursor!=expected)throw new Exception($"Cursor at {point} resolved {cursor}, expected {expected}; enemy alive={enemy.Alive} at {enemy.Position} visible={CanView(enemy)}");
                var image=GetViewport().GetTexture().GetImage();
                if(cursorArt.TryGetValue(cursor,out var art))
                {
                    image.Convert(Image.Format.Rgba8);var icon=art.Texture.GetImage();icon.Convert(Image.Format.Rgba8);
                    image.BlendRect(icon,new Rect2I(Vector2I.Zero,icon.GetSize()),(Vector2I)(point-art.Hotspot));
                }
                SaveEffectShot(image,"control-feel-cursor-"+cursor);
            }
            // Infantry animation and the rendered explosion, at a close view so the frames can be judged.
            if(infantryAnimations.Count==0)throw new Exception("No infantry animation atlas loaded");
            var squad=Enumerable.Range(0,4).Select(i=>sim.Spawn(LocalOwner,i%2==0?Kind.Infantry:Kind.Rocket,core.Position+new Vector2(-2+i,5))).ToArray();
            battle.Orders.Issue(LocalOwner,squad.Take(2).Select(u=>u.Id).ToHashSet(),core.Position+new Vector2(-6,9),-1,-1,false,false,false);
            foreach(var shooter in squad.Skip(2))shooter.LastVisualShotAt=sim.Time;
            camera.Zoom=2.2f;camera.Offset+=battleCenter-Project(core.Position+new Vector2(-1,6));
            for(int i=0;i<3;i++)await Frame();
            foreach(var shooter in squad.Skip(2))shooter.LastVisualShotAt=sim.Time;
            await Frame();
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-infantry");
            var victim=sim.Spawn(LocalOwner,Kind.Tank,core.Position+new Vector2(1,7));sim.RefreshVision();
            for(int i=0;i<2;i++)await Frame();
            sim.ApplyDamage(victim,100000,1);
            float blastAt=sim.Time;
            while(sim.Time-blastAt<.3f)await Frame();
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-explosion");
            // View distance: the player default (Normal) opens closer than the far view the audits use.
            viewDistance=1;ResetBattleCamera();camera.Offset+=battleCenter-Project(core.Position+new Vector2(4,3));ClampBattleCamera();
            selected.Clear();selected.Add(tanks[1].Id);
            for(int i=0;i<4;i++)await Frame();
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-view-normal");
            viewDistance=2;ResetBattleCamera();
            ToggleAudioSettings();for(int i=0;i<4;i++)await Frame();
            SaveEffectShot(GetViewport().GetTexture().GetImage(),"control-feel-settings");
            ToggleAudioSettings();
            // Voice samples for listening: one line per family and action, and every announcer event.
            var outputArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--capture-dir=",StringComparison.Ordinal));
            var directory=System.IO.Path.Combine(outputArg==null?ProjectSettings.GlobalizePath("res://.build-cache"):System.IO.Path.GetFullPath(outputArg["--capture-dir=".Length..]),"voices");
            System.IO.Directory.CreateDirectory(directory);
            foreach(var (cue,stream) in cues)
                if((cue.StartsWith("ack_",StringComparison.Ordinal)&&cue.EndsWith("_0",StringComparison.Ordinal)||cue.StartsWith("eva_",StringComparison.Ordinal))&&stream is AudioStreamWav wav)
                    wav.SaveToWav(System.IO.Path.Combine(directory,cue+".wav"));
            GD.Print("CONTROL_FEEL_VOICES "+directory);
            GD.Print("CONTROL_FEEL_OK: interpolated motion and context cursors in a native match");
        }
        catch(Exception error){GD.PrintErr("CONTROL_FEEL_FAILED "+error);exit=1;}
        GetTree().Quit(exit);
    }
}
