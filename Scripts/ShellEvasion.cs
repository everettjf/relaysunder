using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    private bool TryEvadeShell(Unit unit)
    {
        if(Shells.Count==0||unit.AiLevel==0||unit.Airborne)return false;
        var threats=Shells.Where(s=>AreHostile(s.Team,unit.Team)&&s.Impact>Time&&IsVisible(unit.Team,s.To)).ToArray();
        if(!threats.Any(s=>unit.Position.DistanceTo(s.To)<=.85f))return false;
        if(RuleRetreatInProgress(unit))return true;
        var destinations=from x in Enumerable.Range(-2,5)
                         from y in Enumerable.Range(-2,5)
                         let point=Cell(unit.Position)+new Vector2I(x,y)
                         where CanMoveTo(unit,point)&&threats.All(s=>((Vector2)point).DistanceTo(s.To)>1.1f)
                         orderby ((Vector2)point).DistanceSquaredTo(unit.Position),point.X,point.Y
                         select (Vector2)point;
        foreach(var destination in destinations)
        {
            if(FindPath(unit.Position,destination,unit.Seaborne).Count==0)continue;
            bool resume=IsComputer(unit.Team)&&unit.Source=="Rules"&&unit.Action=="advance";
            RuleOrder(unit,"retreat",destination,"Emergency: evade incoming artillery");
            unit.ResumeGroundAdvance=resume;return true;
        }
        return false;
    }
}
