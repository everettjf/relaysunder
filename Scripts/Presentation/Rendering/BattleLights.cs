// BattleLights.cs — 战场动态光照：爆炸、坍塌、重炮与能量武器在高画质下照亮周围的地面与单位；单位图集带法线贴图。
// 学习顺序：Scripts/Presentation/Rendering/GraphicsQuality.cs → Scripts/Presentation/Rendering/DirectionalAtlas.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；SetupBattleLights 建立点光源池，UpdateBattleLights 在每次 _Draw 设好投影原点后按模拟事件摆放光源，
//           Lit(texture) 在绘制单位图集时换成带法线的贴图。只改表现：仅“高”画质（或 --battle-lights）启用，标准画质与命令行审计默认关闭；
//           不进入模拟、拾取、存档或回放。法线图集由 tools/render_faction_tanks.py --normals 生成。
// 阅读入口：SetupBattleLights、UpdateBattleLights、Lit、BattleLightsActive。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md、Assets/Factions/TANK_ATLAS_PIPELINE.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;

// Every sprite carries the light it was rendered with, so nothing on the battlefield reacted to anything else: an
// explosion beside a tank left the tank exactly as it was. A small pool of 2D point lights now follows the
// simulation's own events (losses, blasts, warheads, heavy guns, energy weapons). Flat surfaces (ground, structures)
// simply brighten; unit atlases that ship a camera-space normal atlas are shaded by the direction of the light.
// The lights are a pure function of simulation time and the recorded events: pausing freezes them and a replay
// reproduces them. They use their own light-mask bit, so the interface is never lit.
public partial class Main
{
    private const int BattleLightCount=10,BattleLightMask=2;
    // Ceilings for one light, in energy and in logical pixels of radius at zoom 1; warheads are exempt from neither.
    private const float MaxLightEnergy=1.7f,MaxLightRadius=420f;
    private readonly PointLight2D[] battleLights=new PointLight2D[BattleLightCount];
    private readonly Dictionary<Texture2D,Texture2D?> litTextures=new();
    private bool battleLightsReady,battleLightsForced,battleLightsProbe;
    private readonly record struct LightRequest(Vector2 Screen,Color Color,float Radius,float Energy);
    private readonly List<LightRequest> lightRequests=new(32);

    private void SetupBattleLights()
    {
        battleLightsProbe=Array.IndexOf(OS.GetCmdlineUserArgs(),"--battle-lights-probe")>=0;
        battleLightsForced=battleLightsProbe||Array.IndexOf(OS.GetCmdlineUserArgs(),"--battle-lights")>=0;
        // A soft radial falloff: full at the centre, zero at the edge of the texture.
        var falloff=new Gradient{Colors=new[]{Colors.White,new Color(1,1,1,.55f),new Color(1,1,1,.16f),new Color(1,1,1,0)},Offsets=new[]{0f,.25f,.6f,1f}};
        var texture=new GradientTexture2D{Gradient=falloff,Width=256,Height=256,Fill=GradientTexture2D.FillEnum.Radial,
            FillFrom=new Vector2(.5f,.5f),FillTo=new Vector2(1f,.5f)};
        for(int i=0;i<BattleLightCount;i++)
        {
            var light=new PointLight2D{Name="BattleLight"+i,Texture=texture,Visible=false,Enabled=true,ShadowEnabled=false,
                BlendMode=Light2D.BlendModeEnum.Add,RangeItemCullMask=BattleLightMask,Height=46};
            AddChild(light);battleLights[i]=light;
        }
        // The battlefield drawing answers to the battle lights as well as the default mask; controls keep the default.
        LightMask|=BattleLightMask;
        battleLightsReady=true;
    }

    /// <summary>High quality (or --battle-lights) during a battle; --no-battle-lights turns it off.</summary>
    private bool BattleLightsActive=>battleLightsReady&&(running||replayUi.Session!=null)&&!menu.Visible&&
        (battleLightsForced||graphicsQuality==GraphicsQualityLevel.High&&Array.IndexOf(OS.GetCmdlineUserArgs(),"--no-battle-lights")<0);

    /// <summary>The texture to draw a unit atlas with: a CanvasTexture carrying the atlas's normal map while the
    /// lights are active and the atlas ships one (`<layer>-normal-atlas-v1.png` beside it), otherwise the atlas itself.
    /// Picking and catalog code keep using the original texture.</summary>
    private Texture2D Lit(Texture2D atlas)
    {
        if(!BattleLightsActive)return atlas;
        if(!litTextures.TryGetValue(atlas,out var lit))
        {
            string path=atlas.ResourcePath;
            string normalPath=path.EndsWith("-atlas-v1.png",StringComparison.Ordinal)?path[..^"-atlas-v1.png".Length]+"-normal-atlas-v1.png":"";
            lit=normalPath.Length>0&&ResourceLoader.Exists(normalPath)
                ?new CanvasTexture{DiffuseTexture=atlas,NormalTexture=GD.Load<Texture2D>(normalPath)}:null;
            litTextures[atlas]=lit;
        }
        return lit??atlas;
    }

    private void DisposeBattleLights()
    {
        foreach(var lit in litTextures.Values)lit?.Dispose();
        litTextures.Clear();
    }

    private void RequestLight(Vector2 world,bool airborne,Color color,float radiusCells,float energy)
    {
        if(energy<=.02f)return;
        var screen=CameraPoint(airborne?Project(world)+new Vector2(0,-25):SurfacePoint(world))+BattleShake;
        float radius=radiusCells*22*camera.Zoom;
        if(screen.X<-radius||screen.Y<-radius||screen.X>BattleRight+radius||screen.Y>BattleBottom+radius)return;
        // Lights that would overlap are merged into one that is only a little stronger: a cluster of losses reads
        // as one large fire, and ten stacked lights can no longer bleach the screen.
        for(int i=0;i<lightRequests.Count;i++)
        {
            var other=lightRequests[i];
            if(other.Screen.DistanceTo(screen)>Math.Max(other.Radius,radius)*.7f)continue;
            float strong=Math.Max(other.Energy,energy),weak=Math.Min(other.Energy,energy);
            lightRequests[i]=new(other.Energy>=energy?other.Screen:screen,other.Energy>=energy?other.Color:color,
                Math.Min(Math.Max(other.Radius,radius)*1.08f,MaxLightRadius*camera.Zoom),Math.Min(strong+weak*.18f,MaxLightEnergy));
            return;
        }
        lightRequests.Add(new(screen,color,radius,Math.Min(energy,MaxLightEnergy)));
    }

    /// <summary>Called from _Draw once the projection origin is set, game thread: gathers this frame's lights from the simulation's events,
    /// keeps the strongest ones and parks the rest of the pool.</summary>
    private void UpdateBattleLights()
    {
        if(!battleLightsReady)return;
        lightRequests.Clear();
        if(BattleLightsActive)
        {
            float time=sim.Time;
            var fire=new Color(1f,.62f,.28f);var hot=new Color(1f,.86f,.6f);var energy=new Color(.5f,.85f,1f);
            foreach(var loss in sim.Destructions)
            {
                float age=time-loss.At;
                if(age<0||age>.9f||loss.Kind==Kind.Wall||!ViewerWitnessed(loss))continue;
                bool infantry=Content.IsInfantry(loss.Kind);
                float fade=1-age/.9f;
                RequestLight(loss.Position,Content.Get(loss.Kind).Layer==CombatLayer.Air,fire,loss.Building?10:infantry?3f:6.5f,(loss.Building?2.0f:infantry?.7f:1.5f)*fade*fade);
            }
            foreach(var blast in sim.Blasts)
            {
                float age=time-blast.At;float life=blast.Nuclear?3.2f:.8f;
                if(age<0||age>life||!blast.Nuclear&&!ViewerVisible(blast.Center))continue;
                float fade=1-age/life;
                RequestLight(blast.Center,false,blast.Nuclear?hot:fire,blast.Nuclear?Simulation.NukeRadius*2.6f:blast.Radius*2.6f,(blast.Nuclear?2.1f:1.8f)*fade*fade);
            }
            foreach(var shot in sim.Shots)
            {
                float age=time-shot.At;
                if(age<0||age>.12f||shot.Heal||!ViewerVisible(shot.From))continue;
                bool beam=shot.Photon||shot.PhotonLink||shot.SourceKind==Kind.PrismTank;
                bool heavy=shot.SourceKind is Kind.Tank or Kind.Artillery or Kind.Turret or Kind.Tidebreaker or Kind.Atlas or Kind.Base;
                if(!beam&&!heavy)continue;
                float fade=1-age/.12f;
                // At the muzzle rather than the hull centre: one cell along the line of fire.
                var muzzle=shot.From+(shot.To-shot.From).Normalized();
                RequestLight(muzzle.IsFinite()?muzzle:shot.From,shot.FromAir,beam?energy:hot,beam?4f:3.4f,(beam?1.5f:1.35f)*fade);
                if(beam)RequestLight(shot.To,shot.ToAir,energy,3.4f,1.6f*fade);
            }
            // --battle-lights-probe: one steady light at the centre of the view, to check the lighting path in captures.
            if(battleLightsProbe)lightRequests.Add(new(battleCenter,hot,260,1.6f));
            // Strongest first; the pool is small on purpose (every light is evaluated for every lit pixel).
            lightRequests.Sort(static (a,b)=>(b.Energy*b.Radius).CompareTo(a.Energy*a.Radius));
        }
        for(int i=0;i<BattleLightCount;i++)
        {
            var light=battleLights[i];
            if(i>=lightRequests.Count){if(light.Visible)light.Visible=false;continue;}
            var request=lightRequests[i];
            light.Position=request.Screen;light.Color=request.Color;light.Energy=request.Energy;
            // The texture is 256 px across: scale so its edge lies at the requested radius.
            light.TextureScale=Math.Max(.05f,request.Radius/128f);
            light.Height=Math.Clamp(request.Radius*.35f,18,160);
            if(!light.Visible)light.Visible=true;
        }
    }
}
