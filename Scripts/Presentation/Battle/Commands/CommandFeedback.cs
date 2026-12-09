// CommandFeedback.cs — 绘制命令目标、攻击移动光标及拒绝原因。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：ShowCommandRejection、DrawAttackMoveCursor、DrawCommandFeedback、DrawCommandRejection。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制命令目标、攻击移动光标及拒绝原因；与同名 partial 类型共享状态。
public partial class Main
{
    private Vector2 commandFeedbackPosition;
    private bool commandFeedbackAttack;
    // Presentation time is independent of the 30 Hz world clock, pause and replay speed.
    private static double CommandFeedbackNow=>Time.GetTicksMsec()/1000.0;
    private double commandFeedbackUntil=-1;
    private string commandAcceptance="";
    private bool commandPartiallyAccepted;
    private string commandRejection="";
    private Vector2 commandRejectionPosition;
    private double commandRejectionUntil=-1;
    /// <summary>游戏线程的成功反馈；统一清理上一条拒绝和混合结果，时间不写入世界或回放。</summary>
    private void ShowCommandAcceptance(Vector2 point,bool attack,int accepted=0,bool partial=false)
    {
        commandFeedbackPosition=point;commandFeedbackAttack=attack;
        commandFeedbackUntil=CommandFeedbackNow+1;commandRejectionUntil=-1;
        commandPartiallyAccepted=partial;
        commandAcceptance=partial?Loc.F("Orders sent to {0} units. Q restores AI control.",accepted):"";
        QueueRedraw();
    }
    private void ShowCommandRejection(string message,Vector2 screenPosition)
    {
        PlayUnitAcknowledgement("reject");
        commandRejection=Loc.T(message);
        commandRejectionPosition=screenPosition;
        commandRejectionUntil=CommandFeedbackNow+1.5;
        QueueRedraw();
    }
    private void DrawAttackMoveCursor()
    {
        if(groundTarget==GroundTarget.None||BattleSuspended||!running||sim.Finished)return;
        var point=GetViewport().GetMousePosition();
        if(!new Rect2(Vector2.Zero,new Vector2(BattleRight,BattleBottom)).HasPoint(point))return;
        DrawArc(point,10,0,Mathf.Tau,24,(attackMove?new Color("ed765e"):patrolTarget?new Color("e0b45a"):cyan),2,true);
        foreach(var direction in new[]{Vector2.Up,Vector2.Down,Vector2.Left,Vector2.Right})
            DrawLine(point+direction*6,point+direction*15,(attackMove?new Color("ed765e"):patrolTarget?new Color("e0b45a"):cyan),2,true);
    }
    private void DrawCommandFeedback()
    {
        if(!running)return;
        // The ring marks what the selection is shooting: hostile targets, and from revision 30 an own or allied unit
        // under a forced attack order (a medic's repair target is not an attack and keeps no ring).
        foreach(var target in sim.Units.Where(u=>selected.Contains(u.Id)&&u.Team==LocalOwner&&u.Alive&&u.Target>=0)
            .Select(u=>(Owner:u,Target:sim.Get(u.Target))).Where(p=>p.Target is {Alive:true}&&CanView(p.Target)&&
                (sim.AreHostile(LocalOwner,p.Target.Team)||sim.Rules.FocusedAttack&&p.Owner.CurrentAction==UnitAction.Attack))
            .Select(p=>p.Target).Distinct())
        {
            var point=UnitScreen(target!);
            DrawArc(point,24,0,Mathf.Tau,32,new Color(red,.9f),2,true);
            DrawLine(point-new Vector2(30,0),point-new Vector2(18,0),red,2,true);
            DrawLine(point+new Vector2(18,0),point+new Vector2(30,0),red,2,true);
        }
        if(CommandFeedbackNow<commandFeedbackUntil)
        {
            float remaining=Mathf.Clamp((float)(commandFeedbackUntil-CommandFeedbackNow),0,1);
            var center=Project(commandFeedbackPosition);
            var color=commandPartiallyAccepted?new Color(UiPalette.Warning):commandFeedbackAttack?red:cyan;color.A=remaining*.85f;
            DrawArc(center,8+(1-remaining)*14,0,Mathf.Tau,28,color,1.5f,true);
            DrawMultiline(new[]{center+new Vector2(-7,0),center+new Vector2(-2,0),center+new Vector2(2,0),center+new Vector2(7,0),center+new Vector2(0,-7),center+new Vector2(0,-2),center+new Vector2(0,2),center+new Vector2(0,7)},color,1.5f,true);
            if(commandPartiallyAccepted)
            {
                float width=Mathf.Min(330,font.GetStringSize(commandAcceptance,HorizontalAlignment.Left,-1,13).X+12);
                var at=new Vector2(Mathf.Clamp(center.X-width/2,8,BattleRight-width-8),Mathf.Clamp(center.Y+32,28,BattleBottom-28));
                DrawRect(new Rect2(at-new Vector2(4,16),new Vector2(width+8,23)),UiPalette.Panel);
                DrawString(font,at,commandAcceptance,HorizontalAlignment.Left,width,13,new Color(UiPalette.Warning));
            }
        }
    }
    private void DrawCommandRejection()
    {
        if(!running||CommandFeedbackNow>=commandRejectionUntil||commandRejection.Length==0)return;
        if(placing!=null && PlacementHint() is { Valid:false } hint && hint.Text==commandRejection)return;
        float width=Mathf.Clamp(font.GetStringSize(commandRejection,HorizontalAlignment.Left,-1,13).X+12,150,350);
        var position=new Vector2(Mathf.Clamp(commandRejectionPosition.X+14,8,BattleRight-width-8),
            Mathf.Clamp(commandRejectionPosition.Y-12,24,BattleBottom-12));
        DrawRect(new Rect2(position+new Vector2(-5,-17),new Vector2(width,23)),new Color(UiPalette.Panel,.88f));
        DrawString(font,position,commandRejection,HorizontalAlignment.Left,width-10,13,new Color(UiPalette.Warning));
    }
}
