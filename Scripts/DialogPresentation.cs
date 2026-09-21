using Godot;
namespace SignalFront;
public partial class Main
{
    private static Theme CreateDialogTheme()
    {
        var theme=CreateInterfaceTheme();theme.DefaultFontSize=14;
        var panel=InterfaceSurface(UiPalette.Surface,UiPalette.Border,8);
        panel.ContentMarginLeft=panel.ContentMarginRight=24;
        panel.ContentMarginTop=panel.ContentMarginBottom=20;
        theme.SetStylebox("panel","AcceptDialog",panel);
        theme.SetConstant("buttons_min_height","AcceptDialog",38);
        theme.SetConstant("buttons_min_width","AcceptDialog",144);
        theme.SetConstant("buttons_separation","AcceptDialog",20);
        theme.SetConstant("separation","VBoxContainer",8);
        theme.SetConstant("separation","HBoxContainer",8);
        var frame=InterfaceSurface(UiPalette.Raised,UiPalette.Border,8);
        frame.ExpandMarginTop=36;frame.ExpandMarginLeft=frame.ExpandMarginRight=frame.ExpandMarginBottom=1;
        frame.ShadowColor=new Color(0,0,0,.35f);frame.ShadowSize=12;
        theme.SetStylebox("embedded_border","Window",frame);
        theme.SetStylebox("embedded_unfocused_border","Window",frame);
        theme.SetColor("title_color","Window",new Color(UiPalette.Text));
        theme.SetFontSize("title_font_size","Window",16);
        return theme;
    }
    private static void AlignDialogActions(AcceptDialog dialog)
    {
        // Keep the engine's confirmation/cancel buttons and signals; only lay out their row.
        var row=(HBoxContainer)dialog.GetOkButton().GetParent();
        row.Alignment=BoxContainer.AlignmentMode.End;
        row.AddThemeConstantOverride("separation",12);
        void Layout()
        {
            foreach(var child in row.GetChildren(true))
                if(child is Control spacer&&child is not BaseButton)spacer.Hide();
        }
        Layout();
        // AcceptDialog shows its button-bound spacers again when the window opens.
        dialog.VisibilityChanged+=()=>{if(dialog.Visible)Callable.From(Layout).CallDeferred();};
    }
}
