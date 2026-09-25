using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    internal bool LegacyAirDefensePlacement;
    internal IEnumerable<Vector2> AirDefenseSites(int team,IEnumerable<Vector2> sites)
    {
        var core=Base(team);
        var approach=core.Position+(EnemyBase(team).Position-core.Position).Normalized()*5;
        var threats=Units.Where(u=>AreHostile(u.Team,team)&&u.Ready&&u.Airborne&&CanSee(team,u)).ToArray();
        var assets=Units.Where(u=>u.Team==team&&u.Ready&&u.Building).ToArray();
        float range=new Unit{Kind=Kind.Sentinel}.Range;
        return AirDefenseSiteRanker.Rank(sites,core,approach,threats,assets,
            range,site=>BuildSiteRequirement(team,Kind.Sentinel,site)=="",ClearShot);
    }
}
