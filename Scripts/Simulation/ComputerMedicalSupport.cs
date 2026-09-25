using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    // Recovery of the existing army precedes optional technology saving. This uses
    // the ordinary paid production queue; no healing or resources are granted here.
    internal bool RecruitRecoveryMedic(int team,int armyLimit,int queueDepth)
    {
        if(CountWithQueues(team,Kind.Medic)>0||ReservedMobileCount(team)>=armyLimit)return false;
        var home=Base(team).Position;
        var patients=Units.Where(u=>u.Team==team&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&
            u.Hp<u.MaxHp*.6f&&u.Position.DistanceSquaredTo(home)<=81).ToArray();
        if(patients.Length<3||Teams[team].Credits<Content.Get(Kind.Medic).Cost+90)return false;
        var factory=Units.FirstOrDefault(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Factory&&u.Queue.Count<queueDepth);
        return factory!=null&&Enqueue(team,Kind.Medic,factory.Id,out _);
    }
}
