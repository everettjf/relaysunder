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
            StartMatch();
            async Task Frame(){QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            for(int i=0;i<8;i++)await Frame();
            var core=sim.Base(LocalOwner);
            var tanks=Enumerable.Range(0,4).Select(i=>sim.Spawn(LocalOwner,Kind.Tank,core.Position+new Vector2(3+i%2,2+i/2))).ToArray();
            var enemy=sim.Spawn(sim.Teams.Select((t,i)=>i).First(i=>i!=LocalOwner&&sim.AreHostile(LocalOwner,i)),Kind.Tank,core.Position+new Vector2(7,5));
            sim.RefreshVision();
            camera.Offset+=battleCenter-Project(core.Position+new Vector2(4,3));ClampBattleCamera();
            for(int i=0;i<4;i++)await Frame();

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
            var ground=Project(core.Position+new Vector2(5,0));
            var shots=new List<(string Expected,Vector2 Point)>{("attack",UnitScreen(enemy)),("move",ground),("select",UnitScreen(tanks[2]))};
            foreach(var (expected,point) in shots)
            {
                await Frame();
                string cursor=ResolveBattleCursor(point);
                if(cursor!=expected)throw new Exception($"Cursor at {point} resolved {cursor}, expected {expected}");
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
