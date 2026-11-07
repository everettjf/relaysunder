// ImpactMaterials.cs — 按命中对象与地表区分命中效果（尘土、水花、装甲火花、建筑碎块、空中烟团），并保留有限的地面焦痕。
// 学习顺序：Scripts/Presentation/Rendering/WeaponFeedback.cs（CaptureWeaponFeedback、DrawImpact）→ 当前文件 → EffectGround.cs。
// 使用方式：射击进入表现缓存时分类一次；DrawWeaponFeedback 在通用命中闪光之后叠加材质层，DrawEffectGround 在单位下方画焦痕。
// 阅读入口：ClassifyImpact、DrawMaterialImpact、CaptureScorches、DrawScorches。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
/// <summary>What a shot landed on, as far as its look is concerned.</summary>
internal enum ImpactMaterial : byte { Ground, Armor, Infantry, Structure, Water, Air }
// Every hit used to draw the same orange spark star whether it struck a tank, a soldier, a wall, a lake or open
// sand, so a battle read as one colour of noise. The material layer is drawn on top of that shared flash: dust in
// the map's own ground colour, a splash column on water, hot fragments off armour, grey chunks off structures and
// a dark puff in the air. Heavy rounds also leave scorch marks on open ground that fade over the following seconds.
//
// Everything here is presentation on the game thread. Classification reads the world once when the shot enters the
// visual cache and never writes it; no hash, save, replay or damage timing depends on it. Shapes are seeded from
// the shot's own launch facts, so a replay and a capture show the same burst.
public partial class Main
{
    // Dust and splashes outlive the short spark flash; a landing siege shell or cruise missile keeps its rendered
    // fireball (explosion-v1, 0.9 s) instead of the 0.24 s flash that made the heaviest weapon the faintest hit.
    internal const float ImpactLinger=.45f,ShellLinger=.95f;
    internal static bool LandingShell(Shot shot)=>shot.From==shot.To&&shot.SourceKind is Kind.Artillery or Kind.Atlas;
    internal static float ImpactLingerFor(Shot shot)=>shot.Heal?0:LandingShell(shot)?ShellLinger:ImpactLinger;
    private const float GroundScorchSeconds=40;
    private const int GroundScorchCapacity=160;
    // The ragged rim is drawn every frame for up to 160 marks; its per-point jitter is fixed at creation.
    private readonly record struct GroundScorch(Vector2 Position,float At,float Radius,float[] Jitter);
    private readonly Dictionary<Shot,ImpactMaterial> impactMaterials=new();
    private readonly Queue<GroundScorch> groundScorches=new();
    private Simulation? scorchWorld;
    private float scorchTime=-1;
    private static readonly Vector2[] scorchOutline=new Vector2[14],chunkShape=new Vector2[4];
    internal static bool HeavyRound(Kind? kind)=>kind is Kind.Tank or Kind.Turret or Kind.Base or Kind.Rocket or Kind.Marauder
        or Kind.Artillery or Kind.Atlas or Kind.Skyhammer or Kind.Tidebreaker or Kind.MissileSilo;
    // Scorch radius in cells; zero for rounds too light to mark the ground.
    private static float ScorchRadius(Kind? kind)=>kind switch
    {
        Kind.Artillery or Kind.Atlas or Kind.Skyhammer=>.55f,
        Kind.Tank or Kind.Turret or Kind.Base or Kind.Tidebreaker=>.32f,
        Kind.Rocket or Kind.Marauder=>.26f,
        _=>0
    };
    /// <summary>Reads the world once, on the game thread, when a shot enters the visual cache.</summary>
    internal static ImpactMaterial ClassifyImpact(Simulation world,Shot shot)
    {
        if(shot.ToAir)return ImpactMaterial.Air;
        Unit? hit=null;float best=float.MaxValue;
        foreach(var unit in world.Units)
        {
            if(unit.Airborne)continue;
            if(unit.Building)
            {
                foreach(var cell in world.FootprintOf(unit.Kind))
                {
                    var offset=shot.To-(unit.Position+cell);
                    if(MathF.Abs(offset.X)<=.6f&&MathF.Abs(offset.Y)<=.6f)return ImpactMaterial.Structure;
                }
                continue;
            }
            float distance=unit.Position.DistanceSquaredTo(shot.To),reach=Simulation.BaseBodyRadius(unit)+.3f;
            if(distance<=reach*reach&&distance<best){best=distance;hit=unit;}
        }
        if(hit!=null)return Content.IsInfantry(hit.Kind)?ImpactMaterial.Infantry:ImpactMaterial.Armor;
        var at=new Vector2I(Mathf.FloorToInt(shot.To.X),Mathf.FloorToInt(shot.To.Y));
        return world.Water.Contains(at)?ImpactMaterial.Water:ImpactMaterial.Ground;
    }
    private void RememberImpact(Simulation world,Shot shot)
    {
        if(shot.Heal)return;
        var material=ClassifyImpact(world,shot);
        impactMaterials[shot]=material;
        float radius=ScorchRadius(shot.SourceKind);
        if(radius>0&&material==ImpactMaterial.Ground)AddScorch(shot.To,shot.At,radius,ImpactSeed(shot));
    }
    private void ForgetImpact(Shot shot)=>impactMaterials.Remove(shot);
    private void ClearImpacts(){impactMaterials.Clear();groundScorches.Clear();}
    private void AddScorch(Vector2 position,float at,float radius,int seed)
    {
        var jitter=new float[(scorchOutline.Length-1)*2];
        for(int ring=0;ring<2;ring++)for(int i=0;i<scorchOutline.Length-1;i++)
            jitter[ring*(scorchOutline.Length-1)+i]=1+EffectArt.Noise(seed+ring*31,i)*.22f;
        groundScorches.Enqueue(new(position,at,radius,jitter));
        while(groundScorches.Count>GroundScorchCapacity)groundScorches.Dequeue();
    }
    // Wrecks already leave battle scars (DestructionFeedbackView.DrawBattleScars); this layer marks only where heavy
    // rounds landed on open ground.
    private void CaptureScorches(Simulation world)
    {
        if(scorchWorld!=world||world.Time<scorchTime){ClearImpacts();scorchWorld=world;}
        scorchTime=world.Time;
        while(groundScorches.TryPeek(out var oldest)&&world.Time-oldest.At>=GroundScorchSeconds)groundScorches.Dequeue();
    }
    /// <summary>Under the units: soot that fades in at once, holds, then fades over the last third of its life.</summary>
    private void DrawScorches()
    {
        if(legacyEnvironment)return;
        CaptureScorches(sim);
        foreach(var scorch in groundScorches)
        {
            float age=sim.Time-scorch.At;
            if(age<0||!ViewerVisible(scorch.Position))continue;
            float fade=Mathf.Clamp(age/.2f,0,1)*Mathf.Clamp((GroundScorchSeconds-age)/(GroundScorchSeconds*.33f),0,1);
            if(fade<=0)continue;
            EffectBasis(scorch.Position,out var center,out var ex,out var ey);
            if(!EnvironmentOnScreen(center,ex.Length()*scorch.Radius*2+8))continue;
            // A ragged rim: radius varies point by point from the seed so no two marks are the same circle.
            for(int ring=0;ring<2;ring++)
            {
                float scale=ring==0?1:.55f;
                for(int i=0;i<scorchOutline.Length-1;i++)
                {
                    float jitter=scorch.Jitter[ring*(scorchOutline.Length-1)+i];
                    scorchOutline[i]=EffectArt.At(center,ex,ey,scorch.Radius*scale*jitter,i*Mathf.Tau/(scorchOutline.Length-1));
                }
                scorchOutline[^1]=scorchOutline[0];
                DrawColoredPolygon(scorchOutline,new Color(.05f,.04f,.035f,(ring==0?.26f:.3f)*fade));
            }
            // Embers glow in the centre of a fresh mark for a few seconds.
            if(age<4&&!reduceEnvironmentMotion)
                DrawCircle(center,ex.Length()*scorch.Radius*.22f,new Color(1,.45f,.12f,.35f*(1-age/4)));
        }
    }
    private static float MaterialHitAge(Shot shot,float age)=>shot.SourceKind==Kind.Skyhammer&&shot.SourceFaction!=Faction.Resonance?age-.12f
        :HasTravellingImpact(shot)?age-DirectShotTravel(shot):age;
    private Color GroundDust=>sim.Map.Style switch
    {
        TerrainStyle.Snow=>new Color("eef4f8"),
        TerrainStyle.Desert=>new Color("d8bd8a"),
        TerrainStyle.Volcanic=>new Color("4a4646"),
        TerrainStyle.Oil=>new Color("5a5048"),
        TerrainStyle.Ashen=>new Color("8a8a84"),
        _=>new Color("8c7a5c")
    };
    // A particle under two pixels across reads the same as a square and costs one quad instead of a
    // tessellated circle; impacts draw several of these per lingering shot every frame.
    private void Speck(Vector2 at,float radius,Color color)
    {
        if(radius<2)DrawRect(new Rect2(at-new Vector2(radius,radius),new Vector2(radius*2,radius*2)),color);
        else DrawCircle(at,radius,color);
    }
    /// <summary>The material half of an impact, drawn above the units after the shared flash.</summary>
    private void DrawMaterialImpact(Shot shot,Vector2 at,float age)
    {
        if(shot.Heal||!impactMaterials.TryGetValue(shot,out var material)||!EnvironmentOnScreen(at,60))return;
        float hit=MaterialHitAge(shot,age);
        float life=ShotLife+ImpactLingerFor(shot);
        if(hit<0||hit>=life)return;
        float t=hit/life,fade=(1-t)*impactIntensity;
        float scale=HeavyRound(shot.SourceKind)?1.35f:shot.SourceKind is Kind.Infantry or Kind.Hornet or Kind.Kestrel or Kind.Sentinel?.75f:1f;
        int seed=ImpactSeed(shot);
        switch(material)
        {
            case ImpactMaterial.Ground:
            case ImpactMaterial.Infantry:
            {
                // A low dust cloud in the map's own ground colour; infantry hits kick up a smaller one.
                float size=material==ImpactMaterial.Infantry?.6f:1f;
                var dust=GroundDust;
                // Every puff spends the frame's secondary particle budget, so a dense firefight thins its dust
                // rather than its frame rate; the shared flash and the projectile are never budgeted.
                for(int puff=0;puff<3;puff++)
                {
                    if(!TrySpendSecondaryParticle())break;
                    float drift=EffectArt.Noise(seed,puff+3);
                    var center=at+new Vector2(drift*9*scale,-hit*14*scale-puff*2)*size;
                    DrawCircle(center,(3+hit*22)*scale*size*(1-puff*.18f),new Color(dust,.34f*fade));
                }
                // Heavy rounds throw clods that fall back.
                if(HeavyRound(shot.SourceKind)&&material==ImpactMaterial.Ground)
                    for(int clod=0;clod<4;clod++)
                    {
                        float side=EffectArt.Noise(seed+clod,13)*18*scale;
                        float rise=(26*hit-46*hit*hit)*scale;
                        if(rise<-2)break;
                        Speck(at+new Vector2(side*hit*2,-rise),1.3f*scale,new Color(dust.Darkened(.45f),fade));
                    }
                break;
            }
            case ImpactMaterial.Water:
            {
                // A white column that rises and drops, plus a ripple that spreads along the surface.
                float column=Mathf.Clamp(1-MathF.Abs(hit*3.2f-1),0,1)*14*scale;
                if(column>0)DrawLine(at,at-new Vector2(0,column),new Color(.92f,.97f,1,.7f*fade),3.2f*scale,true);
                for(int drop=0;drop<4;drop++)
                {
                    float side=EffectArt.Noise(seed+drop,5)*10*scale,rise=(22*hit-50*hit*hit)*scale;
                    if(rise<0)break;
                    Speck(at+new Vector2(side*hit*3,-rise),1.2f*scale,new Color(.9f,.97f,1,.8f*fade));
                }
                float ripple=(4+hit*30)*scale;
                for(int i=0;i<scorchOutline.Length-1;i++)
                {
                    float angle=i*Mathf.Tau/(scorchOutline.Length-1);
                    scorchOutline[i]=at+new Vector2(MathF.Cos(angle)*ripple,MathF.Sin(angle)*ripple*.42f);
                }
                scorchOutline[^1]=scorchOutline[0];
                DrawPolyline(scorchOutline,new Color(.85f,.95f,1,.5f*fade),1.2f,true);
                break;
            }
            case ImpactMaterial.Armor:
            {
                // Hot fragments arc off the hull and cool from white to orange as they fall.
                for(int fragment=0;fragment<4&&(fragment>0||TrySpendSecondaryParticle());fragment++)
                {
                    float side=EffectArt.Noise(seed+fragment,17)*20*scale,rise=(30*hit-70*hit*hit)*scale;
                    if(rise<-4)break;
                    var heat=new Color(1,.92f,.7f).Lerp(new Color(1,.45f,.15f),Mathf.Clamp(hit*3,0,1));
                    Speck(at+new Vector2(side*hit*2.4f,-rise),1.1f*scale,new Color(heat,fade));
                }
                if(HeavyRound(shot.SourceKind)&&TrySpendSecondaryParticle())
                    DrawCircle(at-new Vector2(0,4+hit*18),(2.5f+hit*12)*scale,new Color(.18f,.17f,.16f,.32f*fade));
                break;
            }
            case ImpactMaterial.Structure:
            {
                // Grey chunks and concrete dust off a wall or building face.
                for(int chunk=0;chunk<4&&(chunk>0||TrySpendSecondaryParticle());chunk++)
                {
                    float side=EffectArt.Noise(seed+chunk,23)*22*scale,rise=(24*hit-52*hit*hit)*scale;
                    if(rise<-6)break;
                    var p=at+new Vector2(side*hit*2,-rise);
                    float s=(1.4f+MathF.Abs(EffectArt.Noise(seed,chunk))*1.2f)*scale;
                    chunkShape[0]=p+new Vector2(-s,0);chunkShape[1]=p+new Vector2(0,-s);chunkShape[2]=p+new Vector2(s,0);chunkShape[3]=p+new Vector2(0,s*.8f);
                    DrawColoredPolygon(chunkShape,new Color(.55f,.55f,.53f,fade));
                }
                if(TrySpendSecondaryParticle())
                    DrawCircle(at-new Vector2(0,hit*16),(3+hit*20)*scale,new Color(.7f,.69f,.66f,.3f*fade));
                break;
            }
            case ImpactMaterial.Air:
            {
                // A dark puff that hangs where the aircraft was hit.
                if(hit<ShotLife*1.6f)
                    DrawCircle(at+new Vector2(EffectArt.Noise(seed,29)*4,-hit*6),(2.5f+hit*14)*scale,new Color(.2f,.2f,.21f,.4f*fade));
                break;
            }
        }
        // Siege shells and cruise missiles burst into a fireball that rises into smoke; on water the splash above
        // stands alone. The procedural fallback keeps a hot bloom when the flipbook is disabled or missing.
        if(LandingShell(shot)&&material!=ImpactMaterial.Water)
        {
            // Smaller than a wreck's blast and fading through its smoke half, so a barrage does not hide the units
            // it is falling on.
            float side=shot.SourceKind==Kind.Atlas?74:60;
            var ground=at+new Vector2(0,8);
            if(explosionFlipbook is {} book&&hit<book.Duration)
            {
                int frame=Math.Clamp((int)(hit/book.Duration*book.Frames),0,book.Frames-1);
                float alpha=.92f*(1-Mathf.SmoothStep(.45f,1,hit/book.Duration));
                DrawTextureRectRegion(book.Texture,new Rect2(ground-book.GroundPivot*side,Vector2.One*side),
                    new Rect2(new Vector2(frame%book.Columns,frame/book.Columns)*book.FramePixels,Vector2.One*book.FramePixels),new Color(1,1,1,alpha));
            }
            else if(explosionFlipbook==null&&hit<.5f)DrawCircle(ground-new Vector2(0,10),side*.3f*(.4f+hit*1.6f),new Color(1,.62f,.25f,.5f*(1-hit/.5f)));
        }
    }
}
