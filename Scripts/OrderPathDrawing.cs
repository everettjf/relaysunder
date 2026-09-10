using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private void DrawSelectedOrderPaths()
    {
        // A friendly plan is known even where terrain is unexplored. Draw it above
        // fog; the fixed HUD, minimap and child UI panels still draw over this pass.
        foreach(var unit in sim.Units.Where(u=>u.Ready&&u.Team==0&&selected.Contains(u.Id)&&u.Path.Count>0))
        {
            var last=UnitScreen(unit);
            foreach(var waypoint in unit.Path)
            {
                var point=Project(waypoint);
                DrawLine(last,point,new Color(cyan,.45f),1,true);last=point;
            }
            DrawArc(last,5,0,Mathf.Tau,16,cyan,1,true);
            DrawCircle(last,2,cyan);
        }
    }
}
