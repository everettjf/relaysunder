// InterfaceTheme.cs — 定义面板、按钮和选中状态的界面样式。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：InterfaceSurface、CreateInterfaceTheme、StyleSidebarAction、AddLift。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：定义面板、按钮和选中状态的界面样式；与同名 partial 类型共享状态。
public partial class Main
{
    private static StyleBoxFlat InterfaceSurface(string fill,string border,int radius=5)
        =>new(){BgColor=new Color(fill),BorderColor=new Color(border),
            BorderWidthLeft=1,BorderWidthRight=1,BorderWidthTop=1,BorderWidthBottom=1,
            CornerRadiusTopLeft=radius,CornerRadiusTopRight=radius,CornerRadiusBottomLeft=radius,CornerRadiusBottomRight=radius,
            ContentMarginLeft=8,ContentMarginRight=8,ContentMarginTop=3,ContentMarginBottom=3};
    private static Theme CreateInterfaceTheme(bool light=false)
    {
        var theme=new Theme{DefaultFontSize=11};
        string surface=light?UiPalette.Paper:UiPalette.Surface;
        string raised=light?UiPalette.PaperRaised:UiPalette.Raised;
        string hover=light?"d1e8e9":UiPalette.Hover;
        string text=light?UiPalette.Ink:UiPalette.Text;
        string secondary=light?UiPalette.PaperMuted:UiPalette.Muted;
        string focusColor=light?"006e82":UiPalette.Signal;
        string border=light?"809da7":UiPalette.Border;
        foreach(var type in new[]{"Label","RichTextLabel","CheckBox","CheckButton"})
        {
            theme.SetColor("font_color",type,new Color(text));
            theme.SetColor("default_color",type,new Color(text));
            theme.SetColor("font_hover_color",type,new Color(text));
            theme.SetColor("font_focus_color",type,new Color(text));
            theme.SetColor("font_pressed_color",type,new Color(text));
            theme.SetColor("font_disabled_color",type,new Color(secondary));
        }
        foreach(var type in new[]{"CheckBox","CheckButton"})
        {
            theme.SetStylebox("focus",type,InterfaceSurface("00000000",focusColor));
            // Checked controls retain readable text; the switch/check mark conveys their state.
            theme.SetStylebox("normal",type,InterfaceSurface(raised,border));
            theme.SetStylebox("hover",type,InterfaceSurface(hover,focusColor));
            theme.SetStylebox("pressed",type,InterfaceSurface(raised,focusColor));
            theme.SetStylebox("hover_pressed",type,InterfaceSurface(hover,focusColor));
            theme.SetStylebox("disabled",type,InterfaceSurface(surface,border));
        }
        foreach(var type in new[]{"Button","OptionButton","MenuButton"})
        {
            var normalSurface=InterfaceSurface(raised,border);
            var hoverSurface=InterfaceSurface(hover,focusColor);
            var pressedSurface=InterfaceSurface(UiPalette.Orange,UiPalette.Orange);
            // Paper controls are lifted off the panel with a shadow; the dark shell keeps its flat look.
            if(light){AddLift(normalSurface);AddLift(hoverSurface,4,.2f);AddLift(pressedSurface,2,.24f);}
            theme.SetStylebox("normal",type,normalSurface);
            theme.SetStylebox("hover",type,hoverSurface);
            theme.SetStylebox("pressed",type,pressedSurface);
            theme.SetStylebox("disabled",type,InterfaceSurface(surface,border));
            theme.SetStylebox("focus",type,InterfaceSurface("00000000",focusColor));
            theme.SetColor("font_color",type,new Color(text));
            theme.SetColor("font_hover_color",type,new Color(text));
            theme.SetColor("font_pressed_color",type,new Color(UiPalette.Ink));
            theme.SetColor("font_focus_color",type,new Color(text));
            theme.SetColor("font_disabled_color",type,new Color(secondary));
            theme.SetColor("icon_normal_color",type,new Color(text));
            theme.SetColor("icon_hover_color",type,new Color(text));
            theme.SetColor("icon_pressed_color",type,new Color(UiPalette.Ink));
        }
        theme.SetStylebox("panel","PopupMenu",InterfaceSurface(surface,border,7));
        theme.SetStylebox("hover","PopupMenu",InterfaceSurface(hover,focusColor,3));
        theme.SetColor("font_color","PopupMenu",new Color(text));
        theme.SetColor("font_hover_color","PopupMenu",new Color(text));
        theme.SetColor("font_disabled_color","PopupMenu",new Color(secondary));
        theme.SetStylebox("panel","TooltipPanel",InterfaceSurface(surface,border,5));
        theme.SetFontSize("font_size","TooltipLabel",12);
        theme.SetColor("font_color","TooltipLabel",new Color(text));
        var panelSurface=InterfaceSurface(surface,border,7);
        // A modal sits over the battlefield, so it gets a shadow in both palettes rather than only on paper.
        if(!light){panelSurface.ShadowColor=new Color(0,0,0,.45f);panelSurface.ShadowSize=14;panelSurface.ShadowOffset=new Vector2(0,4);}
        // The sidebar keeps its flat fill but casts a soft edge onto the battlefield, so the column reads as a
        // raised surface rather than a rectangle painted over the map.
        if(light){panelSurface.ShadowColor=new Color(0,0,0,.22f);panelSurface.ShadowSize=10;panelSurface.ShadowOffset=new Vector2(-4,0);}
        theme.SetStylebox("panel","Panel",panelSurface);
        theme.SetStylebox("panel","AcceptDialog",InterfaceSurface(surface,border,7));
        foreach(var type in new[]{"LineEdit","TextEdit"})
        {
            theme.SetStylebox("normal",type,InterfaceSurface(raised,border));
            theme.SetStylebox("focus",type,InterfaceSurface("00000000",focusColor));
            theme.SetStylebox("read_only",type,InterfaceSurface(surface,border));
            theme.SetColor("font_color",type,new Color(text));
            theme.SetColor("font_placeholder_color",type,new Color(secondary));
            theme.SetColor("caret_color",type,new Color(focusColor));
            theme.SetColor("selection_color",type,new Color(light?"addce4":"225b66"));
        }
        theme.SetStylebox("scroll","VScrollBar",InterfaceSurface(surface,surface,3));
        foreach(var state in new[]{"grabber","grabber_highlight","grabber_pressed"})
            theme.SetStylebox(state,"VScrollBar",InterfaceSurface(state=="grabber"?border:focusColor,border,3));
        foreach(var state in new[]{"scroll","grabber","grabber_highlight","grabber_pressed"})
        {
            var style=(StyleBoxFlat)theme.GetStylebox(state,"VScrollBar");
            style.ContentMarginLeft=style.ContentMarginRight=3;
        }
        foreach(var state in new[]{"slider","grabber_area","grabber_area_highlight"})
        {
            var track=InterfaceSurface(state=="slider"?border:focusColor,"00000000",2);
            track.BorderWidthLeft=track.BorderWidthRight=track.BorderWidthTop=track.BorderWidthBottom=0;
            track.ContentMarginTop=track.ContentMarginBottom=2;
            theme.SetStylebox(state,"HSlider",track);
        }
        if(Loc.Theme?.DefaultFont is { } localeFont)theme.DefaultFont=localeFont;
        return theme;
    }
    // The shell theme is dark and the sidebar is paper, so a control that visually sits in the sidebar column
    // but is parented to the root would otherwise render in the shell's palette. This gives such a control the
    // paper surface explicitly. Parentage is not changed: only the look is made consistent.
    private void StyleSidebarAction(Button button)
    {
        if(!paperBattleHud){button.Theme=CreateInterfaceTheme();return;}
        button.AddThemeStyleboxOverride("normal",InterfaceSurface(UiPalette.PaperRaised,"9c7961",6));
        button.AddThemeStyleboxOverride("hover",InterfaceSurface("f8d6ad",UiPalette.Orange,6));
        button.AddThemeStyleboxOverride("pressed",InterfaceSurface(UiPalette.Orange,UiPalette.Orange,6));
        button.AddThemeStyleboxOverride("disabled",InterfaceSurface(UiPalette.Paper,"cbb69f",6));
        button.AddThemeColorOverride("font_color",new Color(UiPalette.Ink));
        button.AddThemeColorOverride("font_hover_color",new Color(UiPalette.Ink));
        button.AddThemeColorOverride("font_pressed_color",new Color(UiPalette.Ink));
        button.AddThemeColorOverride("font_focus_color",new Color(UiPalette.Ink));
        button.AddThemeColorOverride("font_disabled_color",new Color(UiPalette.PaperMuted));
    }
    // Depth for the paper surfaces: a hairline highlight on top reads as a lit edge, and a small shadow lifts a
    // control or a card off the panel instead of leaving it as an outlined rectangle.
    private static void AddLift(StyleBoxFlat style,int shadowSize=3,float alpha=.16f)
    {
        style.ShadowColor=new Color(0,0,0,alpha);
        style.ShadowSize=shadowSize;
        style.ShadowOffset=new Vector2(0,1);
    }
    private static void StylePrimaryAction(Button button)
    {
        button.AddThemeStyleboxOverride("normal",InterfaceSurface(UiPalette.Orange,"b54f1e",6));
        button.AddThemeStyleboxOverride("hover",InterfaceSurface("ffa15f","a4481c",6));
        button.AddThemeStyleboxOverride("pressed",InterfaceSurface("f18a48","a4481c",6));
        // The primary action stays visibly primary when it is unavailable: the theme's default disabled surface
        // is the same paper as everything else, which made START SKIRMISH look like every other row until a map
        // was chosen.
        var disabled=InterfaceSurface("d8a986","b98a63",6);
        button.AddThemeStyleboxOverride("disabled",disabled);
        button.AddThemeColorOverride("font_disabled_color",new Color("6b5546"));
        foreach(var state in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color"})
            button.AddThemeColorOverride(state,new Color(UiPalette.Ink));
    }
}
