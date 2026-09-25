// FactionsView.cs — 处理阵营支援的目标输入、范围绘制和状态提示。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SupportInput、DrawSupport、DrawSupportRing、UpdateSupportUI。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：处理阵营支援的目标输入、范围绘制和状态提示；与同名 partial 类型共享状态。
public partial class Main
{
    private OptionButton factionChoice=null!;
    private Button supportButton=null!;
    private bool targetingSupport;
    private void BeginSupport(){if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;attackMove=false;targetingSupport=true;placing=null;lastEvent=Loc.T("Click visible terrain for support ($400). Right-click or Esc cancels.");}
    private bool SupportInput(InputEvent e)
    {
        if(!running||paused||sim.Finished)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.R){BeginSupport();return true;}
        if(!targetingSupport)return false;
        if(e is InputEventMouseMotion motion){mouse=motion.Position;return true;}
        if(e is InputEventKey cancel&&cancel.Pressed&&cancel.Keycode==Key.Escape){targetingSupport=false;return true;}
        if(e is InputEventMouseButton b&&b.Pressed)
        {
            if(b.ButtonIndex==MouseButton.Right){targetingSupport=false;return true;}
            if(b.ButtonIndex==MouseButton.Left&&b.Position.X<BattleRight&&b.Position.Y>95&&b.Position.Y<BattleBottom)
            {if(battle.Commands.Execute(new PowerCommand(LocalOwner,BattlePower.Support,Unproject(b.Position)),out lastEvent))targetingSupport=false;return true;}
        }
        return false;
    }
    private void DrawSupport()
    {
        if(!running)return;
        foreach(var strike in sim.Supports.Where(s=>s.Superweapon||ViewerVisible(s.Target)))
        {
            string label="SUPPORT INCOMING";
            if(strike.Faction==Faction.Resonance)
            {
                if(!sim.SignalSourceOperational(strike)||sim.Time>=strike.Activates+(strike.Superweapon?Simulation.SignalStormDuration:Simulation.SignalSuppressionSeconds))continue;
                float remaining=sim.Time<strike.Activates?strike.Activates-sim.Time:
                    strike.Activates+(strike.Superweapon?Simulation.SignalStormDuration:Simulation.SignalSuppressionSeconds)-sim.Time;
                label=Loc.F(sim.Time<strike.Activates?"SIGNAL WARNING / {0}s":"SIGNAL SUPPRESSION / {0}s",Math.Ceiling(Math.Max(0,remaining)));
            }
            DrawSupportRing(strike.Target,ParticipantColor(strike.Team),label,
                strike.Superweapon?Simulation.SignalStormRadius:Simulation.SignalSuppressionRadius);
        }
        // Only hit units carry disruption. Do not imply that new arrivals are affected,
        // or reveal a hidden victim/source through a persistent impact marker.
        foreach(var victim in sim.Units.Where(u=>CanView(u)&&sim.ArtilleryPulseActive(u)))
        {
            var p=Project(victim.Position);
            DrawArc(p+new Vector2(0,-7),17,0,Mathf.Tau*Mathf.Clamp((victim.PulseUntil-sim.Time)/2,0,1),24,new Color("c9a7ff"),2,true);
            if(selected.Contains(victim.Id))
                DrawSupportRing(victim.PulseCenter,new Color("c9a7ff"),Loc.F("DISRUPTED / {0}s",Math.Ceiling(victim.PulseUntil-sim.Time)),.85f,50);
        }
        foreach(var b in sim.Units.Where(u=>u.Alive&&u.DisabledUntil>sim.Time&&CanView(u)))
            WorldLabel(Project(b.Position)+new Vector2(0,-48),"BLACKOUT",12,new Color("b7a1ff"));
        if(targetingSupport&&mouse.X<BattleRight)DrawSupportRing(Unproject(mouse),new Color("ecd186"),"CLICK TO CALL / $400");
    }
    private void DrawSupportRing(Vector2 at,Color color,string label,float radius=Simulation.SignalSuppressionRadius,float labelOffset=-25)
    {
        var ring=Enumerable.Range(0,49).Select(i=>Project(at+Vector2.FromAngle(i*Mathf.Tau/48)*radius)).ToArray();DrawPolyline(ring,color,2,true);
        WorldLabel(Project(at)+new Vector2(0,labelOffset),label,12,color,Project(at));
    }
    private void UpdateSupportUI()
    {
        supportButton.Visible=running&&!drillMode&&!navalTraining&&tutorial==null;
        supportButton.Text=$"{Factions.Ability(sim.Teams[LocalOwner].Faction)} [R] / "+(sim.Time<sim.Teams[LocalOwner].SupportReadyAt?$"{Math.Ceiling(sim.Teams[LocalOwner].SupportReadyAt-sim.Time)}s":"$400");
        supportButton.Disabled=paused||sim.Finished;
    }
}
