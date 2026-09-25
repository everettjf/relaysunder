using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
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
