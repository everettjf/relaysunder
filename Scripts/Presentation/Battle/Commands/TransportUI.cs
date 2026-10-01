// TransportUI.cs — 把运输机装载、卸载输入转成命令，显示运输状态并反馈实际结果。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：TransportInput、UnloadSelectedTransport、TryLoadOnto、UpdateTransportButton。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：把运输机装载、卸载输入转成命令，显示运输状态并反馈实际结果；与同名 partial 类型共享状态。
public partial class Main
{
    private bool transportHintShown;
    // Right-clicking a friendly lifter with infantry selected loads them; the sidebar button or U unloads.
    private bool TransportInput(InputEvent e)
    {
        if(!running||BattleSuspended||sim.Finished||IsParticipantSpectator||replayUi.Session!=null)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.U)
        {
            UnloadSelectedTransport();
            return true;
        }
        return false;
    }
    private void UnloadSelectedTransport()
    {
        if(!running||BattleSuspended||sim.Finished||IsParticipantSpectator||replayUi.Session!=null)return;
        var lifter=sim.Units.FirstOrDefault(u=>u.Alive&&u.Team==LocalOwner&&u.Kind==Kind.Lifter&&selected.Contains(u.Id));
        if(lifter==null){PlayUnitAcknowledgement("reject");return;}
        bool accepted=battle.Commands.Execute(new UnloadTransportCommand(LocalOwner,lifter.Id),out string message);
        lastEvent=message;
        // This player command owns its response; do not also emit the generic
        // changed-Notice cue on the next audio update after successful unloading.
        if(accepted)heardNotice=sim.Notice;
        PlayUnitAcknowledgement(accepted?"order":"reject");
        UpdateTransportButton();
    }
    // Called from the order path when the player right-clicks a friendly lifter.
    // A failed attempt falls back to ordinary movement in IssueBattleOrder;
    // that final command owns failure/success audio, so this helper stays silent.
    private bool TryLoadOnto(Unit lifter)
    {
        if(!running||BattleSuspended||sim.Finished||IsParticipantSpectator||replayUi.Session!=null)return false;
        var troops=sim.Units.Where(u=>selected.Contains(u.Id)&&u.Id!=lifter.Id).ToArray();
        if(!battle.Commands.Execute(new LoadTransportCommand(LocalOwner,lifter.Id,troops.Select(u=>u.Id).ToArray()),out string message)){lastEvent=message;return false;}
        selection.ClearTargets();selected.Add(lifter.Id);
        heardNotice=sim.Notice;
        PlayUnitAcknowledgement("order");
        lastEvent=message;
        if(!transportHintShown){transportHintShown=true;lastEvent=message+" "+Loc.T("Press U to unload.");}
        return true;
    }
    private void UpdateTransportButton()
    {
        if(transportButton==null)return;
        var lifter=sim.Units.FirstOrDefault(u=>u.Alive&&u.Team==LocalOwner&&u.Kind==Kind.Lifter&&selected.Contains(u.Id));
        transportButton.Visible=running&&lifter!=null;
        if(lifter==null)return;
        transportButton.Text=Loc.F("Unload [U] / cargo {0}/{1}",lifter.Passengers.Count,Simulation.LifterCapacity);
        transportButton.Disabled=lifter.Passengers.Count==0||BattleSuspended||sim.Finished;
    }
    private Button transportButton=null!;
    private void SetupTransportButton()
    {
        transportButton=ButtonAt(ui,"Unload [U]",new(205,275),new(300,32),UnloadSelectedTransport);
        transportButton.Visible=false;
        transportButton.TooltipText=Loc.T("Right-click a friendly lifter with infantry to load them (up to four). Press U to unload them onto the nearest clear ground. A lifter is unarmed: if it is shot down the passengers are lost with it.");
    }
    // A twin-rotor airlift silhouette, with the cargo bay open while it carries troops.
    private void DrawLifter(Unit u,Vector2 p,Color color)
    {
        var body=new Color("d2c6ac");var dark=new Color("29383e");
        var nose=new Vector2(VisualFacing(u).X-VisualFacing(u).Y,(VisualFacing(u).X+VisualFacing(u).Y)*.57f).Normalized();
        var side=new Vector2(-nose.Y,nose.X);
        Vector2 P(float x,float y)=>p+nose*x+side*y;
        DrawColoredPolygon(new[]{P(18,0),P(12,-5),P(-12,-5),P(-17,-3),P(-17,3),P(-12,5),P(12,5)},dark);
        DrawColoredPolygon(new[]{P(16,0),P(10,-3.5f),P(-12,-3.5f),P(-15,0),P(-12,3.5f),P(10,3.5f)},body);
        DrawMultiline(new[]{P(-10,-4),P(7,-4),P(-10,4),P(7,4)},color,1.5f,true);
        DrawMultiline(new[]{p-side*17,p+side*17},dark,3,true);
        DrawMultiline(new[]{p-side*4,p-side*15},new Color("9b907b"),2.4f,true);
        DrawMultiline(new[]{p+side*4,p+side*15},new Color("9b907b"),2.4f,true);
        foreach(var rotor in new[]{p-side*17,p+side*17})
        {
            DrawCircle(rotor,6,new Color("1b2731"));
            DrawArc(rotor,5.6f,0,Mathf.Tau,20,new Color("d9ceb7"),1.2f,true);
            DrawLine(rotor-new Vector2(4,0),rotor+new Vector2(4,0),new Color("5c6f7d"),.9f,true);
        }
        DrawLine(p-nose*6,p+nose*10,new Color("18232c"),2,true);
        if(u.Passengers.Count>0)
        {
            // The bay glows amber while it carries troops and shows their number as pips.
            DrawColoredPolygon(new[]{P(-9,-2),P(-3,-2),P(-3,2),P(-9,2)},new Color("ffd19a"));
            for(int i=0;i<u.Passengers.Count;i++)
                DrawCircle(p-side*6+side*i*3.4f+nose*2,1.4f,new Color("ffd19a"));
        }
        DrawCircle(p+nose*15,1.3f,color.Lightened(.35f));
    }
}
