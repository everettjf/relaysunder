// WeaponFeedback.cs — 缓存短射击事件，生成枪口、直射弹道、完整命中尾迹和受限的齐射亮度。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ShotMuzzle、DrawMuzzleFlash、DrawImpact、DrawDirectShot。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
// Direct-fire feedback: what a shot looks like between the muzzle and the target. Delayed ordnance (artillery
// shells, cruise missiles, the warhead) travels in `sim.Shells` with its own flight time and is drawn by
// DrawSiegeProjectiles, DrawCruiseMissiles and DrawWarheads; this file owns the weapons that resolve on the
// tick they fire, which is every other gun in the game.
//
// A shot is a projectile that crosses the gap and then leaves a mark, not a line drawn from A to B: the tracer
// used to be one 1.2 px pale line that looked like part of the tank's barrel and gave no hit feedback at all.
// Every family shares the same three beats - muzzle flash, travelling head with a trail, impact burst - and
// differs in colour, weight and speed so a rifle, an AP shell, a rocket, a chin gun and a flak burst are told
// apart at playing zoom.
public partial class Main
{
    public const float ShotLife=.24f;
    // Game-thread presentation history outlives the simulation's short shot list.
    // Snapshots, hashes and damage timing never depend on this bounded cache.
    private Simulation? weaponFeedbackWorld;
    private float weaponFeedbackTime=-1;
    private readonly Queue<Shot> visualShots=new();
    private readonly HashSet<Shot> retainedVisualShots=new();
    private readonly Dictionary<Vector2I,int> impactDensity=new();
    private float impactIntensity=1;
    internal static float DirectShotTravel(Shot shot)=>ShotLife/(shot.SourceKind switch
    {
        Kind.Infantry=>3f,Kind.Tank or Kind.Turret or Kind.Base=>2.6f,Kind.Hornet=>2.8f,
        Kind.Kestrel=>1.8f,Kind.Rocket=>1.7f,_=>2.2f
    });
    internal static bool HasTravellingImpact(Shot shot)=>!shot.Heal&&!shot.Photon&&!shot.PhotonLink&&shot.From!=shot.To&&
        shot.SourceKind is not (Kind.PrismTank or Kind.StormConduit)&&!(shot.SourceKind==Kind.Artillery&&shot.SourceFaction==Faction.Veil);
    // Material dust and splashes (ImpactMaterials.cs) keep a shot in the visual cache a little past its flash.
    internal static float VisualShotLifetime(Shot shot)=>ShotLife+ImpactLingerFor(shot)+(HasTravellingImpact(shot)?shot.SourceKind==Kind.Skyhammer?.12f:DirectShotTravel(shot):0);
    private void CaptureWeaponFeedback(Simulation world)
    {
        if(weaponFeedbackWorld!=world||world.Time<weaponFeedbackTime)
        {visualShots.Clear();retainedVisualShots.Clear();impactMaterials.Clear();weaponFeedbackWorld=world;}
        weaponFeedbackTime=world.Time;
        while(visualShots.TryPeek(out var oldest)&&world.Time-oldest.At>=VisualShotLifetime(oldest))
        {var expired=visualShots.Dequeue();retainedVisualShots.Remove(expired);ForgetImpact(expired);}
        foreach(var shot in world.Shots)
        {
            if(world.Time-shot.At>=VisualShotLifetime(shot)||!retainedVisualShots.Add(shot))continue;
            visualShots.Enqueue(shot);RememberImpact(world,shot);
            if(visualShots.Count>256){var dropped=visualShots.Dequeue();retainedVisualShots.Remove(dropped);ForgetImpact(dropped);}
        }
    }
    private Vector2 ShotMuzzle(Shot shot)
    {
        if(TryOfficeMuzzle(shot,out var officeMuzzle,out _,out _))return officeMuzzle;
        var a=(shot.FromAir?Project(shot.From):SurfacePoint(shot.From))+new Vector2(0,shot.FromAir?-25:-8);
        // Launch facts belong to the shot: turning, moving or losing the
        // shooter must not move a tracer that has already been fired.
        if(shot.SourceKind==Kind.Hornet&&factionAircraftAtlasEnabled&&factionAircraftAtlases.ContainsKey(shot.SourceFaction))
            a=Project(shot.From)+new Vector2(0,-25)+AircraftMuzzleOffset(shot.To-shot.From,shot.SourceFaction);
        if(shot.SourceKind is Kind.Marauder or Kind.Kestrel or Kind.Skyhammer)
            a=Project(shot.From)+new Vector2(0,-25)+AirWeaponMuzzleOffset(shot.SourceKind.Value,shot.To-shot.From,shot.SourceFaction);
        if(shot.SourceKind is {} ship&&Content.IsShip(ship))
            a=SurfacePoint(shot.From)+NavalMuzzleOffset(shot.To-shot.From,shot.SourceFaction,ship);
        if(shot.SourceKind==Kind.Artillery)a=SurfacePoint(shot.From)+FactionSiegeMuzzle(shot.To-shot.From,shot.SourceFaction);
        if(shot.SourceKind==Kind.Tank)a=SurfacePoint(shot.From)+FactionTankMuzzle(shot);
        if(shot.SourceKind==Kind.Turret)a=SurfacePoint(shot.From)+TurretMuzzle(shot.SourceFaction,shot.To-shot.From);
        if(shot.SourceKind is Kind.Infantry or Kind.Rocket)a=SurfacePoint(shot.From)+InfantryMuzzleOffset(shot.SourceKind.Value,shot.To-shot.From);
        if(shot.SourceKind==Kind.Sentinel)
            a=SurfacePoint(shot.From)+BuildingWeaponOffset(Kind.Sentinel,shot.SourceFaction,new Vector2(0,-8));
        return a;
    }
    // Match the authored glass centers in render_landscape_buildings.py: Blender X/Y
    // are game Y/X, the narrower body is shifted behind its forecourt. Projection is
    // in the current drawing coordinate space; combat range and sight keep ground coordinates.
    private bool TryOfficeMuzzle(Shot shot,out Vector2 point,out bool front,out LandscapeObject? item)
    {
        point=default;front=true;item=null;
        if(shot.SourceOfficeId<=0||sim.Map.Landscape is not {} plots||shot.SourceOfficeId>plots.Length)return false;
        item=plots[shot.SourceOfficeId-1];
        int frame=LandscapeBuildingFrame(item),archetype=frame/16;
        if(landscapeBodyHeights.Length<=archetype)return false;
        float height=LandscapeBodyHeight(item);
        int floors=Math.Max(2,(int)MathF.Round(height/.48f));
        int slot=Math.Max(0,shot.SourceOfficeSlot),floor=Math.Min(floors-1,1+slot/4);
        float z=.49f+floor*(height-.4f)/floors;
        var center=item.Position+((Vector2)item.Footprint-Vector2.One)*.5f;
        var direction=shot.From-center;
        bool xFace=MathF.Abs(direction.X)/item.Footprint.X>=MathF.Abs(direction.Y)/item.Footprint.Y;
        float side=(xFace?direction.X:direction.Y)>=0?1:-1;
        front=side>0;
        float x=item.Footprint.X*.67f*.42f,y=item.Footprint.Y*.9f*.42f;
        float column=(slot%4-1.5f)/4;
        var offset=xFace?new Vector2(side*(x+.033f),column*y*2):new Vector2(column*x*2,side*(y+.033f));
        point=LandscapeBodyPoint(item,offset,z);
        return true;
    }
    private Vector2 ShotImpact(Shot shot)=>(shot.ToAir?Project(shot.To):SurfacePoint(shot.To))+new Vector2(0,shot.ToAir?-25:-8);
    // Muzzle flash: a short convex kite along the barrel plus a hot core, gone in a few frames.
    private void DrawMuzzleFlash(Vector2 at,Vector2 direction,Color color,float age,float scale)
    {
        float fade=1-age/.08f;
        if(fade<=0)return;
        var d=direction.LengthSquared()>.001f?direction.Normalized():Vector2.Right;
        var side=new Vector2(-d.Y,d.X);
        DrawColoredPolygon(new[]{at+d*15*scale,at+side*4.5f*scale,at-d*4*scale,at-side*4.5f*scale},new Color(color,fade*.5f));
        DrawCircle(at+d*3*scale,3.6f*scale*fade,new Color(1,.95f,.82f,fade*.9f));
    }
    // Impact: sparks thrown back along the surface plus a brief hot flash. The spread is derived from the hit
    // position rather than a random source, so a replay and a capture show the same burst.
    // World launch facts seed the burst, independent of viewport origin and
    // dimensions; repeated shots at one point can still have distinct spall.
    private static int ImpactSeed(Shot shot)=>TileHash((int)MathF.Round(shot.To.X*16),(int)MathF.Round(shot.To.Y*16),
        (int)MathF.Round(shot.At*30)+(int)(shot.SourceKind??Kind.Tank)*31)^TileHash(
            (int)MathF.Round(shot.From.X*16),(int)MathF.Round(shot.From.Y*16),(int)shot.SourceFaction*17+shot.SourceOfficeSlot);
    private void DrawImpact(Vector2 at,Color color,float age,float scale,Vector2 incoming,int seed)
    {
        if(age<0)return;
        float fade=(1-age/ShotLife)*impactIntensity;
        if(fade<=0)return;
        bool directional=incoming.LengthSquared()>.001f;
        // Sparks are thrown back along the surface the round came in on, with lengths that differ spark by
        // spark. A burst with no direction (fragmentation, a shell landing) keeps the even star instead.
        var back=directional?-incoming.Normalized():Vector2.Left;
        var side=new Vector2(-back.Y,back.X);
        // A compact hot bloom decays before the longer spall. Reuse the existing
        // soft mask and particle budget; the readable core survives budget pressure.
        if(environmentMask!=null&&age<.07f&&TrySpendSecondaryParticle())
        {
            float flash=1-age/.07f;var size=new Vector2(23,14)*scale*(1+age*3);
            DrawTextureRect(environmentMask,new Rect2(at-size*.5f,size),false,new Color(color,flash*.32f*impactIntensity));
        }
        for(int spark=0;spark<6;spark++)
        {
            var dir=directional?(back*1.2f+side*EffectArt.Noise(seed+spark,7)*.9f).Normalized()
                :new Vector2(MathF.Cos(seed*.1f+spark*1.047f),MathF.Sin(seed*.1f+spark*1.047f)*.55f);
            float reach=(11+age*44)*(.6f+.55f*MathF.Abs(EffectArt.Noise(spark,11)))*scale;
            var from=at+dir*3*scale;
            DrawLine(from,from+dir*reach,new Color(color,fade*.85f),1.4f*scale,true);
        }
        DrawCircle(at,3.2f*scale*(1-age/ShotLife*.6f),new Color(1,.96f,.84f,fade*.8f));
        DrawArc(at,6.5f*scale*(1-age/ShotLife),0,Mathf.Tau,20,new Color(color,fade*.5f),1.4f,true);
    }
    private void DrawDirectShot(Shot shot,Vector2 a,Vector2 b,float age,bool muzzleVisible=true)
    {
        var kind=shot.SourceKind;
        // Speed is how much of the shot's short life the projectile needs to cross the gap; the rest is the
        // impact. Anything at 1.0 or below would arrive after the simulation has already dropped the shot.
        var glow=kind switch
        {
            Kind.Infantry=>new Color("ffe9a8"),Kind.Tank=>new Color("ffb659"),Kind.Turret=>new Color("ffb659"),
            Kind.Base=>new Color("ffb659"),Kind.Hornet=>new Color("ffd98a"),Kind.Marauder=>new Color("ffc46a"),
            Kind.Kestrel=>new Color("bfe0ff"),Kind.Rocket=>new Color("ff9a4a"),Kind.Sentinel=>new Color("cfd6dd"),
            _=>new Color("ffe3a0")
        };
        float travel=Mathf.Min(1,age/DirectShotTravel(shot));
        float hitAge=age-DirectShotTravel(shot);
        var head=a.Lerp(b,travel);
        // Flak answers where the aircraft is: the shell climbs most of the way and bursts short of the target.
        bool flak=kind==Kind.Sentinel;
        if(flak)
        {
            var burstAt=a.Lerp(b,.72f);
            if(travel<.72f)
            {
                var tail=a.Lerp(b,Mathf.Max(0,travel-.3f));
                DrawLine(tail,head,new Color(glow,.35f),1.6f,true);
                DrawCircle(head,1.8f,new Color(1,.97f,.88f,.9f));
            }
            else
            {
                float burst=Mathf.Clamp((travel-.72f)/.28f,0,1);
                for(int puff=0;puff<5;puff++)
                {
                    float angle=puff*1.2566f;
                    var at=burstAt+Vector2.FromAngle(angle)*burst*16;
                    DrawCircle(at,(3+burst*7),new Color(.78f,.8f,.82f,(1-burst)*.5f));
                }
                DrawCircle(burstAt,3*(1-burst),new Color(1,.95f,.8f,(1-burst)*.6f));
            }
            DrawImpact(b,glow,hitAge,1f,b-a,ImpactSeed(shot));
            if(muzzleVisible)DrawMuzzleFlash(a,b-a,glow,age,1f);
            return;
        }
        // Trail, head, then the mark it leaves behind.
        if(travel<1)
        {
            var tail=a.Lerp(b,Mathf.Max(0,travel-.3f));
            // Heavy rounds carry a faint wide halo and a hot head, so a tank shell reads at a glance against
            // a busy ground at 4K, where the bare 1.8-unit trail was a hairline; rifle fire stays thin, which
            // keeps the weight of a weapon visible in its trace.
            bool heavy=kind is Kind.Tank or Kind.Turret or Kind.Base or Kind.Rocket or Kind.Marauder;
            if(heavy)DrawLine(tail,head,new Color(glow,.16f),5.5f,true);
            DrawLine(tail,head,new Color(glow,.45f),kind==Kind.Rocket?2.6f:1.8f,true);
            DrawLine(a.Lerp(b,Mathf.Max(0,travel-.12f)),head,new Color(Colors.White,.7f),1,true);
            DrawCircle(head,heavy?2.2f:1.4f,new Color(1,.97f,.88f,.95f));
            // A rocket and an air-to-air missile leave smoke behind them, so the trail outlives the head.
            if(kind is Kind.Rocket or Kind.Kestrel)
                for(int dot=1;dot<=3;dot++)
                {
                    var at=a.Lerp(b,Mathf.Max(0,travel-.1f*dot));
                    DrawCircle(at,3.2f+dot*.9f,new Color(.72f,.74f,.76f,.16f*(1-travel)));
                }
        }
        // Once the round hits, the impact owns the light. A permanently bright
        // projectile head at the endpoint used to flatten the burst's decay.
        if(travel<1)
        {
            DrawCircle(head,kind is Kind.Rocket or Kind.Marauder?3f:2.2f,new Color(glow,.85f));
            DrawCircle(head,1.2f,new Color(1,1,.94f,.95f));
        }
        if(muzzleVisible)DrawMuzzleFlash(a,b-a,glow,age,kind==Kind.Rocket?1.2f:1f);
        DrawImpact(b,glow,hitAge,kind is Kind.Rocket or Kind.Marauder?1.35f:kind==Kind.Tank?1.18f:1f,b-a,ImpactSeed(shot));
        // A drone's chin gun and the gunship hit in bursts, so a second and third small strike land with it.
        if((kind is Kind.Hornet or Kind.Marauder)&&hitAge>0)
            for(int extra=0;extra<2;extra++)
            {
                float offset=(extra==0?1:-1)*5.5f;
                DrawImpact(b+new Vector2(offset,offset*.4f),glow,hitAge-.03f*extra,.7f,b-a,ImpactSeed(shot)+extra);
            }
    }
    // Strike runs share instant simulation damage, but their authored payloads have
    // distinct brief visual phases. Stored launch facts keep them behind the exiting plane.
    private void DrawStrikeShot(Shot shot,Vector2 from,Vector2 to,float age)
    {
        float fade=1-age/ShotLife;
        if(shot.SourceFaction==Faction.Resonance)
        {
            var beamColor=new Color("c9a7ff");
            DrawLine(from,to,new Color(beamColor,.25f*fade),7,true);
            DrawLine(from,to,new Color(.9f,.85f,1,fade),2,true);
            DrawMuzzleFlash(from,to-from,beamColor,age,1.4f);
            DrawImpact(to,beamColor,age,1.8f,to-from,ImpactSeed(shot));
            return;
        }
        float travel=Mathf.Clamp(age/.12f,0,1);
        Vector2 At(float t)=>from.Lerp(to,t)+new Vector2(0,Mathf.Sin(t*Mathf.Pi)*8);
        var head=At(travel);var direction=(to-from).Normalized();
        var color=shot.SourceFaction==Faction.Veil?new Color("bfe0ff"):new Color("ffbd75");
        if(travel<1)
        {
            if(shot.SourceFaction==Faction.Veil)
                DrawLine(At(Mathf.Max(0,travel-.2f)),head,new Color(color,.6f),3,true);
            DrawLine(head-direction*4,head+direction*4,new Color("ded9c9"),4,true);
        }
        DrawImpact(to,color,age-.12f,2,to-from,ImpactSeed(shot));
    }
    private void DrawWeaponFeedback()
    {
        CaptureWeaponFeedback(sim);impactDensity.Clear();
        foreach(var shot in visualShots)
        {
            if(!ViewerVisible(shot.From)||!ViewerVisible(shot.To)||sim.Time-shot.At<DirectShotTravel(shot))continue;
            var key=new Vector2I(Mathf.FloorToInt(shot.To.X*2),Mathf.FloorToInt(shot.To.Y*2));
            impactDensity[key]=impactDensity.GetValueOrDefault(key)+1;
        }
        foreach(var shot in visualShots)
        {
            // The storm draws its own bolts from the strike record, so its bookkeeping shot is not a tracer.
            if(shot.SourceKind==Kind.StormConduit)continue;
            if(!ViewerVisible(shot.From)||!ViewerVisible(shot.To))continue;
            float age=sim.Time-shot.At;
            if(age<0||age>=VisualShotLifetime(shot))continue;
            var key=new Vector2I(Mathf.FloorToInt(shot.To.X*2),Mathf.FloorToInt(shot.To.Y*2));
            // Bound the aggregate brightness at one landing point, even for a
            // very large salvo; individual muzzle reports and trails stay readable.
            impactIntensity=Math.Min(1,2f/Math.Max(1,impactDensity.GetValueOrDefault(key)));
            var a=ShotMuzzle(shot);
            var b=ShotImpact(shot);
            DrawMaterialImpact(shot,b,age);
            // Past its flash a shot is only dust or a splash: skip the muzzle, trail and beam work, which drew
            // nothing at that age but still ran for every lingering shot (2.5 ms a frame in the mixed fixture).
            if(age>=VisualShotLifetime(shot)-ImpactLingerFor(shot))continue;
            if(TryOfficeMuzzle(shot,out _,out bool front,out var officeItem)&&!front)
            {
                // A rear window is hidden by the opaque facade. Start its visible
                // tracer only beyond the building silhouette; never flash through it.
                var bounds=LandscapeBuildingBounds(officeItem!);int frame=LandscapeBuildingFrame(officeItem!);
                bool clear=false;
                for(int sample=0;sample<=128;sample++)
                {
                    var at=a.Lerp(b,sample/128f);
                    if(LandscapeCoversPoint(frame,bounds,at))continue;
                    a=at;clear=true;break;
                }
                if(clear)DrawDirectShot(shot,a,b,age,muzzleVisible:false);
                continue;
            }
            if(shot.Heal)
            {
                var repairColor=shot.SourceKind==Kind.Medic&&shot.SourceFaction==Faction.Resonance?new Color("c9a7ff"):cyan;
                DrawLine(a,b,repairColor,1.5f,true);DrawCircle(b,4*(1-age/ShotLife),repairColor);
                continue;
            }
            if(shot.SourceKind==Kind.Artillery&&shot.SourceFaction==Faction.Veil&&shot.From!=shot.To)
            {
                // Veil's rail shot is an instant beam, not a projectile: it stays as it was.
                var railFrom=SurfacePoint(shot.From)+FactionSiegeMuzzle(shot.To-shot.From,shot.SourceFaction);
                var railTo=SurfacePoint(shot.To)+new Vector2(0,-8);float railFade=1-age/ShotLife;
                DrawLine(railFrom,railTo,new Color(.3f,.8f,1,.3f*railFade),5,true);
                DrawLine(railFrom,railTo,new Color(.8f,.95f,1,railFade),1.5f,true);
                continue;
            }
            if(shot.SourceKind==Kind.PrismTank)
            {
                var from=SurfacePoint(shot.From)+new Vector2(0,shot.PhotonLink?-8:-23);
                var to=SurfacePoint(shot.To)+new Vector2(0,-8);float fade=1-age/ShotLife;
                var violet=new Color(.57f,.42f,1,fade);
                DrawLine(from,to,new Color(violet,.22f*fade),shot.PhotonLink?6:10,true);
                DrawLine(from,to,new Color(.6f,.9f,1,fade),shot.PhotonLink?2:3,true);
                DrawLine(from,to,new Color(1,1,1,fade),1,true);
                DrawCircle(to,7*fade,new Color(violet,.6f*fade));continue;
            }
            if(shot.Photon)
            {
                var from=SurfacePoint(shot.From)+BuildingWeaponOffset(Kind.PhotonArray,shot.SourceFaction,new Vector2(0,-66));
                var to=SurfacePoint(shot.To)+(shot.PhotonLink?BuildingWeaponOffset(Kind.PhotonArray,shot.TargetFaction??shot.SourceFaction,new Vector2(0,-66)):new Vector2(0,-8));
                float fade=1-age/ShotLife;
                DrawLine(from,to,new Color(.2f,1,1,.22f*fade),12,true);
                DrawLine(from,to,new Color(.6f,1,1,fade),4,true);
                DrawLine(from,to,new Color(1,1,1,fade),1,true);
                DrawCircle(to,8*fade,new Color(.4f,1,1,.5f*fade));
                continue;
            }
            if(shot.From==shot.To)
            {
                // Impact-only entries: Bastion's fragmentation spray and the delayed-shell hit flash.
                if(shot.SourceKind==Kind.Hornet&&shot.SourceFaction==Faction.Bastion)
                {
                    float fade=1-age/ShotLife;
                    for(int ray=0;ray<6;ray++)
                    {
                        var direction=Vector2.FromAngle(ray*Mathf.Tau/6);
                        DrawLine(b+direction*(3+age*12),b+direction*(7+age*24),new Color(1,.7f,.25f,fade),1.3f,true);
                    }
                }
                DrawImpact(b,new Color("fff0b0"),age,1f,Vector2.Zero,ImpactSeed(shot));
                continue;
            }
            if(shot.SourceKind==Kind.Skyhammer)DrawStrikeShot(shot,a,b,age);
            else DrawDirectShot(shot,a,b,age);
        }
    }
}
