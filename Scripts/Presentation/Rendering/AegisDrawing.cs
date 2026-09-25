// AegisDrawing.cs — 绘制 Aegis 装置并计算命中轮廓。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawAegisArt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：绘制 Aegis 装置并计算命中轮廓；与同名 partial 类型共享状态。
public partial class Main
{
    private static readonly Vector2[] AegisBase={new(-24,0),new(-12,-8),new(12,-8),new(24,0),new(12,9),new(-12,9)};
    private static readonly Vector2[] AegisCrown={new(-18,-41),new(-9,-49),new(9,-49),new(18,-41),new(9,-32),new(-9,-32)};
    private static bool AegisHit(Vector2 point)=>Geometry2D.IsPointInPolygon(point,AegisBase)||
        new Rect2(-6,-34,12,35).HasPoint(point)||Geometry2D.IsPointInPolygon(point,AegisCrown);
    private void DrawAegis(Unit unit,Vector2 origin,Color team)=>DrawAegisArt(this,unit,origin,team,
        unit.Ready&&unit.DisabledUntil<=sim.Time&&sim.Supply(unit.Team)>=sim.Demand(unit.Team));
    internal static void DrawAegisArt(CanvasItem canvas,Unit unit,Vector2 origin,Color team,bool active)
    {
        Color Shade(string hex)=>unit.Construction>0?new Color(hex).Darkened(.4f):new Color(hex);
        void Poly(Vector2[] points,Color color)
        {var translated=new Vector2[points.Length];for(int i=0;i<points.Length;i++)translated[i]=origin+points[i];canvas.DrawColoredPolygon(translated,color);}
        void Line(float x,float y,float xx,float yy,Color color,float width=1)=>canvas.DrawLine(origin+new Vector2(x,y),origin+new Vector2(xx,yy),color,width,true);
        Poly(AegisBase,Shade("756e62"));
        Poly(new[]{new Vector2(-24,0),new(-12,9),new(0,9),new(0,4),new(-12,0)},Shade("c7b593"));
        Poly(new[]{new Vector2(0,4),new(12,0),new(24,0),new(12,9),new(0,9)},Shade("514e49"));
        Poly(new[]{new Vector2(-16,-1),new(-7,-7),new(7,-7),new(16,-1),new(7,5),new(-7,5)},Shade("e4d4b5"));
        Poly(new[]{new Vector2(-6,0),new(-6,-32),new(0,-37),new(0,3)},Shade("d5c4a3"));
        Poly(new[]{new Vector2(0,3),new(0,-37),new(6,-32),new(6,0)},Shade("8b806e"));
        Line(-3,-5,-3,-28,Shade("34434d"),2);
        Line(3,-5,3,-28,active?team:Shade("52616b"),1.5f);
        Poly(AegisCrown,Shade("3b4c59"));
        Poly(new[]{new Vector2(-18,-41),new(-9,-49),new(9,-49),new(18,-41),new(9,-35),new(-9,-35)},Shade("ebddbf"));
        Poly(new[]{new Vector2(-13,-41),new(-6,-46),new(6,-46),new(13,-41),new(6,-37),new(-6,-37)},Shade("1c303e"));
        var light=active?team:Shade("52636d");
        canvas.DrawArc(origin+new Vector2(0,-41),7,0,Mathf.Tau,24,light,2,true);
        canvas.DrawCircle(origin+new Vector2(0,-41),2,active?new Color("e5ffff"):Shade("61707c"));
        Line(-16,-41,-11,-38,light,2);Line(11,-38,16,-41,light,2);
        Line(-12,5,-5,8,team,1.5f);Line(5,8,12,5,team,1.5f);
        Line(-19,0,-14,3,Shade("293a45"),1.5f);Line(14,3,19,0,Shade("293a45"),1.5f);
    }
}
