// SelectionMarkers.cs — 绘制单位选中标记。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawSelectionMarker。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制单位选中标记；与同名 partial 类型共享状态。
public partial class Main
{
    private static readonly Vector2[] GroupSelectionCorners={
        new(-18,-7),new(-18,-13),new(-18,-13),new(-12,-13),
        new(12,-13),new(18,-13),new(18,-13),new(18,-7),
        new(-18,7),new(-18,13),new(-18,13),new(-12,13),
        new(12,13),new(18,13),new(18,13),new(18,7)};
    private void DrawSelectionMarker(Unit unit,Vector2 position)
    {
        if(unit.Building||selected.Count<=8){DrawArc(position,20,0,Mathf.Tau,32,cyan,1.5f,true);return;}
        DrawMultiline(GroupSelectionCorners.Select(p=>p+position).ToArray(),new Color(cyan.R,cyan.G,cyan.B,.65f),1,true);
    }
}
