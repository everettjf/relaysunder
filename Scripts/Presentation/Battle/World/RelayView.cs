// RelayView.cs — 绘制中继站、占领反馈和加时提示。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawOvertimeBanner、DrawRelay。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制中继站、占领反馈和加时提示；与同名 partial 类型共享状态。
public partial class Main
{
    // The overtime threshold has to be visible before it arrives, otherwise it is exactly the
    // invisible defeat timer the design forbids. The banner carries the countdown, then the live
    // state and who is protected by the relay.
    private void DrawOvertimeBanner()
    {
        if(!running||drillMode||tutorial!=null||sim.Mission!=null||!sim.OvertimeAnnounced)return;
        bool active=sim.OvertimeActive;
        var color=active?new Color("ff8f6a"):new Color("e7b967");
        string headline=active?Loc.T(sim.OvertimeLocksCoreRepair?"RELAY OVERTIME · NO CORE REPAIRS":"RELAY OVERTIME"):Loc.F("RELAY OVERTIME IN {0}s",(int)Math.Max(0,Simulation.OvertimeSeconds-sim.Time));
        string detail=active
            ?(sim.RelayOwner<0?Loc.T("Relay unclaimed: every core is taking damage")
                :Loc.F("Relay held by {0}: other cores are taking damage",sim.RelayOwner==LocalOwner&&!IsParticipantSpectator?Loc.T("you"):IsParticipantSpectator?Loc.F("Team {0}",sim.RelayOwner+1):sim.AreAllied(LocalOwner,sim.RelayOwner)?Loc.T("your ally"):Loc.T("the enemy")))
            :Loc.T("Hold the relay or your core will be bombarded");
        var size=new Vector2(520,52);
        var origin=new Vector2((ScreenSize.X-size.X)*.5f,86);
        DrawRect(new Rect2(origin,size),new Color(UiPalette.Panel,.9f));
        DrawRect(new Rect2(origin,new Vector2(size.X,2)),color);
        void CenterText(string text,float y,int point,Color ink)
        {
            float width=font.GetStringSize(text,HorizontalAlignment.Left,-1,point).X;
            DrawString(font,new Vector2(origin.X+(size.X-width)*.5f,y),text,HorizontalAlignment.Left,-1,point,ink);
        }
        CenterText(headline,origin.Y+22,14,color);
        CenterText(detail,origin.Y+40,11,new Color(UiPalette.Muted));
    }
    private bool RelayHit(Vector2 point)=>new Rect2(Project(sim.RelayPosition)+new Vector2(-23,-44)*camera.Zoom,new Vector2(46,63)*camera.Zoom).HasPoint(point);
    private void DrawRelay()
    {
        if(!running||drillMode)return;
        var p=Project(sim.RelayPosition);var color=sim.RelayOwner>=0?ParticipantColor(sim.RelayOwner):muted;
        var signal=sim.RelayContested?new Color("e7b967"):sim.RelayCapturing>=0?ParticipantColor(sim.RelayCapturing):color;
        Diamond(p+new Vector2(0,2),23,14,new Color("202c39"));
        Diamond(p,21,12,new Color("526779"));
        Diamond(p+new Vector2(0,-2),16,9,new Color("263748"));
        DrawMultiline(new[]{p+new Vector2(-16,0),p+new Vector2(-7,5),p+new Vector2(7,5),p+new Vector2(16,0)},signal,2,true);
        DrawColoredPolygon(new[]{p+new Vector2(-7,-3),p+new Vector2(-5,-23),p+new Vector2(0,-28),p+new Vector2(6,-23),p+new Vector2(8,-3),p+new Vector2(0,2)},new Color("758b9c"));
        DrawColoredPolygon(new[]{p+new Vector2(0,-28),p+new Vector2(6,-23),p+new Vector2(8,-3),p+new Vector2(0,2)},new Color("394f63"));
        DrawLine(p+new Vector2(-2,-7),p+new Vector2(-2,-20),signal,2,true);
        DrawLine(p+new Vector2(0,-22),p+new Vector2(0,-34),new Color("bacbd7"),2,true);
        var emitter=p+new Vector2(0,-33);
        DrawArc(emitter,9,.15f,Mathf.Pi-.15f,16,signal,2,true);
        DrawArc(emitter,9,Mathf.Pi+.15f,Mathf.Tau-.15f,16,signal,2,true);
        DrawCircle(emitter,3,signal.Lightened(.3f));
        if(sim.RelayCapturing>=0)
        {
            DrawRect(new Rect2(p+new Vector2(-18,16),new(36,3)),new Color("263748"));
            DrawRect(new Rect2(p+new Vector2(-18,16),new(36*Mathf.Clamp(sim.RelayProgress/8,0,1),3)),signal);
        }
        string label=sim.RelayContested?"CONTESTED":sim.RelayCapturing>=0?$"CAPTURING {sim.RelayProgress/8*100:F0}%":sim.RelayOwner<0?"RELAY / INFANTRY CAPTURE":sim.RelayOwner==ViewOwner?"RELAY / ALLIED":"RELAY / ENEMY";
        bool inspect=RelayHit(GetViewport().GetMousePosition())||
            selected.Any(id=>sim.Get(id) is { Action: "capture" });
        if(inspect||sim.RelayContested||sim.RelayCapturing>=0)
            WorldLabel(p+new Vector2(0,25),label,12,signal,p);

    }
}
