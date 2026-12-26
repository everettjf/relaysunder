// ResponsiveLayout.cs — 在窗口尺寸变化时重新安排战斗界面。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ApplyResponsiveLayout。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：在窗口尺寸变化时重新安排战斗界面；与同名 partial 类型共享状态。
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
        const float pad=12,content=268;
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
        readyStructureButton.Position=new(pad,98);
        readyStructureButton.Size=new(content,24);
        var sections=new[]{buildModeButton,defenseModeButton,infantryModeButton,trainModeButton};
        for(int i=0;i<sections.Length;i++){sections[i].Position=new(pad+i*68,374);sections[i].Size=new(64,28);sections[i].AddThemeFontSizeOverride("font_size",10);}
        buildTab.Position=new(pad,410);trainTab.Position=new(pad,410);
        radarLayer.Size=size;radarLayer.Visible=running;radarLayer.QueueRedraw();
        bool teaching = tutorial is { Complete:false };
        economyHint.Visible=!teaching;
        feed.Position=teaching ? new(pad,size.Y-92) : new(pad,size.Y-24);
        feed.Size=teaching ? new(Mathf.Min(520,BattleRight-24),80) : new(content,16);
        feed.AddThemeFontSizeOverride("font_size",teaching?15:9);
        feed.MaxLinesVisible=teaching?-1:1;
        feed.AutowrapMode=teaching?TextServer.AutowrapMode.WordSmart:TextServer.AutowrapMode.Off;
        feed.TextOverrunBehavior=teaching?TextServer.OverrunBehavior.NoTrimming:TextServer.OverrunBehavior.TrimEllipsis;
        network.Visible=false;
        // Secondary tools live in the battle menu, never over contextual commands.
        if(fieldManualButton!=null)fieldManualButton.Visible=false;
        if(aiStatusButton!=null)aiStatusButton.Visible=false;
        if(aiPanel!=null)aiPanel.Position=(size-aiPanel.Size)*.5f;
        if(menu!=null){menu.Size=new(MenuWidth,MenuHeight);PlaceMenu();}
        if(result!=null)result.Position=(size-result.Size)*.5f;
        if(debriefShade!=null){debriefShade.Size=size;debriefShade.Visible=result?.Visible==true;}
        foreach(var overlay in new[]{audioSettings,fieldManual,mapPicker,campaignMenu,replayBrowser,replayOrdersPanel,replayDiagnosticsPanel,replayComparisonPanel,replayDiffPanel})
        {
            if(overlay==null)continue;overlay.Size=size;
            var box=overlay.GetChildren().OfType<Control>().FirstOrDefault();
            if(box!=null)box.Position=(size-box.Size)*.5f;
        }
        // Keep the catalog above the compact contextual command block.
        float catalogHeight=Mathf.Max(150,size.Y-642);
        buildTab.Size=new(content,catalogHeight);trainTab.Size=new(content,catalogHeight);
        foreach(var tab in new[]{buildTab,trainTab})
        {
            var scroll=tab.GetChildren().OfType<ScrollContainer>().First();
            scroll.Size=new(content,tab==buildTab?catalogHeight-4:catalogHeight-80);
        }
        queueInfo.Position=new(4,catalogHeight-76);queueInfo.Size=new(260,48);
        locateProductionButton.Position=new(4,catalogHeight-26);locateProductionButton.Size=new(126,24);
        cancelQueueButton.Position=new(136,catalogHeight-26);cancelQueueButton.Size=new(128,24);
        selectionCaption.Position=new(pad,size.Y-230);selectionHelp.Position=new(pad,size.Y-206);
        selectionHelp.Size=new(content,36);
        controlState.Position=new(pad,size.Y-168);controlState.Size=new(content,16);
        var commands=new[]{moveControlButton,attackControlButton,stopControlButton,guardControlButton,deployControlButton,scatterControlButton};
        for(int i=0;i<commands.Length;i++)
        {commands[i].Position=new(pad+(i%3)*91,size.Y-146+(i/3)*30);commands[i].AddThemeFontSizeOverride("font_size",10);}
        repairControlButton.Position=new(pad,size.Y-146);salvageControlButton.Position=new(pad+137,size.Y-146);
        cancelControlButton.Position=new(pad,size.Y-120);
        evacuateOfficeButton.Position=new(pad,size.Y-146);
        aiControlButton.Position=new(pad,size.Y-86);strategyButton.Position=new(pad+137,size.Y-86);
        strategyPanel.Position=new(size.X-280,size.Y-334);
        armyControlButton.Position=new(pad,size.Y-50);
        if(network!=null)network.Position=new(pad,size.Y-26);
        LayoutAbilityPanel();
    }
}
