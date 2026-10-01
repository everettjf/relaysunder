// NukeSpectacle.cs — 战术弹头的完整演出：发射烟柱、飞行烟迹、再入发光、白闪、震屏、冲击波、连环爆炸、蘑菇云、焦土与余火。
// 学习顺序：Scripts/Simulation/Warhead.cs（CastWarhead、DetonateWarhead）→ Scripts/Presentation/Battle/Powers/WarheadUI.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；UpdateNukeSpectacle 每帧比对世界中的弹头与爆炸，只读模拟状态，按模拟时间推进演出，不影响规则、存档或回放。
// 阅读入口：UpdateNukeSpectacle、DrawNukeGround、DrawNukeAir、DrawNukeFlash、NukeShake。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md、tools/render_nuke.py。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

// The rules resolve a warhead in one tick; the player should feel it for several seconds. Every phase here is keyed
// to simulation time (it pauses with the game and replays identically) and to the warhead's recorded launch and
// impact points, so it costs nothing in the rules and is the same for both sides wherever they can see it.
public partial class Main
{
    private sealed record NukeLaunch(Vector2 Silo,float At,int Team);
    private sealed record NukeImpact(Vector2 Center,float At);
    private readonly List<NukeLaunch> nukeLaunches=new();
    private readonly List<NukeImpact> nukeImpacts=new();
    private readonly HashSet<Shell> nukeLaunchesSeen=new();
    private readonly HashSet<Blast> nukeBlastsSeen=new();
    private Simulation? nukeWorld;
    private ExplosionFlipbook? mushroomFlipbook;
    private bool mushroomLoaded;
    private Vector2 nukeShake;
    private const float NukeShowSeconds=12,NukeLaunchSeconds=3,ScorchSeconds=60;

    /// <summary>Per frame: register new launches and detonations and update the screen shake.</summary>
    private void UpdateNukeSpectacle()
    {
        if(!mushroomLoaded)
        {
            mushroomLoaded=true;
            if(Array.IndexOf(OS.GetCmdlineUserArgs(),"--procedural-explosions")<0)
                mushroomFlipbook=ExplosionFlipbook.Load("res://Assets/Effects/","mushroom-v1");
        }
        nukeShake=Vector2.Zero;
        if(!running){nukeWorld=null;return;}
        if(nukeWorld!=sim)
        {
            // A new or loaded world: what already happened is history, not a show to replay.
            nukeWorld=sim;nukeLaunches.Clear();nukeImpacts.Clear();nukeLaunchesSeen.Clear();nukeBlastsSeen.Clear();
            nukeLaunchesSeen.UnionWith(sim.Shells.Where(s=>s.Warhead));nukeBlastsSeen.UnionWith(sim.Blasts.Where(b=>b.Nuclear));
        }
        foreach(var shell in sim.Shells)
            if(shell.Warhead&&nukeLaunchesSeen.Add(shell))
            {
                nukeLaunches.Add(new(shell.From,shell.Fired,shell.Team));
                if(replayUi.Session==null&&!IsParticipantSpectator)
                {
                    PlayCue("nuke_launch",CriticalAudioPriority);
                    if(sim.AreHostile(LocalOwner,shell.Team))Announce("nuclear_detected");else Announce("nuclear_launch");
                }
            }
        foreach(var blast in sim.Blasts)
            if(blast.Nuclear&&nukeBlastsSeen.Add(blast))
            {
                nukeImpacts.Add(new(blast.Center,blast.At));
                foreach(var voice in voices.Where(v=>v.Playing&&voicePriorities.GetValueOrDefault(v)<CriticalAudioPriority))voice.Stop();
                PlayCue("nuke_blast",CriticalAudioPriority);
            }
        nukeLaunches.RemoveAll(l=>sim.Time-l.At>NukeLaunchSeconds+1);
        nukeImpacts.RemoveAll(i=>sim.Time-i.At>ScorchSeconds);
        // Shake falls off with distance from the view centre and with time; it is drawing only.
        foreach(var impact in nukeImpacts)
        {
            float age=sim.Time-impact.At;if(age<0||age>1.8f)continue;
            float near=Mathf.Clamp(1-Project(impact.Center).DistanceTo(battleCenter)/(BattleRight*1.2f),0,1);
            float strength=14*near*(1-age/1.8f)*(1-age/1.8f);
            nukeShake+=new Vector2(MathF.Sin(age*61+impact.Center.X),MathF.Cos(age*53+impact.Center.Y))*strength;
        }
        if(reduceEnvironmentMotion)nukeShake*=.25f;
    }
    private Vector2 NukeShake=>nukeShake;

    private static float NukeHash(Vector2 center,int index,int salt)
    {
        uint h=(uint)(center.X*73856093)^(uint)(center.Y*19349663)^(uint)(index*83492791)^(uint)(salt*2654435761);
        h^=h>>13;h*=0x5bd1e995;h^=h>>15;return (h&0xffff)/65535f;
    }

    /// <summary>Under the units: scorched earth, the cooling glow and the dust skirt's ground ring.</summary>
    private void DrawNukeGround()
    {
        foreach(var impact in nukeImpacts)
        {
            float age=sim.Time-impact.At;if(age<0)continue;
            EffectBasis(impact.Center,out var center,out var ex,out var ey);
            float scorch=Mathf.Clamp(1-(age-ScorchSeconds*.6f)/(ScorchSeconds*.4f),0,1);
            DrawColoredPolygon(EffectArt.Loop(center,ex,ey,Simulation.NukeRadius*.82f,48),new Color(.07f,.06f,.05f,.62f*scorch*Mathf.Clamp(age/.3f,0,1)));
            DrawColoredPolygon(EffectArt.Loop(center,ex,ey,Simulation.NukeRadius*.45f,40),new Color(.03f,.025f,.02f,.55f*scorch*Mathf.Clamp(age/.3f,0,1)));
            float glow=Mathf.Clamp(1-age/6f,0,1);
            if(glow>0)
            {
                DrawColoredPolygon(EffectArt.Loop(center,ex,ey,Simulation.NukeRadius*(.55f+.25f*glow),40),new Color(1,.42f,.1f,.32f*glow));
                DrawColoredPolygon(EffectArt.Loop(center,ex,ey,Simulation.NukeRadius*.25f,32),new Color(1,.8f,.45f,.5f*glow*glow));
            }
        }
    }

    /// <summary>Above the units: launch plume, flight trail and re-entry glow, shock waves, secondary blasts and the cloud.</summary>
    private void DrawNukeAir()
    {
        if(!running)return;
        foreach(var launch in nukeLaunches)
        {
            float age=sim.Time-launch.At;if(age<0||age>NukeLaunchSeconds+1)continue;
            if(launch.Team!=LocalOwner&&!ViewerVisible(launch.Silo))continue;
            var pad=SurfacePoint(launch.Silo);float tile=21*1.41f;
            float fade=Mathf.Clamp(1-age/(NukeLaunchSeconds+1),0,1);
            // Ignition flare, then a column of exhaust smoke climbing and spreading above the silo.
            if(age<.6f)DrawCircle(pad+new Vector2(0,-30),tile*(1.4f+age*3)*(1-age/.6f)+6,new Color(1,.85f,.55f,.85f*(1-age/.6f)));
            // Ground billow spreading from the silo doors, then the column rising after the missile.
            for(int puff=0;puff<10;puff++)
            {
                float angle=puff*Mathf.Tau/10,life=age;
                var at=pad+new Vector2(MathF.Cos(angle)*(14+life*34),MathF.Sin(angle)*(7+life*17)-8);
                DrawCircle(at,12+life*12,new Color(.66f,.64f,.6f,.38f*fade*Mathf.Clamp(1-life/3.8f,0,1)));
            }
            for(int puff=0;puff<14;puff++)
            {
                float start=puff*.09f;if(age<start)continue;
                float life=age-start,rise=life*90+puff*18;
                var at=pad+new Vector2((NukeHash(launch.Silo,puff,1)-.5f)*26*life,-34-rise);
                float radius=12+life*22+puff*2.5f;
                DrawCircle(at,radius,new Color(.7f,.68f,.65f,.46f*fade*Mathf.Clamp(1-life/3.6f,0,1)));
                if(life<.5f)DrawCircle(at,radius*.45f,new Color(1,.7f,.35f,.5f*(1-life/.5f)));
            }
        }
        // The missile in flight: a larger body, a fading smoke trail and a glowing nose on the way down.
        foreach(var missile in sim.Shells.Where(s=>s.Warhead&&s.Fired<=sim.Time&&s.Impact>sim.Time))
        {
            float progress=Mathf.Clamp((sim.Time-missile.Fired)/Mathf.Max(.001f,missile.Impact-missile.Fired),0,1);
            for(int i=24;i>=1;i--)
            {
                float back=progress-i*.012f;if(back<0)continue;
                var at=CruiseProjectilePoint(missile,back);
                float a=(1-i/24f)*.45f;
                DrawCircle(at+new Vector2(0,-i*.6f),3+i*.55f,new Color(.75f,.74f,.72f,a));
            }
            var p=CruiseProjectilePoint(missile,progress);
            var direction=(CruiseProjectilePoint(missile,Mathf.Min(1,progress+.01f))-CruiseProjectilePoint(missile,Mathf.Max(0,progress-.01f))).Normalized();
            var side=new Vector2(-direction.Y,direction.X);
            DrawColoredPolygon(new[]{p+direction*14,p+side*4-direction*6,p-direction*12+side*6,p-direction*10,p-direction*12-side*6,p-side*4-direction*6},new Color("d9dde0"));
            DrawLine(p-direction*10,p-direction*28,new Color(1,.62f,.2f,.75f),6,true);
            if(progress>.65f)
            {
                float heat=(progress-.65f)/.35f;
                DrawCircle(p+direction*10,5+heat*7,new Color(1,.45f+.3f*(1-heat),.2f,.35f+.4f*heat));
            }
        }
        foreach(var impact in nukeImpacts)
        {
            float age=sim.Time-impact.At;if(age<0||age>NukeShowSeconds)continue;
            if(!ViewerVisible(impact.Center)&&!ViewerExplored(impact.Center))continue;
            EffectBasis(impact.Center,out var center,out var ex,out var ey);
            // Two shock fronts: a white-hot pressure ring and a slower dust ring, out to twice the blast radius.
            if(age<1.6f)
            {
                float t=age/1.6f;
                DrawPolyline(EffectArt.Loop(center,ex,ey,Simulation.NukeRadius*(.2f+2.1f*MathF.Sqrt(t)),56),new Color(1,.95f,.82f,.9f*(1-t)),6*(1-t)+1.5f,true);
                DrawPolyline(EffectArt.Loop(center,ex,ey,Simulation.NukeRadius*(.15f+1.5f*t),56),new Color(.55f,.45f,.34f,.55f*(1-t)),14*(1-t)+2,true);
            }
            // Secondary blasts across the radius as the blast reaches fuel, ammunition and structures.
            if(explosionFlipbook!=null)
                for(int i=0;i<14;i++)
                {
                    float delay=.15f+NukeHash(impact.Center,i,2)*1.4f,local=age-delay;
                    if(local<0||local>=explosionFlipbook.Duration)continue;
                    float angle=NukeHash(impact.Center,i,3)*Mathf.Tau,distance=Simulation.NukeRadius*(.25f+.7f*NukeHash(impact.Center,i,4));
                    var at=SurfacePoint(impact.Center+Vector2.FromAngle(angle)*distance);
                    float side=60+50*NukeHash(impact.Center,i,5);
                    DrawExplosionFrame(explosionFlipbook,at,local,side);
                }
            // The cloud itself, sized so its cap spans most of the blast diameter.
            if(mushroomFlipbook!=null&&age<mushroomFlipbook.Duration)
            {
                float halfWidth=(ex.Length()+ey.Length())*.5f*Simulation.NukeRadius;
                DrawExplosionFrame(mushroomFlipbook,center,age,halfWidth*4.2f);
            }
            else if(mushroomFlipbook==null&&age<1.2f)
            {
                float flash=1-age/1.2f;
                DrawCircle(center-new Vector2(0,30),Simulation.NukeRadius*20*(.35f+age),new Color(1,.72f,.3f,.45f*flash));
            }
        }
    }

    private void DrawExplosionFrame(ExplosionFlipbook book,Vector2 ground,float age,float side)
    {
        int frame=Math.Clamp((int)(age/book.Duration*book.Frames),0,book.Frames-1);
        DrawTextureRectRegion(book.Texture,new Rect2(ground-book.GroundPivot*side,Vector2.One*side),
            new Rect2(new Vector2(frame%book.Columns,frame/book.Columns)*book.FramePixels,Vector2.One*book.FramePixels));
    }

    /// <summary>Screen space, after the world: the white flash of the detonation, scaled by how close it is to the view.</summary>
    private void DrawNukeFlash()
    {
        if(!running)return;
        float alpha=0;
        foreach(var impact in nukeImpacts)
        {
            float age=sim.Time-impact.At;if(age<0||age>.9f)continue;
            float near=Mathf.Clamp(1.2f-Project(impact.Center).DistanceTo(battleCenter)/BattleRight,0,1);
            alpha=MathF.Max(alpha,near*(age<.08f?.9f:.9f*MathF.Pow(1-(age-.08f)/.82f,2)));
        }
        if(alpha>0)DrawRect(new Rect2(Vector2.Zero,new Vector2(BattleRight,BattleBottom)),new Color(1,.97f,.9f,alpha));
    }
}
