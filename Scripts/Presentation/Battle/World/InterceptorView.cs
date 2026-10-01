// InterceptorView.cs — 绘制拦截机轮廓与方向。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawKestrel。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制拦截机轮廓与方向；与同名 partial 类型共享状态。
public partial class Main
{
    private void DrawKestrel(Unit unit,Vector2 position,Color teamColor)
    {
        var forward=new Vector2(VisualFacing(unit).X-VisualFacing(unit).Y,(VisualFacing(unit).X+VisualFacing(unit).Y)*.57f).Normalized();
        if(forward.LengthSquared()<.1f)forward=Vector2.Right;
        var side=new Vector2(-forward.Y,forward.X);
        Vector2 P(float x,float y)=>position+(forward*x+side*y)*.85f;
        DrawColoredPolygon(new[]{P(23,0),P(-7,-14),P(-3,-5),P(-19,-7),P(-14,0),P(-19,7),P(-3,5),P(-7,14)},new Color("9b907b"));
        DrawColoredPolygon(new[]{P(23,0),P(-10,-4),P(-15,0),P(-10,4)},new Color("e0d3b7"));
        // Broad wing markings identify allegiance even when exhaust and gunfire overlap.
        DrawMultiline(new[]{P(-6,-11),P(1,-4),P(-6,11),P(1,4)},teamColor,3,true);
        DrawLine(P(6,0),P(13,0),new Color("244653"),2.5f,true);
        DrawMultiline(new[]{P(-14,-3),P(-22,-3),P(-14,3),P(-22,3)},new Color("80eaff"),2.5f,true);
    }
}
