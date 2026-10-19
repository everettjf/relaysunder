// LocalCounterattack.cs — 受击后在固定警戒圈内反击，手动命令和既有任务优先。
// 学习顺序：DestructionFeedback.cs → 本文件 → UnitSnapshot.cs；规则 revision 22 起启用。
// 使用方式：伤害结算只记录警戒，单位阶段在游戏线程选目标/路径；不使用墙钟或隐藏敌情。
using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    internal const float CounterattackRadius=3f;
    private const float CounterattackSeconds=8f;
    private bool CanReactLocally(Unit unit)=>unit.Ready&&unit.Armed&&!unit.Building&&Time>=unit.LockUntil&&
        Time>=unit.DisabledUntil&&unit.Orders.Count==0&&unit.ServiceBay<0&&
        (unit.Source=="Alert"||unit.Action=="hold"||unit.Source=="Rally"&&unit.Path.Count==0&&!PathPending(unit));
    private static void ClearLocalAlert(Unit unit)
    {unit.AlertUntil=0;unit.AlertOrigin=Vector2.Zero;unit.AlertReturning=false;}
    private void NoticeLocalAttack(Unit unit,int attacker)
    {
        if(!Rules.LocalCounterattack||attacker<0||attacker>=Teams.Length||!AreHostile(unit.Team,attacker)||!CanReactLocally(unit))return;
        // Repeated hits extend the response window, never move its origin toward a kiting enemy.
        if(unit.AlertUntil==0)unit.AlertOrigin=Rules.BattleUsability&&unit.Guarding?unit.GuardOrigin:unit.Position;
        unit.AlertUntil=Time+CounterattackSeconds;
        unit.AlertReturning=false;
    }
    private void AlertOrder(Unit unit,string action,int target,Vector2 goal,bool returning=false)
    {
        var origin=unit.AlertOrigin;float until=unit.AlertUntil;
        bool guarding=unit.Guarding;var guardOrigin=unit.GuardOrigin;
        Order(unit,"hold",target,unit.Position,"Local alert",record:false);
        unit.Source="Alert";unit.AlertOrigin=origin;unit.AlertUntil=until;unit.AlertReturning=returning;
        unit.Guarding=guarding;unit.GuardOrigin=guardOrigin;
        unit.Action=action;
        Destination(unit,goal);
    }
    private List<Vector2>? LocalAlertPath(Unit unit,Vector2 point)
    {
        if(point.DistanceTo(unit.AlertOrigin)>CounterattackRadius||!InAirBounds(point))return null;
        if(unit.Airborne)return new(){point};
        if(!(unit.Seaborne?SeaWalkable(Cell(point)):Walkable(Cell(point))))return null;
        var path=FindPath(unit.Position,point,unit.Seaborne);
        if(path.Count==0&&unit.Position.DistanceTo(point)>.6f)return null;
        return path.All(p=>p.DistanceTo(unit.AlertOrigin)<=CounterattackRadius)?path:null;
    }
    private void FinishLocalAlert(Unit unit)
    {
        if(unit.Source!="Alert"){ClearLocalAlert(unit);return;}
        if(unit.AlertReturning&&(unit.Path.Count>0||PathPending(unit)))return;
        if(unit.Position.DistanceTo(unit.AlertOrigin)>.6f&&LocalAlertPath(unit,unit.AlertOrigin) is {Count:>0})
        {
            if(!unit.AlertReturning||unit.Path.Count==0&&Time>=unit.RepathAt)
            {AlertOrder(unit,"move",-1,unit.AlertOrigin,true);}
            return;
        }
        bool guarding=unit.Guarding;var guardOrigin=unit.GuardOrigin;
        Order(unit,"hold",-1,unit.Position,guarding?"Guarding position":"Awaiting local AI orders",record:false);
        unit.Source=guarding?"Player":"Pending";unit.Guarding=guarding;unit.GuardOrigin=guardOrigin;
    }
    // Runs at the start of the unit phase: the preceding volley and world-system damage are known.
    // Defensive reactions apply to every owner and both AI levels, but never invent a weapon.
    private readonly List<Unit> alertUnits=new();
    private void TickLocalCounterattacks()
    {
        if(!Rules.LocalCounterattack)return;
        // A player guard watches its fixed sector without waiting to take damage.
        // Automatic retreat or a new explicit order still cancels the guard mission.
        if(Rules.BattleUsability)
            foreach(var guard in Units.Where(u=>u.Guarding&&u.AlertUntil==0&&CanReactLocally(u)))
                if(Units.Any(e=>e.Ready&&e.Kind!=Kind.Wall&&AreHostile(guard.Team,e.Team)&&Combat.CanTarget(guard,e)&&CanSee(guard.Team,e)&&
                    e.Position.DistanceTo(guard.GuardOrigin)<=guard.Range+CounterattackRadius))
                {guard.AlertOrigin=guard.GuardOrigin;guard.AlertUntil=Time+CounterattackSeconds;}
        alertUnits.Clear();
        foreach(var u in Units)if(u.Alive&&u.AlertUntil>0)alertUnits.Add(u);
        foreach(var unit in alertUnits)
        {
            if(!CanReactLocally(unit))
            {
                if(unit.Source=="Alert")
                {Order(unit,"hold",-1,unit.Position,"Awaiting local AI orders",record:false);unit.Source="Pending";}
                else ClearLocalAlert(unit);
                continue;
            }
            if(unit.AlertReturning||Time>=unit.AlertUntil){FinishLocalAlert(unit);continue;}
            // Single pass for the first of the former Where/OrderBy/ThenBy/ThenBy query: the current target
            // first, then the nearest, then the lowest id. Same choice, no sorted copy per alerted unit per tick.
            Unit? enemy=null;int enemyRank=0;float enemyDistance=0;
            foreach(var candidate in Units)
            {
                if(!(candidate.Ready&&candidate.Kind!=Kind.Wall&&AreHostile(unit.Team,candidate.Team)&&Combat.CanTarget(unit,candidate)&&CanSee(unit.Team,candidate)&&
                    candidate.Position.DistanceTo(unit.AlertOrigin)<=unit.Range+CounterattackRadius))continue;
                int rank=candidate.Id==unit.Target?0:1;float separation=unit.Position.DistanceSquaredTo(candidate.Position);
                if(enemy==null||rank<enemyRank||rank==enemyRank&&(separation<enemyDistance||separation==enemyDistance&&candidate.Id<enemy.Id))
                {enemy=candidate;enemyRank=rank;enemyDistance=separation;}
            }
            if(enemy==null){FinishLocalAlert(unit);continue;}
            if(unit.Source=="Alert"&&unit.Target==enemy.Id&&Time<unit.RepathAt&&unit.Path.Count>0)continue;
            float distance=unit.Position.DistanceTo(enemy.Position);
            if(distance>=unit.MinRange&&distance<=unit.Range&&ClearWeaponLine(unit,enemy))
            {
                if(unit.Source!="Alert"||unit.Action!="hold"||unit.Target!=enemy.Id)AlertOrder(unit,"hold",enemy.Id,unit.Position);
                continue;
            }
            if(unit.Source=="Alert"&&Time<unit.RepathAt)continue;
            // Stay inside weapon range after the movement system accepts a waypoint
            // within its arrival tolerance; an exact range-edge goal can never fire.
            var candidates=Enumerable.Range(-3,7).SelectMany(x=>Enumerable.Range(-3,7).Select(y=>unit.AlertOrigin+new Vector2(x,y)))
                .Where(p=>p.DistanceTo(enemy.Position)>=unit.MinRange+.1f&&p.DistanceTo(enemy.Position)<=unit.Range-.15f&&
                    (unit.Airborne||unit.Kind==Kind.Atlas||ClearShot(p,enemy.Position)))
                .OrderBy(p=>p.DistanceSquaredTo(unit.Position)).ThenBy(p=>p.Y).ThenBy(p=>p.X);
            bool routed=false;
            foreach(var point in candidates)
            {
                if(point.DistanceTo(unit.AlertOrigin)>CounterattackRadius||!InAirBounds(point)||
                    !unit.Airborne&&!(unit.Seaborne?SeaWalkable(Cell(point)):Walkable(Cell(point))))continue;
                AlertOrder(unit,"move",enemy.Id,point);routed=true;break;
            }
            if(!routed)FinishLocalAlert(unit);
        }
    }
}
