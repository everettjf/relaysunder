using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    // Choose where to create a new worker; never reassign an existing player's task.
    public Unit? PreferredMiningProducer(int team)
    {
        var candidates=Units.Where(b=>b.Team==team&&b.Ready&&b.Kind==Kind.Refinery).ToArray();
        if(candidates.Length<=1)return candidates.FirstOrDefault();
        Ore? Field(Unit b)
        {
            if(RefineryRallyOre(b) is { } assigned)return assigned;
            var exits=new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up}
                .Select(d=>b.Position+d*1.2f).Where(p=>Walkable(Cell(p))).ToArray();
            return Ores.Where(o=>IsExplored(team,o.Position)&&KnownOreAmount(team,o)>0&&b.Position.DistanceTo(o.Position)<5)
                .OrderBy(o=>o.Position.DistanceSquaredTo(b.Position))
                .FirstOrDefault(o=>exits.Any(p=>Cell(p)==Cell(o.Position)||FindPath(p,o.Position).Count>0));
        }
        var fields=candidates.ToDictionary(b=>b.Id,Field);
        int Load(Ore? ore)=>ore==null?int.MaxValue:
            Units.Count(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Harvester&&u.Target==ore.Id)+
            candidates.Where(b=>fields[b.Id]?.Id==ore.Id).Sum(b=>b.Queue.Count(q=>q.Kind==Kind.Harvester));
        return candidates.OrderBy(b=>b.Queue.Count>=5||b.DisabledUntil>Time)
            .ThenBy(b=>fields[b.Id]==null).ThenBy(b=>Load(fields[b.Id]))
            .ThenBy(b=>b.Queue.Count).ThenBy(b=>b.Id).FirstOrDefault();
    }
}
