// GroundStandingOrders.cs — 为闲置电脑地面单位补充常驻任务，保留显式命令优先级。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickGroundStandingOrders。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;
// 本分文件负责：为闲置电脑地面单位补充常驻任务，保留显式命令优先级；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private const string GroundRegroupReason="Standing mission: regroup for ground strike";
    internal void TickGroundStandingOrders()
    {
        if(Participants!=null){foreach(var player in Participants.Players)if(IsComputer(player.Id))TickGroundStandingOrders(player.Id);return;}
        TickGroundStandingOrders(1);
    }
    private void TickGroundStandingOrders(int team)
    {
        if(!ComputerEnabled||Finished||Time<GroundStrikeAt(team))return;
        ContestOvertimeRelay(team);
        ContinueRelayAssault(team);
        bool reinforce=UsesGroundStrikeReinforcements(team);
        if(reinforce)MaintainGroundStrikeEscort(team);
        // A standing computer mission fills the gap before a model assigns tactics.
        // Explicit model/player orders and wounded units retain their current task.
        var waiting=Units.Where(u=>u.Team==team&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&u.Kind!=Kind.Atlas&&
            Time>=u.LockUntil&&Time>=u.DisabledUntil&&u.Hp>=u.MaxHp*u.RetreatThreshold&&
            ((u.Source=="Pending"&&u.Action=="hold")||
             (u.Source=="Rally"&&u.Action=="move"&&u.Position.DistanceTo(u.Goal)<=1.5f)||
             (u.Source=="Rules"&&u.Reason==GroundRegroupReason&&u.Action=="move"&&u.Path.Count==0)||
             (reinforce&&u.Source=="Rules"&&u.Reason==GroundEscortReason&&u.CurrentAction is UnitAction.Move or UnitAction.Hold&&
                !PathPending(u)&&(u.Path.Count==0||u.Position.DistanceTo(u.Goal)<=1.5f))))
            .OrderBy(u=>u.Id).Skip(Time<300?RulesFor(team).HomeGuardCount:0).ToArray();
        if(waiting.Length==0)return;
        // Support workers and relay guards occupy the same army budget. Once that
        // budget is full, a late-game group must not wait forever for an impossible
        // fourth recruit. Keep the opening group size and never send a lone survivor.
        bool capacityBlocked=Time>=300&&ReservedMobileCount(team)>=PressureFor(DifficultyFor(team)).ArmyTarget&&
            !Units.Any(u=>u.Team==team&&u.Alive&&u.Queue.Count>0);
        int minimumSquad=capacityBlocked?System.Math.Clamp(waiting.Length,2,RulesFor(team).SquadSize):RulesFor(team).SquadSize;
        bool miningRecovery=NeedsRelayMiningRecovery(team);
        // Leave a standing home guard behind. The whole army used to leave on this mission, so the two
        // strike groups met in the middle and the survivor walked into a core that nothing defended:
        // in 21 automated matches the losing side ended every game with no mobile unit near its own core.
        var home=Base(team).Position;
        int nearHome=Units.Count(u=>u.Team==team&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&
            u.Position.DistanceSquaredTo(home)<=HomeGuardRadius*HomeGuardRadius);
        // The guard never eats the whole army: a force smaller than one squad must still be able to
        // attack, otherwise a beaten computer simply stops playing and the match stalls instead.
        int armedMobile=Units.Count(u=>u.Team==team&&u.Alive&&!u.Building&&u.Armed);
        int guard=System.Math.Clamp(HomeGuardTarget(team),0,
            System.Math.Max(0,armedMobile-RulesFor(team).SquadSize));
        if(reinforce)waiting=ReserveGroundHomeGuard(waiting,home,guard);
        int sendable=System.Math.Max(0,nearHome-guard);
        var escortRally=reinforce?waiting.FirstOrDefault(u=>u.Reason==GroundEscortReason):null;
        if(escortRally!=null)minimumSquad=System.Math.Min(3,minimumSquad);
        var leaders=escortRally==null?waiting.Take(sendable):sendable>0?new[]{escortRally}:System.Array.Empty<Unit>();
        // A formed group outside the base no longer consumes the home garrison's slots.
        // Keep the opening and artillery escort rules; only release already-forward late squads.
        if(reinforce&&ModernControls&&Time>=300&&escortRally==null)
            leaders=leaders.Concat(waiting.Where(u=>u.Position.DistanceSquaredTo(home)>HomeGuardRadius*HomeGuardRadius)).Distinct();
        foreach(var leader in leaders)
        {
            var squad=waiting.Where(u=>u.Position.DistanceTo(leader.Position)<=(escortRally==null?4:6))
                .OrderByDescending(u=>escortRally!=null&&u==escortRally).Take(RulesFor(team).SquadMaximum).ToArray();
            if(squad.Length<minimumSquad&&!(miningRecovery&&squad.Any(u=>u.Kind is Kind.Infantry or Kind.Rocket)))continue;
            if(reinforce&&squad.Any(u=>u.Kind==Kind.Artillery)&&squad.Count(u=>GroundFrontLine(u.Kind))<2)continue;
            if(AssignRelayAssault(squad,miningRecovery,team))return;
            foreach(var unit in squad)
                RuleOrder(unit,"advance",EnemyBase(team).Position,GroundStrikeReason);
            return;
        }
        if(waiting.Length<minimumSquad)return;
        var rendezvous=escortRally?.Position??waiting.OrderBy(u=>u.Position.DistanceSquaredTo(home)).First().Position;
        var slots=escortRally==null?null:FormationSlots(waiting.Where(u=>u!=escortRally&&u.Position.DistanceTo(rendezvous)>4).ToArray(),rendezvous);
        foreach(var unit in waiting)
        {
            if(unit.Position.DistanceTo(rendezvous)<=2.5f)continue;
            if(reinforce&&unit.Reason==GroundEscortReason)continue;
            var destination=slots!=null&&slots.TryGetValue(unit.Id,out var slot)?slot:Approach(rendezvous,unit.Position);
            if(FindPath(unit.Position,destination).Count==0)continue;
            RuleOrder(unit,"move",destination,GroundRegroupReason);
        }
    }
}
