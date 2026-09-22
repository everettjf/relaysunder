using Godot;
using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    // New-match opt-in. Positions and radii are saved with each deposit, so archived
    // games keep their exact resource locations and small footprints.
    private void ExpandOreFields()
    {
        for(int i=0;i<Ores.Count;i++)
        {
            var ore=Ores[i];ore.FieldRadius=3.2f;
            if(i>=Teams.Length)continue; // Keep contested expansion resources in the interior.
            var home=Units.Where(u=>u.Kind==Kind.Base).OrderBy(u=>u.Position.DistanceSquaredTo(ore.Position)).First().Position;
            if(home.DistanceTo(ore.Position)>8)continue;
            var outward=(ore.Position-home).Normalized();
            for(int step=2;step>=1;step--)
            {
                var point=(Vector2)Cell(ore.Position+outward*step);
                float Edge(Vector2 p)=>Math.Min(Math.Min(p.X,Width-1-p.X),Math.Min(p.Y,Height-1-p.Y));
                if(Edge(point)<2.5f||Edge(point)>=Edge(ore.Position)||!Walkable(Cell(point))||
                    Ores.Any(o=>o!=ore&&o.Position.DistanceTo(point)<7)||FindPath(home+outward*2,point).Count==0)continue;
                ore.Position=point;break;
            }
        }
    }
}
