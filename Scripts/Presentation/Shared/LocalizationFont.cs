// LocalizationFont.cs — 为界面配置 CJK 字体与绘制字号。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ApplyFont。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
/// <summary>本地化适配器的分区，与文本表、字体和控件绑定共享语言状态。</summary>
public static partial class Loc
{
    private static Theme? theme;
    // The drawing font: the bundled CJK face when it loaded, otherwise Godot's fallback.
    public static Font File=>theme?.DefaultFont??ThemeDB.FallbackFont;
    public static Theme? Theme=>theme;
    private static void ApplyFont()
    {
        if(theme==null)
        {
            var font=ResourceLoader.Load<FontFile>("res://Assets/Fonts/NotoSansCJKsc-Regular.otf");
            if(font==null){GD.PrintErr("LOCALE_FONT_MISSING the bundled CJK face did not load");return;}
            // The interface is authored in a 1536x960 design space and stretched to the window, up to 2.5x at 4K,
            // so small labels are rasterised under a fractional canvas scale. Light hinting with subpixel
            // positioning and a mipmapped face keeps 9-11 px text crisp there; without it the strokes soften and
            // small text is what looks "rough" first.
            font.Antialiasing=TextServer.FontAntialiasing.Gray;
            font.Hinting=TextServer.Hinting.Light;
            font.SubpixelPositioning=TextServer.SubpixelPositioning.Auto;
            font.ForceAutohinter=true;
            font.GenerateMipmaps=true;
            theme=new Theme{DefaultFont=font};
            GD.Print("LOCALE_FONT_OK bundled CJK face is the default font");
        }
    }
}
