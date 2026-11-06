// CombatPolishAudit.cs — 原生渲染分段捕获枪炮反馈，检查移动镜头不重排命中火花。
// 学习顺序：WeaponFeedback.cs → FactionTankAtlas.cs → 当前审计。
// 使用：--combat-polish-audit --capture-dir=<目录>；游戏线程、固定世界时间，不连接外部模型。
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private async Task AuditCombatPolish()
    {
        try
        {
            if(DisplayServer.GetName()=="headless")throw new Exception("Combat polish audit needs a native renderer");
            StartAirControlsFixture();SetProcess(false);pauseWhenUnfocused=false;paused=false;terrainComparisonCapture=true;reduceEnvironmentMotion=true;
            sim=new Simulation(0,Faction.Bastion,Faction.Veil){ComputerEnabled=false,ModernControls=true};
            sim.MutableUnits.Clear();sim.Rocks.Clear();sim.Water.Clear();Array.Clear(sim.Elevation);
            sim.Spawn(0,Kind.Base,new(8,8));sim.Spawn(1,Kind.Base,new(30,30));
            var shooter=sim.Spawn(0,Kind.Tank,new(16,20));var victim=sim.Spawn(1,Kind.Tank,new(20,20));
            victim.Cooldown=1000;sim.RefreshVision();selected.Clear();selected.Add(shooter.Id);
            // macOS starts this project fullscreen and finishes that transition after _Ready; a plain mode
            // assignment was overtaken by it and the crops were taken from a 3840x2160 frame. Wait for the
            // settled windowed mode, then require the frame size the crop coordinates assume.
            await WaitForWindowMode(Window.ModeEnum.Windowed);
            GetWindow().ContentScaleSize=new(1280,800);GetWindow().ContentScaleFactor=1;
            await SettleWindowSize(new(1280,800));
            camera.Zoom=2;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(19,20));
            string folder=ProjectSettings.GlobalizePath(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--capture-dir="))?["--capture-dir=".Length..]??"res://.build-cache/combat-polish");
            Directory.CreateDirectory(folder);
            async Task Frame(){UpdateEconomyUI();QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            foreach(var kind in new[]{Kind.Tank,Kind.Infantry,Kind.Rocket,Kind.Hornet,Kind.Sentinel})
            {
                sim.MutableUnits.Remove(shooter);sim.MutableUnits.Remove(victim);
                shooter=sim.Spawn(0,kind,new(16,20));victim=sim.Spawn(1,kind==Kind.Sentinel?Kind.Hornet:Kind.Tank,new(20,20));
                sim.RefreshVision();selected.Clear();selected.Add(shooter.Id);
                var shot=new Shot(shooter.Position,victim.Position,false,100,FromAir:kind==Kind.Hornet,ToAir:kind==Kind.Sentinel,SourceKind:kind,SourceFaction:Faction.Bastion);
                // Material dust and splashes (ImpactLinger) keep the shot past its flash; the last
                // sample is just beyond the shot's visual lifetime, where it must be gone.
                float expiry=VisualShotLifetime(shot)+.02f;
                foreach(float age in new[]{.02f,.06f,.12f,.20f,.28f,.36f,.42f,.56f,expiry})
                {
                    sim.Shots.Clear();if(age<=ShotLife)sim.Shots.Add(shot);sim.Time=100+age;shooter.LastVisualShotAt=100;
                    await Frame();using var image=GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(folder,$"{kind}-{(int)(age*1000)}.png"))!=Error.Ok)throw new Exception("Screenshot failed");
                    if(age==.28f&&!visualShots.Contains(shot))throw new Exception("Impact tail lost when simulation removes shot");
                    if(age==.56f&&!visualShots.Contains(shot))throw new Exception("Impact dust lost before its linger ends");
                    if(age==expiry&&visualShots.Contains(shot))throw new Exception("Expired impact tail retained");
                }
                if(ImpactSeed(shot)==ImpactSeed(shot with{From=shot.From+Vector2.Right}))throw new Exception("Same-target salvo has identical seed");
                GD.Print($"COMBAT_PHASES kind={kind} phases=9 material={ClassifyImpact(sim,shot)} seed={ImpactSeed(shot)}");
            }
            // Compare the same impact crop before and after an integer camera pan.
            // Terrain and shot age are frozen; changes here reveal screen-seeded particles.
            sim.MutableUnits.Remove(shooter);sim.MutableUnits.Remove(victim);
            shooter=sim.Spawn(0,Kind.Tank,new(16,20));victim=sim.Spawn(1,Kind.Tank,new(20,20));
            sim.RefreshVision();selected.Clear();
            var stableShot=new Shot(shooter.Position,victim.Position,false,100,SourceKind:Kind.Tank,SourceFaction:Faction.Bastion);
            sim.Shots.Clear();sim.Time=100.16f;
            for(int i=0;i<16;i++)sim.Shots.Add(stableShot with{From=stableShot.From+new Vector2(i*.125f,0)});
            await Frame();using(var salvo=GetViewport().GetTexture().GetImage())salvo.SavePng(Path.Combine(folder,"salvo-16.png"));
            if(sim.Shots.Select(ImpactSeed).Distinct().Count()!=16||impactIntensity>.126f)throw new Exception("Salvo variation/aggregate brightness regression");
            GD.Print("COMBAT_SALVO_OK sixteen launch seeds, bounded shared landing brightness");
            weaponFeedbackWorld=null;
            sim.Shots.Clear();sim.Shots.Add(stableShot);sim.Time=100.16f;
            await Frame();var impact=ShotImpact(stableShot);var crop=new Rect2I((Vector2I)impact-new Vector2I(48,40),new(96,80));
            using var before=GetViewport().GetTexture().GetImage();using var a=before.GetRegion(crop);
            camera.Offset+=new Vector2(48,0);await Frame();await Frame();
            using var after=GetViewport().GetTexture().GetImage();using var b=after.GetRegion(new Rect2I(crop.Position+new Vector2I(48,0),crop.Size));
            int changed=0;for(int y=0;y<a.GetHeight();y++)for(int x=0;x<a.GetWidth();x++)
            {
                var ca=a.GetPixel(x,y);var cb=b.GetPixel(x,y);
                if(MathF.Abs(ca.R-cb.R)+MathF.Abs(ca.G-cb.G)+MathF.Abs(ca.B-cb.B)>.06f)changed++;
            }
            a.SavePng(Path.Combine(folder,"impact-pan-before.png"));b.SavePng(Path.Combine(folder,"impact-pan-after.png"));
            GD.Print($"COMBAT_PAN changed={changed} pixels={crop.Size.X*crop.Size.Y}");
            if(changed>crop.Size.X*crop.Size.Y*.03f)throw new Exception("Impact changes shape when camera pans");
            GetWindow().ContentScaleSize=new(1600,900);
            await SettleWindowSize(new(1600,900));
            camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(19,20));await Frame();await Frame();
            using var resized=GetViewport().GetTexture().GetImage();
            var resizedAt=(Vector2I)ShotImpact(stableShot);using var c=resized.GetRegion(new Rect2I(resizedAt-new Vector2I(48,40),crop.Size));
            int resizeChanges=0;
            for(int y=0;y<a.GetHeight();y++)for(int x=0;x<a.GetWidth();x++)
            {
                var ca=a.GetPixel(x,y);var cc=c.GetPixel(x,y);
                if(MathF.Abs(ca.R-cc.R)+MathF.Abs(ca.G-cc.G)+MathF.Abs(ca.B-cc.B)>.06f)resizeChanges++;
            }
            c.SavePng(Path.Combine(folder,"impact-resized.png"));
            GD.Print($"COMBAT_RESIZE changed={resizeChanges} pixels={crop.Size.X*crop.Size.Y}");
            if(resizeChanges>crop.Size.X*crop.Size.Y*.03f)throw new Exception("Impact changes shape on window resize");
            if(TankRecoil(0)<=TankRecoil(.08f)||TankRecoil(.25f)!=0)throw new Exception("Tank recoil does not settle");
            GD.Print("COMBAT_POLISH_OK five weapon families, nine phases with material linger, retired-shot tails, stable camera-pan impact and recoil settle");QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
    // Requests a window size until the frame the audit reads back has exactly that size; captures are
    // compared by pixel offset, so any stretch between canvas and frame would invalidate the comparison.
    private async Task SettleWindowSize(Vector2I size)
    {
        for(int attempt=0;attempt<20;attempt++)
        {
            GetWindow().Size=size;
            await ToSignal(GetTree().CreateTimer(.25),SceneTreeTimer.SignalName.Timeout);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var frame=GetViewport().GetTexture().GetImage();
            if(GetWindow().Mode==Window.ModeEnum.Windowed&&frame.GetSize()==size)return;
        }
        throw new Exception($"Combat polish audit could not settle a {size} frame: window {GetWindow().Size}, mode {GetWindow().Mode}");
    }
}
