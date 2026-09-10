using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    internal int ComputerHarvesterTarget(int team)
    {
        // Preserve the opening/recovery pair. Extra workers require a completed
        // expansion serving a different known, nonempty, reachable mineral field.
        var fields=new HashSet<int>();
        foreach(var refinery in Units.Where(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Refinery).OrderBy(u=>u.Id))
        {
            var exits=new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up}
                .Select(d=>refinery.Position+d*1.2f).Where(p=>Walkable(Cell(p))).ToArray();
            var ore=Ores.Where(o=>!fields.Contains(o.Id)&&IsExplored(team,o.Position)&&KnownOreAmount(team,o)>0&&
                refinery.Position.DistanceTo(o.Position)<5)
                .OrderBy(o=>o.Position.DistanceSquaredTo(refinery.Position))
                .FirstOrDefault(o=>exits.Any(p=>Cell(p)==Cell(o.Position)||FindPath(p,o.Position).Count>0));
            if(ore!=null)fields.Add(ore.Id);
            if(fields.Count>=2)return 4;
        }
        return 2;
    }
}
