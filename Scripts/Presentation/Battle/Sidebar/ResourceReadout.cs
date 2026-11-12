// ResourceReadout.cs — 侧栏资源读数的图形化呈现：资金大号数字、电力与兵力的比例条和对局时间。
// 学习顺序：Scripts/Presentation/Battle/BattleHud.cs（UpdateHeader）→ Scripts/Presentation/Battle/Sidebar/ResponsiveLayout.cs → 当前文件。
// 使用方式：ResourceReadout 是独立控件，由 Main.UpdateResourceReadout 放在资源标签之上并喂入查询值；标签仍保留文本与提示（审计、教学与无障碍读取），
//           仅在显示标准战斗读数时被图形读数遮盖。只读 IBattleQueries 的值结果，不写模拟。
// 阅读入口：ResourceReadout._Draw、Main.UpdateResourceReadout。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;

/// <summary>Draws credits, power and army size as one glanceable block. Values are pushed by Main once per frame;
/// the control keeps no reference to the simulation.</summary>
public sealed partial class ResourceReadout : Control
{
    private int credits,demand,supply,units,unitLimit;
    private string clock="",creditsCaption="",powerCaption="",unitsCaption="";

    /// <summary>Game thread, once per frame. Redraws only when a shown value changed.</summary>
    public void Show(int credits,int demand,int supply,int units,int unitLimit,string clock,string creditsCaption,string powerCaption,string unitsCaption)
    {
        if(this.credits==credits&&this.demand==demand&&this.supply==supply&&this.units==units&&this.unitLimit==unitLimit&&this.clock==clock&&this.creditsCaption==creditsCaption)return;
        this.credits=credits;this.demand=demand;this.supply=supply;this.units=units;this.unitLimit=unitLimit;
        this.clock=clock;this.creditsCaption=creditsCaption;this.powerCaption=powerCaption;this.unitsCaption=unitsCaption;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font=GetThemeDefaultFont();
        var text=UiPalette.Foreground;var muted=UiPalette.Secondary;var accent=UiPalette.Accent;
        float width=Size.X;
        // Credits: the number the player reads most often is the largest thing in the column.
        // The dollar sign already says what it is, so the three rows fit the label's 57 px without a caption.
        DrawString(font,new(0,17),"$"+credits.ToString("N0",System.Globalization.CultureInfo.InvariantCulture),HorizontalAlignment.Left,-1,17,accent);
        DrawString(font,new(0,15),clock,HorizontalAlignment.Right,width,11,muted);
        // Power: demand against supply. Amber when nearly spent, red once demand exceeds supply (production slows).
        bool low=demand>supply;
        float load=supply<=0?(demand>0?1:0):Mathf.Clamp(demand/(float)supply,0,1);
        var powerColor=low?new Color(UiPalette.Danger):load>.85f?new Color(UiPalette.Warning):new Color("8fc98a");
        Row(font,35,powerCaption,load,powerColor,$"{demand}/{supply}",low?new Color(UiPalette.Danger):text);
        // Army: units against the limit; amber when the limit is close.
        float army=unitLimit<=0?0:Mathf.Clamp(units/(float)unitLimit,0,1);
        Row(font,51,unitsCaption,army,army>=1?new Color(UiPalette.Warning):new Color("8fb4d9"),$"{units}/{unitLimit}",text);
    }

    private void Row(Font font,float baseline,string caption,float fill,Color color,string value,Color valueColor)
    {
        const float barLeft=54,barHeight=5;
        float barRight=Size.X-58;
        DrawString(font,new(0,baseline),caption,HorizontalAlignment.Left,barLeft-4,9,UiPalette.Secondary);
        var track=new Rect2(barLeft,baseline-barHeight-1,Math.Max(10,barRight-barLeft),barHeight);
        DrawRect(track,new Color(UiPalette.Raised));
        if(fill>0)DrawRect(new Rect2(track.Position,new(track.Size.X*fill,track.Size.Y)),color);
        DrawString(font,new(barRight+6,baseline),value,HorizontalAlignment.Left,52,10,valueColor);
    }
}

// 本分文件负责：把图形读数放在资源标签之上并同步数值；与同名 partial 类型共享状态。
public partial class Main
{
    private ResourceReadout? resourceReadout;

    /// <summary>Per frame, after every writer of the resource label has run. The graphic readout covers the label
    /// only while the label shows the standard battle readout; training steps, drills and spectator text keep the
    /// plain label, which also keeps its tooltip and text for audits.</summary>
    private void UpdateResourceReadout()
    {
        if(hud==null)return;
        if(resourceReadout==null)
        {
            resourceReadout=new ResourceReadout{Name="ResourceReadout",MouseFilter=Control.MouseFilterEnum.Ignore};
            hud.GetParent().AddChild(resourceReadout);
        }
        bool standard=running&&hud.Visible&&battleHud.ShowsReadout;
        resourceReadout.Visible=standard;
        hud.SelfModulate=standard?new Color(1,1,1,0):Colors.White;
        if(!standard)return;
        resourceReadout.Position=hud.Position;resourceReadout.Size=hud.Size;
        var status=battleHud.Status;
        resourceReadout.Show((int)status.Credits,status.Demand,status.Supply,status.MobileUnits,status.UnitLimit,
            battleHud.Suspended?Loc.T("PAUSED"):$"{(int)status.Time/60:00}:{(int)status.Time%60:00}",Loc.T("CREDITS"),Loc.T("POWER"),Loc.T("UNITS"));
    }
}
