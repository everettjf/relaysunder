// BattleCameraTransform.cs — 集中定义战场投影、反投影和初始缩放。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Unproject、Clamp、ZoomAt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;

namespace SignalFront;

// Owns camera mathematics and state. Input routing and HUD hit testing stay with the view.
internal sealed class BattleCameraTransform
{
    public static readonly Vector2 ProjectionScale=new(21,12);
    public float Zoom { get; set; }=1;
    public Vector2 Offset { get; set; }
    public Vector2 Transform(Vector2 point)=>point*Zoom+Offset;
    public Vector2 Inverse(Vector2 point)=>(point-Offset)/Zoom;
    public static Vector2 Project(Vector2 world,Vector2 origin)=>
        origin+new Vector2((world.X-world.Y)*ProjectionScale.X,(world.X+world.Y)*ProjectionScale.Y);
    public Vector2 Unproject(Vector2 screen,Vector2 origin)
    {
        var point=Inverse(screen)-origin;
        return new((point.X/ProjectionScale.X+point.Y/ProjectionScale.Y)/2,
            (point.Y/ProjectionScale.Y-point.X/ProjectionScale.X)/2);
    }
    // Expanded maps open with a fixed number of cells across the battlefield (50 unless the player chose a
    // closer view), so a larger window shows more ground at the same unit size rather than bigger units.
    public static float OpeningZoom(bool expanded,float viewportWidth,float cellsAcross=50)=>expanded
        ?Mathf.Clamp(Mathf.Max(320,viewportWidth)/(ProjectionScale.X*cellsAcross),.6f,cellsAcross<50?2.2f:1.4f):1;
    public void Clamp(bool expanded,int width,int height,Vector2 center,Vector2 origin)
    {
        if(!expanded)return;
        var world=Unproject(center,origin);
        var bounded=new Vector2(Mathf.Clamp(world.X,.001f,width-1.001f),Mathf.Clamp(world.Y,.001f,height-1.001f));
        Offset=center-Project(bounded,origin)*Zoom;
    }
    public void ZoomAt(Vector2 point,float factor)
    {
        if(!float.IsFinite(factor)||factor<=0)return;
        var anchor=Inverse(point);
        Zoom=Mathf.Clamp(Zoom*factor,.2f,2.5f);
        Offset=point-anchor*Zoom;
    }
}
