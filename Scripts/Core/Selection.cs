using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

public static class Selection
{
    // A click chooses one closest visible anchor. Ties follow the visual stack.
    public static Unit? Pick(IEnumerable<Unit> units,Vector2 point,Func<Unit,Vector2> screen,float zoom=1)
        =>units.Where(u=>u.Alive&&screen(u).DistanceSquaredTo(point)<(u.Building?900:484)*zoom*zoom)
            .OrderBy(u=>screen(u).DistanceSquaredTo(point))
            .ThenByDescending(u=>u.Airborne)
            .ThenByDescending(u=>u.Position.X+u.Position.Y)
            .ThenByDescending(u=>u.Id).FirstOrDefault();
}
