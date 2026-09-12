using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private Vector2 ScreenSize=>GetViewportRect().Size;
    private float BattleRight=>ScreenSize.X-300;
    private float BattleBottom=>ScreenSize.Y-124;
    private void ApplyResponsiveLayout()
    {
        if(sidebar==null||bottomHud==null)return;
        var size=ScreenSize;
        ui.Size=size;sidebar.Position=new(size.X-292,0);sidebar.Size=new(292,size.Y);
        bottomHud.Position=new(20,size.Y-120);bottomHud.Size=new(BattleRight-36,107);
        details.Size=new(bottomHud.Size.X-28,46);feed.Size=new(bottomHud.Size.X-28,35);
        hud.Size=new(BattleRight-48,48);
        if(fieldManualButton!=null){fieldManualButton.Position=new(BattleRight-170,98);fieldManualButton.Size=new(150,30);}
        if(aiStatusButton!=null){aiStatusButton.Position=new(BattleRight-354,98);aiStatusButton.Size=new(170,30);}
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
        // Extend the catalog on taller displays while keeping commands near the footer.
        float extra=Mathf.Max(0,size.Y-800);
        foreach(var tab in new[]{buildTab,trainTab})
        {
            tab.Size=new(256,390+extra);
            var scroll=tab.GetChildren().OfType<ScrollContainer>().First();
            scroll.Size=new(256,(tab==buildTab?386:326)+extra);
        }
        queueInfo.Position=new(4,334+extra);
        selectionCaption.Position=new(18,578+extra);selectionHelp.Position=new(18,614+extra);
        foreach(var button in new[]{aiControlButton,holdControlButton,repairControlButton,salvageControlButton})
            button.Position=new(button.Position.X,610+extra);
        foreach(var button in new[]{unitAiLevelButton,retreatPolicyButton,cancelControlButton})
            button.Position=new(button.Position.X,649+extra);
        armyControlButton.Position=new(18,710+extra);
        if(network!=null)network.Position=new(18,size.Y-48);
    }
}
