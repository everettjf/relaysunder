// CatalogProgress.cs — 绘制紧凑的目录进度条。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：_Draw。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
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
