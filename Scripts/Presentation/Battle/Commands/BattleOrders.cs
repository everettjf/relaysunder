// BattleOrders.cs — 把战场与小地图输入交给同一个世界坐标命令入口。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：IssueBattleOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：把战场与小地图输入交给同一个世界坐标命令入口；与同名 partial 类型共享状态。
public partial class Main
{
    // Both map surfaces issue the same formation, queue and player-ownership commands.
    // Minimap coordinates are world coordinates; never project them back through terrain picking.
    private void IssueBattleOrder(Vector2 p,InputEventMouseButton b,bool fromMinimap)
    {
        if(!running||sim.Finished||BattleSuspended||IsParticipantSpectator)return;
        // Retain the battlefield Ctrl/Cmd override. Minimap attacks always require vision.
        bool force=b.CtrlPressed||b.MetaPressed;
        // Shift-queued orders: the unit finishes what it is doing, then works through the queue.
        // Relay capture and mining assignments stay direct orders because they are loops, not
        // steps the unit can finish.
        bool queue=b.ShiftPressed;
        if(patrolTarget){IssuePatrolOrder(p,b.Position,queue);return;}
        // Engineers act on structures and tech sites first; whoever is left takes the ordinary order.
        var orderSet=TryEngineerOrder(b.Position,b,fromMinimap);
        if(orderSet.Count==0&&selected.Count>0){attackMove=false;return;}
        // Alt forces a plain move through anything under the pointer, like the Move [M] targeting mode.
        bool forcedMove=moveTarget||b.AltPressed&&!fromMinimap;
        // Ctrl/Cmd on the battlefield (revision 30) also targets a visible own or allied unit that is not itself
        // selected, and on open ground becomes a ground attack for siege units.
        bool forceFire=force&&!fromMinimap&&!forcedMove;
        var target=forcedMove?null:fromMinimap
            ?sim.Units.Where(u=>u.Alive&&sim.AreHostile(LocalOwner,u.Team)&&CanView(u)&&u.Position.DistanceSquaredTo(p)<1)
                .OrderBy(u=>u.Position.DistanceSquaredTo(p)).FirstOrDefault()
            :PickBattleUnit(sim.Units.Where(u=>sim.AreHostile(LocalOwner,u.Team)?force||CanView(u):force&&sim.Rules.FocusedAttack&&u.Alive&&!selected.Contains(u.Id)&&CanView(u)),b.Position);
        // Right-clicking a friendly lifter with troops selected boards them, which is the order a
        // transport game expects; the troops never receive a move order in that case.
        // Ctrl/Cmd right-click on a bridge deck fires on the bridge itself (a unit standing on it still wins).
        if(force&&target==null&&!fromMinimap&&!forcedMove&&TryBridgeAttackOrder(b.Position,b))return;
        var ownLifter=!forcedMove&&!fromMinimap&&target==null?PickBattleUnit(sim.Units.Where(u=>u.Alive&&u.Team==LocalOwner&&u.Kind==Kind.Lifter&&selected.Contains(u.Id)==false),b.Position):null;
        if(ownLifter!=null&&selected.Count>0&&TryLoadOnto(ownLifter))return;
        if(!forcedMove&&!fromMinimap&&target==null&&PickOffice(b.Position) is {} office)
        {IssueOfficeOrder(office,b,force);return;}
        if(target==null&&!sim.InAirBounds(p)){ShowCommandRejection("Destination outside battlefield",b.Position);return;}
        var oreTarget=forcedMove?null:sim.Ores.Where(o=>ViewerExplored(o.Position)&&(o.FieldRadius>0?p.DistanceTo(o.Position)<=o.FieldRadius:fromMinimap?o.Position.DistanceSquaredTo(p)<1:Project(o.Position).DistanceTo(b.Position)<25*camera.Zoom)).FirstOrDefault();
        bool relayClicked=!forcedMove&&(fromMinimap?p.DistanceSquaredTo(sim.RelayPosition)<1:RelayHit(b.Position));
        var issued=battle.Orders.Issue(LocalOwner,orderSet,p,target?.Id??-1,oreTarget?.Id??-1,relayClicked,queue,attackMove&&!force&&!forcedMove,forceFire);
        if(issued.Selected==0){ShowCommandRejection("Select units first",b.Position);lastEvent=Loc.T("Select units first");return;}
        int i=issued.Accepted;bool miningCommand=issued.Mining,queueFull=issued.QueueFull;
        bool attackOrder=target!=null||attackMove||forceFire&&!miningCommand&&!relayClicked;
        if(miningCommand)lastEvent=issued.MiningMessage;
        bool refused=queueFull||issued.Unreachable>0||issued.GroundFireRefused>0||i==0;
        if(i>0)ShowCommandAcceptance(target?.Position??p,attackOrder,i,refused);
        if(queueFull)ShowCommandRejection("Order queue full (8)",b.Position);
        else if(issued.Unreachable>0)ShowCommandRejection(Loc.F("{0} units cannot reach this destination",issued.Unreachable),b.Position);
        else if(issued.GroundFireRefused>0)ShowCommandRejection(sim.Rules.FocusedAttack?Loc.F("{0} units cannot fire at the ground (siege units only)",issued.GroundFireRefused):Loc.T("Ground fire is not part of these rules"),b.Position);
        else if(i==0&&miningCommand)ShowCommandRejection(lastEvent,b.Position);
        else if(i==0)PlayUnitAcknowledgement("reject");
        // A partial result has one refusal acknowledgement, rather than conflicting
        // rejection and movement voices. The amber marker still confirms accepted orders.
        if(!refused)PlayUnitAcknowledgement(attackOrder?"attack":"move");
        attackMove=false;
        if(queueFull&&i==0)lastEvent=Loc.T("Order queue full (8)");
        else if(!miningCommand&&i>0)lastEvent=queue?Loc.F("{0} orders queued. They run in order as each finishes.",i):Loc.F("Orders sent to {0} units. Q restores AI control.",i);
    }

    // Patrol targeting (P): every selected unit that can patrol cycles between where it stands and the clicked point.
    private void IssuePatrolOrder(Vector2 world,Vector2 screen,bool queue)
    {
        groundTarget=GroundTarget.None;
        if(!sim.InAirBounds(world)){ShowCommandRejection("Destination outside battlefield",screen);return;}
        var issued=battle.Orders.Patrol(LocalOwner,selected,world,queue);
        if(issued.Selected==0){ShowCommandRejection("Select units that can patrol",screen);lastEvent=Loc.T("Select units that can patrol");return;}
        bool refused=issued.QueueFull||issued.Unreachable>0||issued.Accepted==0;
        if(issued.Accepted>0)ShowCommandAcceptance(world,true,issued.Accepted,refused);
        if(issued.QueueFull)ShowCommandRejection("Order queue full (8)",screen);
        else if(issued.Unreachable>0)ShowCommandRejection(Loc.F("{0} units cannot reach this destination",issued.Unreachable),screen);
        if(refused&&issued.Accepted==0)PlayUnitAcknowledgement("reject");
        else if(!refused)PlayUnitAcknowledgement("attack");
        if(issued.Accepted>0)lastEvent=queue?Loc.F("Patrol point added for {0} units.",issued.Accepted):Loc.F("{0} units patrolling. Any other order ends the patrol.",issued.Accepted);
    }
}
