using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

internal static class AirDefenseSiteRanker
{
    public static IEnumerable<Vector2> Rank(IEnumerable<Vector2> sites,Unit core,Vector2 approach,
        IReadOnlyList<Unit> threats,IReadOnlyList<Unit> assets,float range,
        Func<Vector2,bool> validSite,Func<Vector2,Vector2,bool> clearShot)
    {
        bool Covers(Vector2 site,Vector2 target)=>
            site.DistanceSquaredTo(target)<=range*range&&clearShot(site,target);
        return sites.Where(validSite)
            .Select(site=>new
            {
                Position=site,
                Core=Covers(site,core.Position),
                Approach=Covers(site,approach),
                Threats=threats.Count(target=>Covers(site,target.Position)),
                Assets=assets.Count(target=>Covers(site,target.Position))
            })
            .OrderByDescending(site=>site.Core)
            .ThenByDescending(site=>site.Approach)
            .ThenByDescending(site=>site.Threats)
            .ThenByDescending(site=>site.Assets)
            .ThenBy(site=>site.Position.DistanceSquaredTo(core.Position))
            .ThenBy(site=>site.Position.X)
            .ThenBy(site=>site.Position.Y)
            .Select(site=>site.Position);
    }
}
