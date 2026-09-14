using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    internal Kind? PlannedPhotonDefense(int team)
    {
        // Keep mining and mobile production ahead of an expensive static defense.
        if(Time<180 || !Has(team,Kind.Factory) || !Has(team,Kind.Refinery) ||
           CountWithQueues(team,Kind.Harvester)<2 ||
           Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PhotonArray) ||
           Teams[team].Credits<Content.Get(Kind.PhotonArray).Cost+350) return null;
        int committedDemand=Units.Where(u=>u.Alive&&u.Team==team)
            .Sum(u=>System.Math.Max(0,-Content.Get(u.Kind).Power));
        if(Supply(team)<committedDemand+50)
            return Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PowerPlant&&!u.Ready)
                ? null : Kind.PowerPlant;
        return Kind.PhotonArray;
    }
    internal Kind? PlannedMissileDefense(int team)
    {
        if(!Has(team,Kind.Factory)||!Has(team,Kind.Refinery)||CountWithQueues(team,Kind.Harvester)<1||
           Teams[team].Credits<Content.Get(Kind.Aegis).Cost+350||Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Aegis))return null;
        RememberMissileThreat(team);
        if(Teams[team].MissileThreatUntil<=Time)return null;
        int committedDemand=Units.Where(u=>u.Alive&&u.Team==team).Sum(u=>System.Math.Max(0,-Content.Get(u.Kind).Power));
        if(Supply(team)<committedDemand+30)
            return Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PowerPlant&&!u.Ready)?null:Kind.PowerPlant;
        return Kind.Aegis;
    }

    private void RememberMissileThreat(int team)
    {
        bool observed=Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Kind==Kind.Atlas&&CanSee(team,u))||
            Shells.Any(s=>s.CruiseMissile&&AreHostile(s.Team,team)&&s.Fired<=Time&&s.Impact>Time&&IsVisible(team,
                s.From.Lerp(s.To,Godot.Mathf.Clamp((Time-s.Fired)/System.Math.Max(.001f,s.Impact-s.Fired),0,1))));
        if(observed)Teams[team].MissileThreatUntil=Time+60;
    }

}
