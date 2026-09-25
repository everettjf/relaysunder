using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    private const string PlayerDefenseReason="Local defense: intercept visible base raider";
    private float nextPlayerDefenseAt;
    private void TickPlayerBaseDefense()
    {
        if(Time<nextPlayerDefenseAt)return;
        nextPlayerDefenseAt=Time+.5f;
        if(Participants==null)TickLocalBaseDefense(0);
        else foreach(var participant in Participants.Players.Where(p=>p.Controller is ParticipantController.LocalHuman or ParticipantController.ExternalAgent))
            TickLocalBaseDefense(participant.Id);
    }
    private void TickLocalBaseDefense(int owner)
    {
        var home=Base(owner).Position;
        var threats=Units.Where(u=>AreHostile(owner,u.Team)&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&
            u.Position.DistanceSquaredTo(home)<=49&&CanSee(owner,u)).OrderBy(u=>u.Position.DistanceSquaredTo(home)).ThenBy(u=>u.Id).ToArray();
        bool Owned(Unit u)=>u.Source=="Rules"&&u.Reason==PlayerDefenseReason&&u.Action=="attack";
        foreach(var guard in Units.Where(u=>u.Team==owner&&u.Ready&&Owned(u)&&Time>=u.LockUntil&&Time>=u.DisabledUntil).ToArray())
            if(!threats.Any(t=>t.Id==guard.Target))
            {
                RuleOrder(guard,"hold",guard.Position,"Base contact lost: awaiting local orders");guard.Source="Pending";
            }
        if(threats.Length==0)return;
        foreach(var guard in Units.Where(u=>u.Team==owner&&u.Ready&&u.AiLevel>0&&u.Kind is Kind.Infantry or Kind.Rocket or Kind.Tank&&
            Time>=u.LockUntil&&Time>=u.DisabledUntil&&u.Hp>=u.MaxHp*u.RetreatThreshold&&u.Position.DistanceSquaredTo(home)<=64&&
            (Owned(u)||u.Source=="Pending"&&u.Action=="hold"||u.Source=="Rally"&&u.Path.Count==0))
            .OrderBy(u=>u.Position.DistanceSquaredTo(home)).ThenBy(u=>u.Id).Take(6).ToArray())
        {
            if(Owned(guard)&&threats.Any(t=>t.Id==guard.Target))continue;
            var target=threats.FirstOrDefault(t=>Combat.CanTarget(guard,t)&&
                (guard.Position.DistanceTo(t.Position)<=guard.Range&&ClearWeaponLine(guard,t)||FindPath(guard.Position,t.Position).Count>0));
            if(target==null)continue;
            Order(guard,"attack",target.Id,target.Position,PlayerDefenseReason);guard.Source="Rules";
        }
    }
}
