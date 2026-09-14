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
public partial class Main
{
    private void DrawKestrel(Unit unit,Vector2 position,Color teamColor)
    {
        var forward=new Vector2(unit.Facing.X-unit.Facing.Y,(unit.Facing.X+unit.Facing.Y)*.57f).Normalized();
        if(forward.LengthSquared()<.1f)forward=Vector2.Right;
        var side=new Vector2(-forward.Y,forward.X);
        Vector2 P(float x,float y)=>position+(forward*x+side*y)*.85f;
        DrawColoredPolygon(new[]{P(23,0),P(-7,-14),P(-3,-5),P(-19,-7),P(-14,0),P(-19,7),P(-3,5),P(-7,14)},new Color("9b907b"));
        DrawColoredPolygon(new[]{P(23,0),P(-10,-4),P(-15,0),P(-10,4)},new Color("e0d3b7"));
        // Broad wing markings identify allegiance even when exhaust and gunfire overlap.
        DrawMultiline(new[]{P(-6,-11),P(1,-4),P(-6,11),P(1,4)},teamColor,3,true);
        DrawLine(P(6,0),P(13,0),new Color("244653"),2.5f,true);
        DrawMultiline(new[]{P(-14,-3),P(-22,-3),P(-14,3),P(-22,3)},new Color("80eaff"),2.5f,true);
    }
}
