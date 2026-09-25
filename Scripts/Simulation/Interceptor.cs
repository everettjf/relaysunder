using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    private void TickInterceptorStandingOrder(Unit unit,bool critical)
    {
        if(unit.Kind!=Kind.Kestrel||critical)return;
        bool intercept=unit.Source=="Rules"&&unit.Action=="attack";
        bool idle=unit.Action=="hold"&&unit.Source is "Pending" or "Rules";
        bool rallied=unit.Source=="Rally"&&unit.Action=="move"&&unit.Path.Count==0;
        if(!intercept&&!idle&&!rallied)return;
        var current=Get(unit.Target);
        if(intercept&&current!=null&&AreHostile(current.Team,unit.Team)&&current.Airborne&&CanSee(unit.Team,current)&&unit.Position.DistanceTo(current.Position)<=6)return;
        var target=Units.Where(enemy=>enemy.Ready&&AreHostile(enemy.Team,unit.Team)&&enemy.Airborne&&CanSee(unit.Team,enemy)&&unit.Position.DistanceTo(enemy.Position)<=6)
            .OrderByDescending(enemy=>enemy.Kind==Kind.Hornet).ThenBy(enemy=>unit.Position.DistanceSquaredTo(enemy.Position)).ThenBy(enemy=>enemy.Id).FirstOrDefault();
        if(target!=null)
        {
            Order(unit,"attack",target.Id,target.Position,"Intercept visible hostile aircraft");unit.Source="Rules";
        }
        else if(intercept||rallied)RuleOrder(unit,"hold",unit.Position,"Air patrol: holding current sector");
    }
}
