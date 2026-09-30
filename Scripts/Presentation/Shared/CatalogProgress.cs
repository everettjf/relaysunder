// CatalogProgress.cs — 绘制紧凑的目录进度条和经典时钟式生产遮罩（CatalogClock）。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：CatalogProgress._Draw、CatalogClock._Draw。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
// A thin, code-drawn meter avoids the built-in ProgressBar's minimum height.
public partial class CatalogProgress : Control
{
    private double value;
    private Color fillColor=new(UiPalette.Orange);
    public double Value { get=>value; set {if(this.value==value)return;this.value=value;QueueRedraw();} }
    public Color FillColor { get=>fillColor; set {if(fillColor==value)return;fillColor=value;QueueRedraw();} }
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color(UiPalette.Border));
        DrawRect(new Rect2(Vector2.Zero,new Vector2(Size.X*Mathf.Clamp((float)value,0,1),Size.Y)),fillColor);
    }
}

// The classic build clock: the part of the card still to be produced is shaded by a wedge that sweeps clockwise
// from twelve o'clock as work completes, so progress reads at a glance without finding the thin meter.
public partial class CatalogClock : Control
{
    private double value;
    private bool waiting;
    public double Value { get=>value; set {if(this.value==value)return;this.value=value;QueueRedraw();} }
    public bool Waiting { get=>waiting; set {if(waiting==value)return;waiting=value;QueueRedraw();} }
    public override void _Draw()
    {
        float done=Mathf.Clamp((float)value,0,1);
        if(done>=1)return;
        var center=Size*.5f;float radius=Size.Length();
        var shade=waiting?new Color(.35f,.22f,0,.42f):new Color(0,0,0,.38f);
        int steps=Math.Max(3,(int)MathF.Ceiling((1-done)*48));
        var points=new Vector2[steps+2];points[0]=center;
        for(int i=0;i<=steps;i++)
        {
            float angle=-Mathf.Pi/2+Mathf.Tau*(done+(1-done)*i/steps);
            points[i+1]=center+Vector2.FromAngle(angle)*radius;
        }
        // Clip to the card: the wedge is drawn oversized and the control clips its children's drawing.
        DrawColoredPolygon(points,shade);
        DrawLine(center,center+Vector2.FromAngle(-Mathf.Pi/2+Mathf.Tau*done)*radius,new Color(1,1,1,.35f),1);
    }
}
