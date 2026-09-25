// FieldManual.cs — 构建游戏手册的分页界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupFieldManual、ShowManualPage、ToggleFieldManual。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;

// 本分文件负责：构建游戏手册的分页界面；与同名 partial 类型共享状态。
public partial class Main
{
    private Control fieldManual=null!;
    private Button fieldManualButton=null!;
    private RichTextLabel manualText=null!;
    private bool manualWasPaused;
    private readonly Button[] manualTabs=new Button[6];

    private void SetupFieldManual()
    {
        fieldManualButton=ButtonAt(ui,"Field manual [F1]",new(810,98),new(165,32),ToggleFieldManual);
        StyleSidebarAction(fieldManualButton);
        fieldManual=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.9f),Visible=false};ui.AddChild(fieldManual);
        var box=Panel(fieldManual,new(95,100),new(1180,600),new Color(UiPalette.Paper));
        // 880 wide, not 900: the Unit encyclopedia button starts at x=920 in the same row and the two boxes used to
        // overlap by ten pixels, which the dialog row check found.
        LabelAt(box,"FIELD MANUAL",new(30,20),new(880,40),28);
        var names=new[]{"Getting started","Ground & bases","Air & sea","Missiles","Unit AI","Replays & review"};
        for(int i=0;i<names.Length;i++)
        {
            int page=i;var tab=ButtonAt(box,names[i],new(24+i*190,76),new(182,36),()=>ShowManualPage(page));
            tab.ToggleMode=true;manualTabs[i]=tab;
        }
        manualText=new RichTextLabel{Position=new(24,132),Size=new(1130,390),BbcodeEnabled=true,ScrollActive=true};
        manualText.AddThemeFontSizeOverride("normal_font_size",16);manualText.AddThemeFontSizeOverride("bold_font_size",16);manualText.AddThemeColorOverride("default_color",new Color(UiPalette.Ink));manualText.AddThemeConstantOverride("line_separation",3);box.AddChild(manualText);
        SetupEncyclopedia(box);
        ButtonAt(box,"Close [F1 / Esc]",new(24,540),new(1130,38),ToggleFieldManual);ShowManualPage(0);
    }
    private void ShowManualPage(int page)
    {
        if(encyclopedia!=null)encyclopedia.Visible=false;manualText.Visible=true;
        // Opening the manual counts as having seen the review tip.
        if(page==5&&!SavedManualTipSeen){SavedManualTipSeen=true;SaveSessionSettings();}
        Loc.Bind(manualText,FieldManualContent.Pages[page]);manualText.ScrollToLine(0);
        for(int i=0;i<manualTabs.Length;i++)manualTabs[i].SetPressedNoSignal(i==page);
    }
    private void ToggleFieldManual()
    {
        if(audioSettings.Visible)return;
        if(fieldManual.Visible){fieldManual.Visible=false;paused=manualWasPaused;return;}
        dragging=false;panningBattle=false;minimapDragging=minimapRightHeld=false;
        if(encyclopedia?.Visible==true)OpenEncyclopedia();
        manualWasPaused=paused;if(running)paused=true;fieldManual.Visible=true;fieldManual.MoveToFront();
    }
}
