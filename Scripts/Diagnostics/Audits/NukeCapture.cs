// NukeCapture.cs — 原生窗口中发射一枚战术弹头并在发射、飞行与爆炸各阶段截图，检查核爆演出。
// 学习顺序：Scripts/Presentation/Battle/Powers/NukeSpectacle.cs → 当前诊断。
// 使用方式：--nuke-capture [--capture-dir=.build-cache/nuke] [--trailer-frames]；需要原生渲染窗口，只写截图目录。
// 阅读入口：AuditNukeCapture。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：核爆演出的原生截图；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditNukeCapture()
    {
        int exit=0;
        try
        {
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1440,900));
            StartMatch(modernControls:true);
            sim.ComputerEnabled=false;
            bool recordTrailer=OS.GetCmdlineUserArgs().Contains("--trailer-frames");
            bool launchedTrailer=false;
            int videoFrame=0;
            async Task Frames(int count=1)
            {
                for(int i=0;i<count;i++)
                {
                    QueueRedraw();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    if(!recordTrailer||!launchedTrailer||++videoFrame%3!=0)continue;
                    using var image=GetViewport().GetTexture().GetImage();
                    image.Resize(1920,1080);
                    var output=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--capture-dir=",StringComparison.Ordinal));
                    var directory=output==null?ProjectSettings.GlobalizePath("res://.build-cache/nuke"):System.IO.Path.GetFullPath(output["--capture-dir=".Length..]);
                    System.IO.Directory.CreateDirectory(directory);
                    if(image.SaveJpg(System.IO.Path.Combine(directory,$"nuke-video-{videoFrame/3:0000}.jpg"),.82f)!=Error.Ok)
                        throw new Exception("Could not save trailer frame");
                }
            }
            async Task Until(float time){while(sim.Time<time)await Frames();}
            var home=sim.Base(LocalOwner).Position;
            var enemy=Enumerable.Range(0,sim.Teams.Length).First(i=>i!=LocalOwner&&sim.AreHostile(LocalOwner,i));
            for(int i=0;i<4;i++)sim.Spawn(LocalOwner,Kind.PowerPlant,home+new Vector2(-6+i*2,-5));
            var silo=sim.Spawn(LocalOwner,Kind.MissileSilo,home+new Vector2(-4,3));
            var target=home+new Vector2(13,9);
            for(int i=0;i<10;i++){var u=sim.Spawn(enemy,i%3==0?Kind.Infantry:Kind.Tank,target+new Vector2(-3+i%5*1.6f,-2+i/5*2.4f));u.Cooldown=1000;}
            var depot=sim.Spawn(enemy,Kind.Barracks,target+new Vector2(3,2));
            // A scout overhead gives the silo the visible target the launch rules require.
            sim.Spawn(LocalOwner,Kind.Wisp,target+new Vector2(-4f,0));
            sim.RefreshVision();
            await Frames(4);
            if(mushroomFlipbook==null||explosionFlipbook==null&&Array.IndexOf(OS.GetCmdlineUserArgs(),"--procedural-explosions")<0)
                await Frames(2);
            if(mushroomFlipbook==null)throw new Exception("Mushroom cloud art did not load; import Assets/Effects/mushroom-v1.png");
            sim.Teams[LocalOwner].NukeCharge=Simulation.NukeChargeSeconds;
            await Frames(2);
            camera.Zoom=1.0f;camera.Offset+=battleCenter-Project(home+new Vector2(1,2));ClampBattleCamera();await Frames(2);
            if(!battle.Commands.Execute(new PowerCommand(LocalOwner,BattlePower.Warhead,target),out var message))throw new Exception("Warhead launch rejected: "+message);
            launchedTrailer=true;
            float launched=sim.Time;
            await Until(launched+.6f);SaveEffectShot(GetViewport().GetTexture().GetImage(),"nuke-1-launch");
            camera.Offset+=battleCenter-Project(home.Lerp(target,.6f));ClampBattleCamera();
            await Until(launched+5.5f);SaveEffectShot(GetViewport().GetTexture().GetImage(),"nuke-2-flight");
            camera.Offset+=battleCenter-Project(target+new Vector2(-2,-2));ClampBattleCamera();
            float impact=launched+Simulation.NukeFlightSeconds;
            await Until(impact+.02f);SaveEffectShot(GetViewport().GetTexture().GetImage(),"nuke-3-flash");
            await Until(impact+.6f);SaveEffectShot(GetViewport().GetTexture().GetImage(),"nuke-4-fireball");
            await Until(impact+1.5f);SaveEffectShot(GetViewport().GetTexture().GetImage(),"nuke-5-rising");
            await Until(impact+3.0f);SaveEffectShot(GetViewport().GetTexture().GetImage(),"nuke-6-cloud");
            await Until(impact+5.0f);SaveEffectShot(GetViewport().GetTexture().GetImage(),"nuke-7-aftermath");
            int survivors=sim.Units.Count(u=>u.Team==enemy&&u.Alive&&u.Position.DistanceTo(target)<5);
            GD.Print($"NUKE_CAPTURE_OK blasts={nukeImpacts.Count} survivorsNearTarget={survivors} depotHp={depot.Hp:F0}");
        }
        catch(Exception error){GD.PrintErr("NUKE_CAPTURE_FAILED "+error);exit=1;}
        GetTree().Quit(exit);
    }
}
