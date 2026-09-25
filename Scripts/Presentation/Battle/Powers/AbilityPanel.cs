// AbilityPanel.cs — 排列小地图下方的技能按钮与固定槽位。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupAbilityPanel、LayoutAbilityPanel。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// Fixed two-column ability slots sit below the radar in the production sidebar.
public partial class Main
{
    private ColorRect? abilityPanel;
    private Label? abilityTitle;
    private bool abilityRowsStyled;
    private float AbilityPanelX=>ScreenSize.X-280;
    private const float AbilityPanelTop=286f,AbilityPanelWidth=268f;
    private const float AbilityRowHeight=24f,AbilityRowGap=4f,AbilityHeaderHeight=0f;
    private void SetupAbilityPanel()
    {
        abilityPanel=new ColorRect{Position=new(AbilityPanelX,AbilityPanelTop),Size=new(AbilityPanelWidth,AbilityHeaderHeight),
            Color=new Color("202732"),Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(abilityPanel);
        // Parented to the root so it draws over the panel; the ability buttons are created after this and draw
        // over both.
        abilityTitle=LabelAt(ui,"FIELD POWERS",new(AbilityPanelX+6,AbilityPanelTop+5),new(AbilityPanelWidth-12,14),9,new Color("9fb3c4"));
        abilityTitle.Visible=false;
        abilityTitle.MouseFilter=Control.MouseFilterEnum.Ignore;
    }
    private void LayoutAbilityPanel(bool refreshText=false)
    {
        if(abilityPanel==null||abilityTitle==null)return;
        var powers=new Button?[]{supportButton,stormButton,warheadButton,chronoButton,fieldButton,transportButton};
        int lastAvailable=-1;
        for(int slot=0;slot<powers.Length;slot++)
        {
            var button=powers[slot];
            if(button==null)continue;
            button.Position=new(AbilityPanelX+(slot%2)*137,AbilityPanelTop+(slot/2)*(AbilityRowHeight+AbilityRowGap));
            button.Size=new(131,AbilityRowHeight);
            button.ClipText=true;
            if(refreshText)
            {
                button.TooltipText=button.Text;button.AccessibilityName=button.Text;
                var state=System.Text.RegularExpressions.Regex.Match(button.Text,@"\d+/\d+|\d+(?:%|s|秒)|\$\d+").Value;
                var title=slot switch{0=>"Pulse [R]",1=>"Storm [V]",2=>"Nuke [N]",3=>"Chrono [T]",4=>"Field [B]",_=>"Unload [U]"};
                button.Text=Loc.T(title)+(state.Length>0?" / "+state:!button.Disabled?" ✓":"");
            }
            if(!abilityRowsStyled)
            {
                button.Alignment=HorizontalAlignment.Left;
                button.AddThemeFontSizeOverride("font_size",10);
            }
            if(button.Visible)lastAvailable=slot;
        }
        abilityRowsStyled=true;
        bool shown=lastAvailable>=0;
        abilityPanel.Visible=false;abilityTitle.Visible=false;
        if(shown)abilityPanel.Size=new(AbilityPanelWidth,AbilityHeaderHeight+(lastAvailable+1)*(AbilityRowHeight+AbilityRowGap)+4);
    }
}
