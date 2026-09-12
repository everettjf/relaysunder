using Godot;
namespace SignalFront;
public partial class Main
{
    private static StyleBoxFlat InterfaceSurface(string fill,string border,int radius=5)
        =>new(){BgColor=new Color(fill),BorderColor=new Color(border),
            BorderWidthLeft=1,BorderWidthRight=1,BorderWidthTop=1,BorderWidthBottom=1,
            CornerRadiusTopLeft=radius,CornerRadiusTopRight=radius,CornerRadiusBottomLeft=radius,CornerRadiusBottomRight=radius,
            ContentMarginLeft=8,ContentMarginRight=8,ContentMarginTop=3,ContentMarginBottom=3};
    private static Theme CreateInterfaceTheme()
    {
        var theme=new Theme{DefaultFontSize=11};
        foreach(var type in new[]{"Button","OptionButton","MenuButton"})
        {
            theme.SetStylebox("normal",type,InterfaceSurface("202732","2b3442"));
            theme.SetStylebox("hover",type,InterfaceSurface("2d394b","617a9c"));
            theme.SetStylebox("pressed",type,InterfaceSurface("1c3049","91bcf3"));
            theme.SetStylebox("disabled",type,InterfaceSurface("1a202b","293240"));
            var focus=InterfaceSurface("00000000","91bcf3");theme.SetStylebox("focus",type,focus);
            theme.SetColor("font_color",type,new Color("dce4ef"));
            theme.SetColor("font_hover_color",type,new Color("ffffff"));
            theme.SetColor("font_pressed_color",type,new Color("b8d8ff"));
            theme.SetColor("font_disabled_color",type,new Color("748093"));
        }
        theme.SetStylebox("panel","PopupMenu",InterfaceSurface("171e29","43516a",7));
        theme.SetStylebox("hover","PopupMenu",InterfaceSurface("2c3c52","2c3c52",3));
        theme.SetColor("font_color","PopupMenu",new Color("dce4ef"));
        theme.SetStylebox("panel","TooltipPanel",InterfaceSurface("202a39","566b88",5));
        theme.SetFontSize("font_size","TooltipLabel",12);
        theme.SetColor("font_color","TooltipLabel",new Color("e3eaf4"));
        theme.SetStylebox("scroll","VScrollBar",InterfaceSurface("171d27","171d27",3));
        foreach(var state in new[]{"grabber","grabber_highlight","grabber_pressed"})
            theme.SetStylebox(state,"VScrollBar",InterfaceSurface(state=="grabber"?"45536a":"7896bc","45536a",3));
        foreach(var state in new[]{"scroll","grabber","grabber_highlight","grabber_pressed"})
        {
            var style=(StyleBoxFlat)theme.GetStylebox(state,"VScrollBar");
            style.ContentMarginLeft=style.ContentMarginRight=3;
        }
        foreach(var state in new[]{"slider","grabber_area","grabber_area_highlight"})
        {
            var track=InterfaceSurface(state=="slider"?"293445":"779bcb","00000000",2);
            track.BorderWidthLeft=track.BorderWidthRight=track.BorderWidthTop=track.BorderWidthBottom=0;
            track.ContentMarginTop=track.ContentMarginBottom=2;
            theme.SetStylebox(state,"HSlider",track);
        }
        // The bundled face covers Latin and CJK alike, so the interface can switch language without swapping
        // themes; if the face is missing we keep Godot's fallback and Chinese draws as empty boxes.
        if(Loc.Theme?.DefaultFont is { } localeFont)theme.DefaultFont=localeFont;
        return theme;
    }
}
