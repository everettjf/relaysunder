using Godot;
namespace SignalFront;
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
        string hover=light?"f8d6ad":UiPalette.Hover;
        string text=light?UiPalette.Ink:UiPalette.Text;
        string secondary=light?UiPalette.PaperMuted:UiPalette.Muted;
        string focusColor=light?"006e82":UiPalette.Signal;
        string border=light?"9c7961":UiPalette.Border;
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
            theme.SetStylebox("normal",type,InterfaceSurface(raised,border));
            theme.SetStylebox("hover",type,InterfaceSurface(hover,focusColor));
            theme.SetStylebox("pressed",type,InterfaceSurface(UiPalette.Orange,UiPalette.Orange));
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
        theme.SetStylebox("panel","Panel",InterfaceSurface(surface,border,7));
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
    private static void StylePrimaryAction(Button button)
    {
        button.AddThemeStyleboxOverride("normal",InterfaceSurface(UiPalette.Orange,"b54f1e",6));
        button.AddThemeStyleboxOverride("hover",InterfaceSurface("ffa15f","a4481c",6));
        button.AddThemeStyleboxOverride("pressed",InterfaceSurface("f18a48","a4481c",6));
        foreach(var state in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color"})
            button.AddThemeColorOverride(state,new Color(UiPalette.Ink));
    }
}
