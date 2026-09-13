using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    private const string GroundRegroupReason="Standing mission: regroup for ground strike";
    internal void TickGroundStandingOrders()
    {
        if(!ComputerEnabled||Finished||Time<150)return;
        ContinueRelayAssault();
        // A standing computer mission fills the gap before a model assigns tactics.
        // Explicit model/player orders and wounded units retain their current task.
        var waiting=Units.Where(u=>u.Team==1&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&u.Kind!=Kind.Atlas&&
            Time>=u.LockUntil&&Time>=u.DisabledUntil&&u.Hp>=u.MaxHp*u.RetreatThreshold&&
            ((u.Source=="Pending"&&u.Action=="hold")||
             (u.Source=="Rally"&&u.Action=="move"&&u.Position.DistanceTo(u.Goal)<=1.5f)||
             (u.Source=="Rules"&&u.Reason==GroundRegroupReason&&u.Action=="move"&&u.Path.Count==0)))
            .OrderBy(u=>u.Id).ToArray();
        if(waiting.Length==0)return;
        bool miningRecovery=NeedsRelayMiningRecovery();
        foreach(var leader in waiting)
        {
            var squad=waiting.Where(u=>u.Position.DistanceTo(leader.Position)<=4).Take(6).ToArray();
            if(squad.Length<4&&!(miningRecovery&&squad.Any(u=>u.Kind is Kind.Infantry or Kind.Rocket)))continue;
            if(AssignRelayAssault(squad,miningRecovery))return;
            foreach(var unit in squad)
                RuleOrder(unit,"advance",Base(0).Position,"Standing mission: advance with ground strike group");
            return;
        }
        if(waiting.Length<4)return;
        var rendezvous=waiting.OrderBy(u=>u.Position.DistanceSquaredTo(Base(1).Position)).First().Position;
        foreach(var unit in waiting)
        {
            if(unit.Position.DistanceTo(rendezvous)<=2.5f)continue;
            var destination=Approach(rendezvous,unit.Position);
            if(FindPath(unit.Position,destination).Count==0)continue;
            RuleOrder(unit,"move",destination,GroundRegroupReason);
        }
    }
}
