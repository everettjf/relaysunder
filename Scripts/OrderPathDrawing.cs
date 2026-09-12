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
            // Shift-queued goals continue the plan as a fainter chain, so the whole route is visible.
            foreach(var order in unit.Orders)
            {
                var point=Project(order.Goal);
                DrawLine(last,point,new Color(cyan,.22f),1,true);
                DrawArc(point,4,0,Mathf.Tau,12,new Color(cyan,.5f),1,true);
                last=point;
            }
        }
        // A unit that is standing still can still hold a queued plan.
        foreach(var unit in sim.Units.Where(u=>u.Ready&&u.Team==0&&selected.Contains(u.Id)&&u.Path.Count==0&&u.Orders.Count>0))
        {
            var last=UnitScreen(unit);
            foreach(var order in unit.Orders)
            {
                var point=Project(order.Goal);
                DrawLine(last,point,new Color(cyan,.22f),1,true);
                DrawArc(point,4,0,Mathf.Tau,12,new Color(cyan,.5f),1,true);
                last=point;
            }
        }
    }
}
