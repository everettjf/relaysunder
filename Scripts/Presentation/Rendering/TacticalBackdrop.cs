// TacticalBackdrop.cs — 绘制菜单插画缺失时的中性背景。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawTacticalBackdrop。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：绘制菜单插画缺失时的中性背景；与同名 partial 类型共享状态。
public partial class Main
{
    private void DrawTacticalBackdrop()
    {
        // Screen-space cartographic texture distinguishes off-map space from letterboxing.
        // Menu fallback uses the same graphite shell; terrain and fog keep their own colors.
        for(float y=0;y<ScreenSize.Y;y+=16)
            DrawRect(new Rect2(0,y,ScreenSize.X,16),new Color(UiPalette.Hover).Lerp(UiPalette.Panel,y/Mathf.Max(1,ScreenSize.Y)));

        var line=new Color(UiPalette.Muted+"26");
        for(float x=0;x<ScreenSize.X;x+=64)DrawLine(new(x,0),new(x,ScreenSize.Y),line,1);
        for(float y=0;y<ScreenSize.Y;y+=64)DrawLine(new(0,y),new(ScreenSize.X,y),line,1);
        for(float x=32;x<BattleRight;x+=128)
            for(float y=32;y<ScreenSize.Y;y+=128)
            {
                DrawLine(new(x-3,y),new(x+3,y),new Color(UiPalette.Text+"38"),1);
                DrawLine(new(x,y-3),new(x,y+3),new Color(UiPalette.Text+"38"),1);
            }
    }
}
