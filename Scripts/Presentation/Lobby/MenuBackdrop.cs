// MenuBackdrop.cs — 绘制主菜单背景。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawMenuBackdrop。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：绘制主菜单背景；与同名 partial 类型共享状态。
public partial class Main
{
    private Texture2D? menuBackdrop;
    private void DrawMenuBackdrop()
    {
        menuBackdrop??=GD.Load<Texture2D>("res://Assets/Menu/relaysunder-interplanetary-v1.png");
        if(menuBackdrop==null){DrawTacticalBackdrop();return;}
        var dimensions=menuBackdrop.GetSize();
        float factor=Mathf.Max(ScreenSize.X/dimensions.X,ScreenSize.Y/dimensions.Y);
        var fitted=dimensions*factor;
        DrawTextureRect(menuBackdrop,new Rect2((ScreenSize-fitted)*.5f,fitted),false);
        DrawRect(new Rect2(Vector2.Zero,ScreenSize),new Color(new Color(UiPalette.Surface),.06f));
    }
}
