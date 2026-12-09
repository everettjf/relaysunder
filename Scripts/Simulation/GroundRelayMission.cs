// GroundRelayMission.cs — 给符合条件的部队安排中继站任务和枯竭经济恢复。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ContinueRelayAssault、NeedsRelayMiningRecovery、AssignRelayAssault。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：给符合条件的部队安排中继站任务和枯竭经济恢复；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    // General opening pressure remains experimental. A depleted economy may
    // explicitly recover its construction rights instead of waiting for new troops
    // that it has no income to produce.
    // Existing saved mission orders can finish without enabling new assignments.
    internal bool DiagnosticRelayAssault;
    private const string RelayAssaultReason="Ground objective: secure the relay";
    private const string RelayGuardReason="Ground objective: hold the relay";
    private bool RelayAssaultUnit(Unit unit,int team)=>unit.Team==team&&unit.Ready&&unit.Source=="Rules"&&unit.Reason is RelayAssaultReason or RelayGuardReason;
    private void ContinueRelayAssault(int team=1)
    {
        var mission=Units.Where(u=>RelayAssaultUnit(u,team)).ToArray();
        bool canCapture=mission.Any(u=>u.Kind is Kind.Infantry or Kind.Rocket);
        var guards=mission.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket).OrderBy(u=>u.Position.DistanceSquaredTo(RelayPosition)).Take(2).ToArray();
        foreach(var unit in mission.Where(u=>Time>=u.LockUntil&&Time>=u.DisabledUntil))
        {
            if(AreAllied(RelayOwner,team))
            {
                if(guards.Contains(unit))
                {
                    if(unit.Position.DistanceTo(RelayPosition)<=1.5f&&unit.Reason!=RelayGuardReason)
                        RuleOrder(unit,"hold",unit.Position,RelayGuardReason);
                }
                else RuleOrder(unit,"advance",EnemyBase(team).Position,"Relay secured: advance from forward position");
            }
            else if(unit.Reason==RelayGuardReason)
            {
                Order(unit,"capture",20000,RelayPosition,RelayAssaultReason);unit.Source="Rules";
            }
            else if(!canCapture)
            {
                RuleOrder(unit,"hold",unit.Position,"Relay team lost: regroup for next mission");unit.Source="Pending";
            }
        }
    }
    // Once overtime is announced a public objective can decide the game. Dispatch a small
    // detachment from idle or existing strike troops; keep live defense and explicit orders.
    private void ContestOvertimeRelay(int team)
    {
        if (!OvertimeAnnounced || Mission != null || AreAllied(RelayOwner, team) || TickIndex % 90 != 0) return;
        bool available(Unit u) => u.Team == team && CanReassignGroundStrike(u) &&
            (u.Source is "Rally" or "Pending" || u.Source == "Rules" &&
                u.Reason is GroundStrikeReason or GroundRegroupReason or GroundEscortReason);
        if (Units.Any(u => RelayAssaultUnit(u, team) && u.Kind is Kind.Infantry or Kind.Rocket && u.Action == "capture")) return;
        var candidates = Units.Where(u => available(u) && u.Kind is Kind.Infantry or Kind.Rocket)
            .OrderBy(u => u.Position.DistanceSquaredTo(RelayPosition)).ThenBy(u => u.Id)
            .Where(u => u.Position.DistanceTo(RelayPosition) <= 1.5f || FindPath(u.Position, RelayPosition).Count > 0)
            .Take(2).ToArray();
        foreach (var unit in candidates)
        {
            Order(unit, "capture", 20000, RelayPosition, RelayAssaultReason);
            unit.Source = "Rules";
        }
    }
    private bool NeedsRelayMiningRecovery(int team=1)
    {
        if(AreAllied(RelayOwner,team))return false;
        var miners=Units.Where(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Harvester).ToArray();
        if(miners.Length==0||miners.Any(u=>u.Cargo>0))return false;
        var known=Ores.Where(o=>IsExplored(team,o.Position)&&KnownOreAmount(team,o)>0).ToArray();
        return known.Any(o=>o.Position.DistanceTo(RelayPosition)<11)&&
            !known.Any(o=>miners.Any(m=>InHarvestArea(m,o.Position)));
    }
    private bool AssignRelayAssault(Unit[] squad,bool miningRecovery=false,int team=1)
    {
        if((!DiagnosticRelayAssault&&!miningRecovery)||AreAllied(RelayOwner,team))return false;
        var capturers=squad.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket)
            .Where(u=>u.Position.DistanceTo(RelayPosition)<=1.5f||FindPath(u.Position,RelayPosition).Count>0).Take(2).ToArray();
        if(capturers.Length==0)return false;
        var towardHome=(Base(team).Position-RelayPosition).Normalized();
        var side=new Vector2(-towardHome.Y,towardHome.X);
        int escort=0;
        foreach(var unit in squad)
        {
            bool capture=capturers.Contains(unit);
            var goal=capture?RelayPosition:RelayPosition+towardHome*1.8f+side*((escort++%3)-1)*1.2f;
            if(!Walkable(Cell(goal))||unit.Position.DistanceTo(goal)>.5f&&FindPath(unit.Position,goal).Count==0)continue;
            Order(unit,capture?"capture":"advance",capture?20000:-1,goal,RelayAssaultReason);unit.Source="Rules";
        }
        return true;
    }
}
