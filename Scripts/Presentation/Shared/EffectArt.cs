// EffectArt.cs — 以模拟时间和显式参数绘制可复现的区域特效。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：VaporIndices、Vapor、Noise、Loop。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
// Shared painters for the area and superweapon effects. Every shape is a pure function of its arguments and of
// simulation time, so a replay and a capture reproduce the same picture: nothing here reads a random source
// or the wall clock.
//
// Callers pass the projected centre together with the projected world basis (`ex` = one world tile along +x,
// `ey` = one tile along +y). The dimetric projection is affine, so a world circle of radius r is exactly
// `center + ex*(r cos t) + ey*(r sin t)` — the same ellipse the older ring code sampled point by point, but
// without re-projecting every sample through the camera.
public static class EffectArt
{
    private const int VaporSegments=20;
    private static readonly Vector2[] vaporVertices=new Vector2[VaporSegments+1];
    private static readonly Color[] vaporColors=new Color[VaporSegments+1];
    private static readonly int[] vaporIndices=VaporIndices();
    private static int[] VaporIndices()
    {
        var indices=new int[VaporSegments*3];
        for(int i=0;i<VaporSegments;i++)
        {indices[i*3]=VaporSegments;indices[i*3+1]=i;indices[i*3+2]=(i+1)%VaporSegments;}
        return indices;
    }
    // A translucent feathered mesh, rather than opaque overlapping circles. Canvas drawing is
    // main-thread only; Godot copies these small shared buffers when submitting the command.
    private static void Vapor(CanvasItem canvas,Vector2 center,Vector2 extent,Color color,int seed)
    {
        vaporVertices[VaporSegments]=center;vaporColors[VaporSegments]=color;
        for(int i=0;i<VaporSegments;i++)
        {
            float angle=i*Mathf.Tau/VaporSegments;
            float edge=1+Noise(seed,i)*.12f;
            vaporVertices[i]=center+new Vector2(MathF.Cos(angle)*extent.X,MathF.Sin(angle)*extent.Y)*edge;
            vaporColors[i]=new Color(color,0);
        }
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),vaporIndices,vaporVertices,vaporColors);
    }
    public static Vector2 At(Vector2 center,Vector2 ex,Vector2 ey,float radius,float angle)=>
        center+ex*(MathF.Cos(angle)*radius)+ey*(MathF.Sin(angle)*radius);
    // Deterministic noise in [-1,1]. Lightning must be identical on every frame of a replay and on every
    // machine, so no Random instance is involved anywhere in this file.
    public static float Noise(int a,int b)
    {
        unchecked{int h=a*374761393+b*668265263;h=(h^(h>>13))*1274126177;return ((h^(h>>16))&1023)/511.5f-1f;}
    }
    // Godot's Mathf has no Frac in this version; the fractional part is what drives every looping mote.
    public static float Frac(float value)=>value-MathF.Floor(value);
    // A closed loop: the last point repeats the first so the same array can be filled or stroked.
    public static Vector2[] Loop(Vector2 center,Vector2 ex,Vector2 ey,float radius,int segments)
    {
        var points=new Vector2[segments+1];
        for(int i=0;i<segments;i++)points[i]=At(center,ex,ey,radius,i*Mathf.Tau/segments);
        points[segments]=points[0];
        return points;
    }
    // A ground field that shades instead of washing out. Bands accumulate towards the middle, so the edge is
    // soft, and the tint stays dark: units standing inside remain readable instead of sinking under a flat
    // pale disc. `strength` runs 0..1 and only alpha is scaled by it, so a charging field fades in place.
    public static void Ground(CanvasItem canvas,Vector2 center,Vector2 ex,Vector2 ey,float radius,
        Color shade,Color charge,float strength,float time,int bands=5,int segments=40,bool chargeArcs=true)
    {
        if(strength<=0)return;
        for(int band=bands;band>=1;band--)
        {
            float r=radius*band/(float)bands;
            float edge=1f-(band-1)/(float)bands;
            canvas.DrawColoredPolygon(Loop(center,ex,ey,r,segments),new Color(shade,strength*.075f*(.5f+edge*.5f)));
        }
        if(!chargeArcs)return;
        // Faint concentric rings give the interior some structure, so a large radius does not read as an
        // empty hole between the rim and the middle.
        for(int ring=1;ring<=3;ring++)
            canvas.DrawPolyline(Loop(center,ex,ey,radius*(.22f+.19f*ring),32),new Color(charge,strength*.16f),1.2f,true);
        // Two slow counter-rotating arcs read as energy moving through the field rather than a painted circle.
        for(int arc=0;arc<2;arc++)
        {
            float phase=time*(arc==0?.6f:-.45f)+arc*2.2f;
            var points=new Vector2[14];
            for(int i=0;i<points.Length;i++)points[i]=At(center,ex,ey,radius*(.58f+.14f*arc),phase+i*.15f);
            canvas.DrawPolyline(points,new Color(charge,strength*.42f),2f,true);
        }
    }
    // A dashed rim that rotates: the boundary of a storm is a field, not a UI circle.
    public static void DashedRim(CanvasItem canvas,Vector2 center,Vector2 ex,Vector2 ey,float radius,Color color,
        float width,float phase,int dashes=14,float duty=.55f)
    {
        int segments=6;
        for(int dash=0;dash<dashes;dash++)
        {
            float start=phase+dash*Mathf.Tau/dashes,span=Mathf.Tau/dashes*duty;
            var points=new Vector2[segments];
            for(int i=0;i<segments;i++)points[i]=At(center,ex,ey,radius,start+span*i/(segments-1));
            canvas.DrawPolyline(points,color,width,true);
        }
    }
    // A bolt: a sharply kinked channel with two forks, a soft halo and a white core. Real lightning kinks at
    // every vertex rather than bowing evenly, so the jitter is applied per vertex and shrinks towards the
    // ground, where the channel converges on the impact. Shape and forks come from the seed, so the same pulse
    // draws the same lightning on every frame and in every replay.
    public static void Bolt(CanvasItem canvas,Vector2 from,Vector2 to,Color glow,Color core,int seed,float width)
    {
        const int steps=14;
        var span=to-from;float length=span.Length();
        var normal=length>.001f?new Vector2(-span.Y,span.X)/length:Vector2.Right;
        var main=new Vector2[steps+1];
        main[0]=from;main[steps]=to;
        for(int i=1;i<steps;i++)
        {
            float t=i/(float)steps;
            // Two frequencies: the channel's long wander plus the sharp kink at this vertex.
            float offset=Noise(seed,i)*length*.055f+Noise(seed+11,i/2)*length*.03f;
            main[i]=from.Lerp(to,t)+normal*offset*(1-t*.45f);
        }
        for(int fork=0;fork<2;fork++)
        {
            int at=3+fork*4;
            var tip=main[at]+normal*(Noise(seed+7,fork)*length*.24f)+(to-from).Normalized()*length*.16f;
            canvas.DrawPolyline(new[]{main[at],main[at].Lerp(tip,.45f)+normal*(Noise(seed+3,fork)*7),main[at].Lerp(tip,.8f),tip},
                new Color(glow,.5f),1.8f,true);
            canvas.DrawPolyline(new[]{main[at],main[at].Lerp(tip,.8f),tip},new Color(Colors.White,.55f),1f,true);
        }
        canvas.DrawPolyline(main,new Color(glow,.28f),width*6f,true);
        canvas.DrawPolyline(main,new Color(glow,.55f),width*3.2f,true);
        canvas.DrawPolyline(main,new Color(core,.9f),width*1.7f,true);
        canvas.DrawPolyline(main,Colors.White,width,true);
    }
    // The charged cloud a bolt falls out of: overlapping dark puffs with a lit underside, so the channel has a
    // visible source instead of appearing from nowhere above the screen.
    public static void Cloud(CanvasItem canvas,Vector2 at,Color glow,Color dark,float strength,float spread)
    {
        if(strength<=0)return;
        Vapor(canvas,at,new Vector2(spread*1.35f,spread*.55f),new Color(dark,strength*.65f),19);
        for(int puff=0;puff<6;puff++)
        {
            float ox=Noise(puff,1)*spread*.95f;
            float oy=Noise(puff,2)*spread*.3f;
            float r=spread*(.34f+.2f*MathF.Abs(Noise(puff,3)));
            Vapor(canvas,at+new Vector2(ox,oy),new Vector2(r*1.45f,r),new Color(dark,strength*.7f),puff);
        }
        // The lit underside: the charge that is about to fall.
        Vapor(canvas,at+new Vector2(0,spread*.23f),new Vector2(spread*.8f,spread*.25f),new Color(glow,strength*.5f),31);
    }
    // Short dashes twinkling inside a charged field. Deterministic: each dash is a function of its index and
    // the clock, so the field shimmers without ever disagreeing between two runs of the same replay.
    public static void FieldSparks(CanvasItem canvas,Vector2 center,Vector2 ex,Vector2 ey,float radius,Color color,
        float strength,float time,int count)
    {
        if(strength<=0)return;
        for(int i=0;i<count;i++)
        {
            float blink=Mathf.Max(0,MathF.Sin(time*(1.6f+Noise(i,5)*.8f)+i*2.1f));
            if(blink<=.25f)continue;
            float angle=i*2.399f+Noise(i,9)*.8f;
            float r=radius*MathF.Sqrt(Mathf.Abs(Noise(i,13))*.9f+.05f);
            var at=At(center,ex,ey,r,angle);
            var along=new Vector2(4+6*blink,0);
            canvas.DrawLine(at-along,at+along,new Color(color,strength*blink*.6f),1.4f,true);
        }
    }
    // An impact as it lands: a hot flash, a shock ellipse that runs outward and a bright inner ring.
    public static void Impact(CanvasItem canvas,Vector2 center,Vector2 ex,Vector2 ey,float radius,Color color,
        float age,float life)
    {
        if(age<0||age>=life)return;
        float t=age/life;
        canvas.DrawColoredPolygon(Loop(center,ex,ey,radius*(.3f+.34f*t),28),new Color(color,(1-t)*.34f));
        canvas.DrawPolyline(Loop(center,ex,ey,radius*(.16f+.95f*t),40),new Color(color,1-t),2.4f,true);
        canvas.DrawPolyline(Loop(center,ex,ey,radius*(.1f+.5f*t),32),new Color(Colors.White,(1-t)*.75f),1.4f,true);
        canvas.DrawCircle(center,MathF.Max(1.5f,radius*(.1f*(1-t))),new Color(1,1,1,(1-t)*.9f));
    }
    // A dome shell for the Aegis field: bands that lift away from the footprint so the volume reads as a bubble
    // over the troops. The lift is a proportion of one projected world tile, not of the world radius, so the
    // shell scales with zoom exactly like the footprint does.
    public static void Dome(CanvasItem canvas,Vector2 center,Vector2 ex,Vector2 ey,float radius,Color color,float strength,float time,int bands=5)
    {
        if(strength<=0)return;
        float tile=(ex.Length()+ey.Length())*.5f;
        // A hemisphere profile: the higher a band sits, the more its ring shrinks, so the stack closes into a
        // dome instead of reading as a spool of equal rings.
        for(int band=bands;band>=1;band--)
        {
            float h=band/(float)bands;
            float lift=tile*3.1f*h;
            float shrink=MathF.Sqrt(MathF.Max(.012f,1-h*h));
            canvas.DrawPolyline(Loop(center+new Vector2(0,-lift),ex,ey,radius*shrink,40),
                new Color(color,strength*(.28f-.03f*band)),band==bands?2.6f:1.5f,true);
        }
        float pulse=.5f+.5f*MathF.Sin(time*2.4f);
        canvas.DrawPolyline(Loop(center,ex,ey,radius,44),new Color(color,strength*(.5f+.35f*pulse)),2.8f,true);
        // Curved meridians follow the same hemisphere as the horizontal rings.
        for(int spoke=0;spoke<10;spoke++)
        {
            float angle=spoke*Mathf.Tau/10+time*.12f;
            var rib=new Vector2[9];
            for(int step=0;step<rib.Length;step++)
            {
                float elevation=step/(float)(rib.Length-1)*Mathf.Pi*.5f;
                rib[step]=At(center,ex,ey,radius*MathF.Cos(elevation),angle)-new Vector2(0,tile*3.1f*MathF.Sin(elevation));
            }
            canvas.DrawPolyline(rib,new Color(color,strength*.2f),1.2f,true);
        }
    }
    // Drifting motes inside a lingering hazard field (radiation). Deterministic: each mote is a function of its
    // index and the clock, so the cloud moves but never rewinds differently between replays.
    public static void Motes(CanvasItem canvas,Vector2 center,Vector2 ex,Vector2 ey,float radius,Color color,float strength,float time,int count)
    {
        if(strength<=0)return;
        for(int i=0;i<count;i++)
        {
            float life=Frac(i*.37f+time*.11f);
            float angle=(i*2.399f+time*(.12f+Noise(i,3)*.1f));
            float r=radius*(.15f+.85f*Frac(i*.61f+time*.05f));
            var at=At(center,ex,ey,r,angle)+new Vector2(0,-life*22f);
            float fade=(1-life)*strength;
            canvas.DrawCircle(at,1.2f+1.4f*(1-life),new Color(color,fade*.5f));
        }
    }
}
