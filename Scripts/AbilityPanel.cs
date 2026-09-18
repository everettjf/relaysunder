using Godot;
namespace SignalFront;
// The field powers - support, storm, warhead, chrono, field emitter, transport unload - used to be six 300-pixel
// buttons lying across the top of the battlefield, unaligned with anything. They now live in one compact panel
// under the minimap, aligned with it and using its slate colour, as a left-aligned list of rows.
//
// Slots are fixed per ability rather than packed: a row never moves when another ability becomes available or
// unavailable, and the panel is only as tall as the last available slot. Layout is owned by
// ApplyResponsiveLayout, which is the single place positions are decided.
public partial class Main
{
    private ColorRect? abilityPanel;
    private Label? abilityTitle;
    private bool abilityRowsStyled;
    private const float AbilityPanelX=22f,AbilityPanelTop=240f,AbilityPanelWidth=156f;
    // The header is 30 rather than its nominal 14: a Label in this theme takes its height from the font, and at
    // 9 px that is 23, which the audit caught pressing into the first row.
    private const float AbilityRowHeight=20f,AbilityRowGap=3f,AbilityHeaderHeight=30f;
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
    private void LayoutAbilityPanel()
    {
        if(abilityPanel==null||abilityTitle==null)return;
        var powers=new Button?[]{supportButton,stormButton,warheadButton,chronoButton,fieldButton,transportButton};
        int lastAvailable=-1;
        for(int slot=0;slot<powers.Length;slot++)
        {
            var button=powers[slot];
            if(button==null)continue;
            button.Position=new(AbilityPanelX+4,AbilityPanelTop+AbilityHeaderHeight+slot*(AbilityRowHeight+AbilityRowGap));
            button.Size=new(AbilityPanelWidth-8,AbilityRowHeight);
            if(!abilityRowsStyled)
            {
                button.Alignment=HorizontalAlignment.Left;
                button.AddThemeFontSizeOverride("font_size",10);
            }
            if(button.Visible)lastAvailable=slot;
        }
        abilityRowsStyled=true;
        bool shown=lastAvailable>=0;
        abilityPanel.Visible=shown;abilityTitle.Visible=shown;
        if(shown)abilityPanel.Size=new(AbilityPanelWidth,AbilityHeaderHeight+(lastAvailable+1)*(AbilityRowHeight+AbilityRowGap)+4);
    }
}
