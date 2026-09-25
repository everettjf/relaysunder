using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.HashSet<Vector2I> Water=new();
    public bool SeaWalkable(Vector2I point)=>Water.Contains(point)&&!Rocks.Contains(point);
    public bool Shoreline(Vector2I point)=>Terrain(point)&&new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right}.Any(d=>SeaWalkable(point+d));
    public bool CanMoveTo(Unit unit,Vector2 point)
        =>unit.Airborne?InAirBounds(point)
        :unit.Seaborne?SeaWalkable(Cell(point))
        :Walkable(Cell(point))&&HeightStep(Cell(unit.Position),Cell(point));
    public Vector2 SeaApproach(Vector2 goal,Vector2 from)=>Water.Where(SeaWalkable).OrderBy(p=>((Vector2)p).DistanceSquaredTo(goal)).ThenBy(p=>((Vector2)p).DistanceSquaredTo(from)).ThenBy(p=>p.X).ThenBy(p=>p.Y).Select(p=>(Vector2)p).FirstOrDefault(from);
}
