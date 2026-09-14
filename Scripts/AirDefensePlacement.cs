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
        bool Covers(Vector2 p,Vector2 target)=>p.DistanceSquaredTo(target)<=range*range&&ClearShot(p,target);
        return sites.Where(p=>BuildSiteRequirement(team,Kind.Sentinel,p)=="")
            .Select(p=>new{Position=p,Core=Covers(p,core.Position),Approach=Covers(p,approach),Threats=threats.Count(u=>Covers(p,u.Position)),Assets=assets.Count(u=>Covers(p,u.Position))})
            .OrderByDescending(s=>s.Core).ThenByDescending(s=>s.Approach).ThenByDescending(s=>s.Threats).ThenByDescending(s=>s.Assets)
            .ThenBy(s=>s.Position.DistanceSquaredTo(core.Position)).ThenBy(s=>s.Position.X).ThenBy(s=>s.Position.Y)
            .Select(s=>s.Position);
    }
}
