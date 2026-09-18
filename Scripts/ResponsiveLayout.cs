using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private Vector2 ScreenSize=>GetViewportRect().Size;
    private float BattleRight=>ScreenSize.X-300;
    private float BattleBottom=>ScreenSize.Y;
    private void ApplyResponsiveLayout()
    {
        if(sidebar==null||bottomHud==null)return;
        var size=ScreenSize;
        // The right column is deliberately compact: a 12 px margin, a 268 px content width, 26 px tabs and 24 px
        // command buttons, so the catalog gets the height instead of the chrome around it. Every position below
        // is measured from the bottom edge, which keeps the commands next to the player's hand on any window.
        const float pad=12,content=268,row=24;
        ui.Size=size;sidebar.Position=new(size.X-292,0);sidebar.Size=new(292,size.Y);
        bottomHud.Visible=false;
        details.Size=new(bottomHud.Size.X-28,46);feed.Size=new(bottomHud.Size.X-28,35);
        // The header is a 3-line readout, so it needs 50 px before the hint line starts.
        // The title box ends at 34 and the resource readout is three lines tall (the label grows to its text),
        // so the header block owns the first 95 px and nothing else may start inside it.
        // The Menu button occupies the top-right corner of the column (x 219..274), so the readout stops short
        // of it: the two boxes overlapped in every earlier layout and nothing checked across their parents.
        hud.Position=new(pad,36);hud.Size=new(201,57);
        economyHint.Position=new(pad,98);
        buildModeButton.Position=new(pad,122);trainModeButton.Position=new(pad+137,122);
        buildTab.Position=new(pad,152);trainTab.Position=new(pad,152);
        feed.Position=new(pad,size.Y-24);feed.Size=new(content,16);
        feed.AddThemeFontSizeOverride("font_size",9);feed.MaxLinesVisible=1;
        feed.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        network.Visible=false;
        // The AI monitor and the manual are two of the four command rows rather than floating over the column.
        if(fieldManualButton!=null){fieldManualButton.Position=new(size.X-pad-131,size.Y-134);fieldManualButton.Size=new(131,row);}
        if(aiStatusButton!=null){aiStatusButton.Position=new(size.X-pad-131,size.Y-78);aiStatusButton.Size=new(131,row);}
        if(aiPanel!=null)aiPanel.Position=(size-aiPanel.Size)*.5f;
        if(menu!=null){menu.Size=new(MenuWidth,MenuHeight);PlaceMenu();}
        if(result!=null)result.Position=(size-result.Size)*.5f;
        if(debriefShade!=null){debriefShade.Size=size;debriefShade.Visible=result?.Visible==true;}
        foreach(var overlay in new[]{audioSettings,fieldManual,mapPicker,replayBrowser,replayOrdersPanel,replayDiagnosticsPanel,replayComparisonPanel,replayDiffPanel})
        {
            if(overlay==null)continue;overlay.Size=size;
            var box=overlay.GetChildren().OfType<Control>().FirstOrDefault();
            if(box!=null)box.Position=(size-box.Size)*.5f;
        }
        // The catalog takes every pixel between the tabs and the command block: on a 960-tall window that is
        // seven rows, so fourteen buildings are visible without scrolling where five rows fitted before.
        float catalogHeight=Mathf.Max(220,size.Y-360);
        buildTab.Size=new(content,catalogHeight);trainTab.Size=new(content,catalogHeight);
        foreach(var tab in new[]{buildTab,trainTab})
        {
            var scroll=tab.GetChildren().OfType<ScrollContainer>().First();
            scroll.Size=new(content,tab==buildTab?catalogHeight-4:catalogHeight-52);
        }
        queueInfo.Position=new(4,catalogHeight-46);
        // Both labels take their height from their text, so the caption needs more clearance than its 16 px
        // nominal box: at 9 px type it grows to 23 and used to overlap the help line by three pixels.
        selectionCaption.Position=new(pad,size.Y-202);selectionHelp.Position=new(pad,size.Y-176);
        selectionHelp.Size=new(content,36);
        foreach(var button in new[]{aiControlButton,holdControlButton,repairControlButton,salvageControlButton})
            button.Position=new(button.Position.X,size.Y-134);
        foreach(var button in new[]{unitAiLevelButton,retreatPolicyButton,cancelControlButton})
            button.Position=new(button.Position.X,size.Y-106);
        armyControlButton.Position=new(pad,size.Y-50);
        if(network!=null)network.Position=new(pad,size.Y-26);
        LayoutAbilityPanel();
    }
}
