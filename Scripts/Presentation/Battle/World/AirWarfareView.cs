// AirWarfareView.cs — 处理高程投影与空地单位在战场上的表现。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SurfaceHeightAtCell、AtlasSurfaceHeight、SurfaceUnproject、DrawWisp。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：处理高程投影与空地单位在战场上的表现；与同名 partial 类型共享状态。
public partial class Main
{
    private float SurfaceHeight(Vector2 point)
    =>SurfaceHeightAtCell(Simulation.Cell(point),point);
    private float SurfaceHeightAtCell(Vector2I cell,Vector2 point)
    {
        if(sim.Map.LayoutRevision>0)return AtlasSurfaceHeight(point);
        float level=sim.ElevationAt(cell);
        if(sim.IsRamp(cell))
        {
            Vector2I downhill=Vector2I.Zero;
            // Follow the authored staircase axis, not a cliff beside the ramp.
            foreach(var direction in ShoreDirections)
                if(sim.ElevationAt(cell+direction)==level+1&&sim.ElevationAt(cell-direction)==level-1)
                {downhill=-direction;break;}
            if(downhill==Vector2I.Zero)
                foreach(var direction in ShoreDirections)
                    if(sim.ElevationAt(cell+direction)==level-1){downhill=direction;break;}
            if(downhill!=Vector2I.Zero)
                level=Math.Clamp(level-.5f-(point-(Vector2)cell).Dot(downhill),level-1,level);
        }
        return level*MesaStep;
    }
    private float AtlasSurfaceHeight(Vector2 point)
    {
        int x=(int)MathF.Floor(point.X+.5f),y=(int)MathF.Floor(point.Y+.5f);
        float u=point.X+.5f-x,v=point.Y+.5f-y;
        float Corner(int cx,int cy)=>(sim.ElevationAt(new(cx-1,cy-1))+sim.ElevationAt(new(cx,cy-1))+
            sim.ElevationAt(new(cx-1,cy))+sim.ElevationAt(new(cx,cy)))*MesaStep*.25f;
        float a=Corner(x,y),b=Corner(x+1,y),c=Corner(x+1,y+1),d=Corner(x,y+1);
        return u>=v?a+(b-a)*u+(c-b)*v:a+(c-d)*u+(d-a)*v;
    }
    private Vector2 SurfacePoint(Vector2 point)=>Project(point)-new Vector2(0,SurfaceHeight(point))*(drawingBattle?1:camera.Zoom);
    private Vector2 SurfaceUnproject(Vector2 screen)
    {
        for(int level=Simulation.MaxElevation;level>=0;level--)
        {
            float height=level*MesaStep;Vector2 point=Unproject(screen);
            for(int step=0;step<16;step++){point=Unproject(screen+new Vector2(0,height*camera.Zoom));height=SurfaceHeight(point);}
            var projected=Project(point)-new Vector2(0,height*(drawingBattle?1:camera.Zoom));
            if(drawingBattle)projected=CameraPoint(projected);
            if(projected.DistanceTo(screen)<1)return point;
        }
        return Unproject(screen);
    }
    // Drawn and picked where the player sees the unit: between the last two rule steps.
    private Vector2 UnitScreen(Unit u){var at=RenderPosition(u);return u.Airborne?Project(at)+new Vector2(0,-25)*(drawingBattle?1:camera.Zoom):SurfacePoint(at);}
    private static readonly Vector2[] RotorOffsets={new(-12,-5),new(12,5),new(-12,5),new(12,-5)};
    private void DrawWisp(Unit u,Vector2 p,Color color)
    {
        if(u.Kind==Kind.Hornet)
        {
            if(DrawFactionAircraft(u,p,color))return;
            aircraftArtDrawCount++;
        }
        // Rendered strike and transport bodies, when the offline atlas exists for this faction.
        if((u.Kind is Kind.Skyhammer or Kind.Marauder or Kind.Lifter or Kind.Wisp)&&DrawRenderedBody(u,p,color))return;
        if(u.Kind==Kind.Lifter)
        {
            DrawLifter(u,p,color);
            return;
        }
        if(u.Kind==Kind.Skyhammer)
        {
            DrawSkyhammer(u,p,color);
            return;
        }
        if(u.Kind==Kind.Marauder)
        {
            DrawMarauder(u,p,color);
            return;
        }
        if(!DrawCachedDrone(u,p))DrawDroneBody(this,p,color);
        if(u.Kind==Kind.Hornet)
        {
            var nose=new Vector2(VisualFacing(u).X-VisualFacing(u).Y,(VisualFacing(u).X+VisualFacing(u).Y)*.57f).Normalized();
            var side=new Vector2(-nose.Y,nose.X)*2.2f;
            DrawMultiline(new[]{p+side+nose*4,p+side+nose*16,p-side+nose*4,p-side+nose*16},new Color("4a6072"),3,true);
            DrawMultiline(new[]{p+side+nose*12,p+side+nose*16,p-side+nose*12,p-side+nose*16},new Color("ffd19a"),1.3f,true);
        }
    }
}

// 本分文件负责：处理高程投影与空地单位在战场上的表现；与同名 partial 类型共享状态。
public partial class Main
{
    // A swept-wing strike fighter: it banks along its heading and shows an afterburner while it runs.
    private void DrawSkyhammer(Unit u,Vector2 p,Color color)
    {
        var body=new Color("b7ab92");var dark=new Color("29383e");
        var nose=new Vector2(VisualFacing(u).X-VisualFacing(u).Y,(VisualFacing(u).X+VisualFacing(u).Y)*.57f).Normalized();
        if(nose.LengthSquared()<.1f)nose=Vector2.Right;
        var side=new Vector2(-nose.Y,nose.X);
        Vector2 P(float x,float y)=>p+nose*x+side*y;
        // Broad swept wings distinguish the strike fighter from the interceptor's
        // narrow dart profile and remain visible at ordinary battlefield zoom.
        DrawColoredPolygon(new[]{P(17,0),P(4,-3),P(-5,-16),P(-10,-16),P(-7,-4),
            P(-13,-6),P(-11,0),P(-13,6),P(-7,4),P(-10,16),P(-5,16),P(4,3)},body);
        DrawColoredPolygon(new[]{P(17,0),P(4,-2.5f),P(-10,-2.5f),P(-12,0),P(-10,2.5f),P(4,2.5f)},new Color("e0d3b7"));
        DrawMultiline(new[]{P(-7,-14),P(-3,-6),P(-7,14),P(-3,6)},color,2.2f,true);
        DrawMultiline(new[]{P(-10,-5),P(-7,-3),P(-10,5),P(-7,3)},dark,1.3f,true);
        DrawLine(P(5,0),P(11,0),new Color("244653"),2.7f,true);
        // The pass reads at a glance: a bright exhaust while the run lasts.
        if(sim!=null&&u.PassUntil>sim.Time)
        {
            DrawArc(p-nose*11,5,0,Mathf.Tau,18,new Color("ffd19a",.85f),2,true);
            DrawLine(p-nose*9,p-nose*20,new Color("ffb066",.6f),3,true);
        }
        DrawCircle(p-nose*2,1.1f,color.Lightened(.3f));
    }
    // The gunship: the shared rotor body with stub wings and a chin gun, so it reads as a flying gun platform.
    private void DrawMarauder(Unit u,Vector2 p,Color color)
    {
        var nose=new Vector2(VisualFacing(u).X-VisualFacing(u).Y,(VisualFacing(u).X+VisualFacing(u).Y)*.57f).Normalized();
        if(nose.LengthSquared()<.1f)nose=Vector2.Right;
        var side=new Vector2(-nose.Y,nose.X);
        Vector2 P(float x,float y)=>p+nose*x+side*y;
        // Short armored wings and twin weapon pods sit below the rotor body.
        for(int sign=-1;sign<=1;sign+=2)
        {
            DrawProjectedQuad(this,new Color("9b907b"),P(-4,sign*4),P(2,sign*4),P(0,sign*22),P(-5,sign*22));
            DrawProjectedQuad(this,new Color("29383e"),P(-6,sign*18),P(7,sign*18),P(7,sign*23),P(-6,sign*23));
            DrawLine(P(-4,sign*20.5f),P(3,sign*20.5f),new Color("d2c6ac"),2,true);
            DrawLine(P(5,sign*19),P(5,sign*22),color,1.3f,true);
        }
        if(!DrawCachedDrone(u,p))DrawDroneBody(this,p,color);
        DrawLine(p+nose*2,p+nose*11,new Color("22303c"),2.4f,true);
        DrawCircle(p+nose*11,1.6f,new Color("ffd19a"));
    }
}
