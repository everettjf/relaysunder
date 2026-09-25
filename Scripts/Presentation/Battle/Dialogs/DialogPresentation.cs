// DialogPresentation.cs — 统一弹窗主题和引擎确认、取消按钮的排列。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：CreateDialogTheme、AlignDialogActions。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：统一弹窗主题和引擎确认、取消按钮的排列；与同名 partial 类型共享状态。
public partial class Main
{
    private static Theme CreateDialogTheme()
    {
        var theme=CreateInterfaceTheme(true);theme.DefaultFontSize=14;
        var panel=InterfaceSurface(UiPalette.Paper,UiPalette.PaperBorder,8);
        panel.ContentMarginLeft=panel.ContentMarginRight=24;
        panel.ContentMarginTop=panel.ContentMarginBottom=20;
        theme.SetStylebox("panel","AcceptDialog",panel);
        theme.SetConstant("buttons_min_height","AcceptDialog",38);
        theme.SetConstant("buttons_min_width","AcceptDialog",144);
        theme.SetConstant("buttons_separation","AcceptDialog",20);
        theme.SetConstant("separation","VBoxContainer",8);
        theme.SetConstant("separation","HBoxContainer",8);
        var frame=InterfaceSurface(UiPalette.PaperRaised,UiPalette.PaperBorder,8);
        frame.ExpandMarginTop=36;frame.ExpandMarginLeft=frame.ExpandMarginRight=frame.ExpandMarginBottom=1;
        frame.ShadowColor=new Color(0,0,0,.35f);frame.ShadowSize=12;
        theme.SetStylebox("embedded_border","Window",frame);
        theme.SetStylebox("embedded_unfocused_border","Window",frame);
        theme.SetColor("title_color","Window",new Color(UiPalette.Ink));
        theme.SetFontSize("title_font_size","Window",16);
        // Godot's default close icons are white. Preserve their alpha/shape while tinting
        // them for the paper title bar; the resulting texture belongs to this UI theme.
        foreach(var name in new[]{"close","close_pressed"})
        {
            using var image=ThemeDB.GetDefaultTheme().GetIcon(name,"Window").GetImage();
            image.Convert(Image.Format.Rgba8);
            var tint=new Color(UiPalette.Ink);
            for(int y=0;y<image.GetHeight();y++)
                for(int x=0;x<image.GetWidth();x++)
                    image.SetPixel(x,y,new Color(tint,image.GetPixel(x,y).A));
            theme.SetIcon(name,"Window",ImageTexture.CreateFromImage(image));
        }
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
