using Godot;
using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    public int CountWithQueues(int team,Kind kind)=>Units.Where(u=>u.Alive&&u.Team==team).Sum(u=>(u.Kind==kind?1:0)+u.Queue.Count(q=>q.Kind==kind));
    private bool ProductionExitReaches(Kind kind,Vector2 from,Vector2 point)
    {
        if(!InAirBounds(point))return false;
        if(Content.Get(kind).Layer==CombatLayer.Air)return true;
        bool sea=kind==Kind.Tidebreaker;
        if(!(sea?SeaWalkable(Cell(from))&&SeaWalkable(Cell(point)):Walkable(Cell(from))&&Walkable(Cell(point))))return false;
        return Cell(from)==Cell(point)||FindPath(from,point,sea).Count>0;
    }
    public bool CanSetRally(Unit producer,Vector2 point)
    {
        if(!producer.Ready||!InAirBounds(point)||!Content.Troops.Any(k=>Content.Get(k).Producer==producer.Kind))return false;
        var kind=producer.Kind==Kind.Shipyard?Kind.Tidebreaker:producer.Kind==Kind.DroneBay?Kind.Wisp:Kind.Infantry;
        return new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up}
            .Any(d=>ProductionExitReaches(kind,producer.Position+d*1.2f,point));
    }
    public bool InAirBounds(Vector2 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&p.X>=0&&p.Y>=0&&p.X<Width&&p.Y<Height;
    public record ScoutSite(int id,float x,float y);
    // Public map sectors, independent of hidden enemy state. IDs are not unit IDs.
    public ScoutSite[] ScoutSites()=>ExpandedMap?new[]{new ScoutSite(30000,RelayPosition.X,RelayPosition.Y),
        new ScoutSite(30001,Width*.3f,Height*.3f),new ScoutSite(30002,Width*.7f,Height*.7f),
        new ScoutSite(30003,Width*.3f,Height*.7f),new ScoutSite(30004,Width*.7f,Height*.3f)}:new[]{new ScoutSite(30000,RelayPosition.X,RelayPosition.Y),
        new ScoutSite(30001,8,4),new ScoutSite(30002,15,16),new ScoutSite(30003,8,16),new ScoutSite(30004,15,4)};
    public bool TryScoutSite(int id,out Vector2 point)
    {
        var site=ScoutSites().FirstOrDefault(s=>s.id==id);point=site==null?Vector2.Zero:new(site.x,site.y);return site!=null;
    }
}
public partial class Main
{
    private Vector2 UnitScreen(Unit u)=>Project(u.Position)+(u.Airborne?new Vector2(0,-25)*(drawingBattle?1:battleZoom):Vector2.Zero);
    private static readonly Vector2[] RotorOffsets={new(-12,-5),new(12,5),new(-12,5),new(12,-5)};
    private void DrawWisp(Unit u,Vector2 p,Color color)
    {
        if(u.Kind==Kind.Lifter)
        {
            DrawLifter(u,p,color);
            return;
        }
        if(u.Kind==Kind.Skyhammer)
        {
            DrawSkyhammer(u,p,color);
            return;
        }
        if(u.Kind==Kind.Marauder)
        {
            DrawMarauder(u,p,color);
            return;
        }
        if(!DrawCachedDrone(u,p))DrawDroneBody(this,p,color);
        if(u.Kind==Kind.Hornet)
        {
            var nose=new Vector2(u.Facing.X-u.Facing.Y,(u.Facing.X+u.Facing.Y)*.57f).Normalized();
            var side=new Vector2(-nose.Y,nose.X)*2.2f;
            DrawMultiline(new[]{p+side+nose*4,p+side+nose*16,p-side+nose*4,p-side+nose*16},new Color("4a6072"),3,true);
            DrawMultiline(new[]{p+side+nose*12,p+side+nose*16,p-side+nose*12,p-side+nose*16},new Color("ffd19a"),1.3f,true);
        }
    }
}

public partial class Main
{
    // A swept-wing strike fighter: it banks along its heading and shows an afterburner while it runs.
    private void DrawSkyhammer(Unit u,Vector2 p,Color color)
    {
        var body=new Color("b7ab92");var dark=new Color("29383e");
        var nose=new Vector2(u.Facing.X-u.Facing.Y,(u.Facing.X+u.Facing.Y)*.57f).Normalized();
        if(nose.LengthSquared()<.1f)nose=Vector2.Right;
        var side=new Vector2(-nose.Y,nose.X);
        Vector2 P(float x,float y)=>p+nose*x+side*y;
        // Broad swept wings distinguish the strike fighter from the interceptor's
        // narrow dart profile and remain visible at ordinary battlefield zoom.
        DrawColoredPolygon(new[]{P(17,0),P(4,-3),P(-5,-16),P(-10,-16),P(-7,-4),
            P(-13,-6),P(-11,0),P(-13,6),P(-7,4),P(-10,16),P(-5,16),P(4,3)},body);
        DrawColoredPolygon(new[]{P(17,0),P(4,-2.5f),P(-10,-2.5f),P(-12,0),P(-10,2.5f),P(4,2.5f)},new Color("e0d3b7"));
        DrawMultiline(new[]{P(-7,-14),P(-3,-6),P(-7,14),P(-3,6)},color,2.2f,true);
        DrawMultiline(new[]{P(-10,-5),P(-7,-3),P(-10,5),P(-7,3)},dark,1.3f,true);
        DrawLine(P(5,0),P(11,0),new Color("244653"),2.7f,true);
        // The pass reads at a glance: a bright exhaust while the run lasts.
        if(sim!=null&&u.PassUntil>sim.Time)
        {
            DrawArc(p-nose*11,5,0,Mathf.Tau,18,new Color("ffd19a",.85f),2,true);
            DrawLine(p-nose*9,p-nose*20,new Color("ffb066",.6f),3,true);
        }
        DrawCircle(p-nose*2,1.1f,color.Lightened(.3f));
    }
    // The gunship: the shared rotor body with stub wings and a chin gun, so it reads as a flying gun platform.
    private void DrawMarauder(Unit u,Vector2 p,Color color)
    {
        var nose=new Vector2(u.Facing.X-u.Facing.Y,(u.Facing.X+u.Facing.Y)*.57f).Normalized();
        if(nose.LengthSquared()<.1f)nose=Vector2.Right;
        var side=new Vector2(-nose.Y,nose.X);
        Vector2 P(float x,float y)=>p+nose*x+side*y;
        // Short armored wings and twin weapon pods sit below the rotor body.
        for(int sign=-1;sign<=1;sign+=2)
        {
            DrawProjectedQuad(this,new Color("9b907b"),P(-4,sign*4),P(2,sign*4),P(0,sign*22),P(-5,sign*22));
            DrawProjectedQuad(this,new Color("29383e"),P(-6,sign*18),P(7,sign*18),P(7,sign*23),P(-6,sign*23));
            DrawLine(P(-4,sign*20.5f),P(3,sign*20.5f),new Color("d2c6ac"),2,true);
            DrawLine(P(5,sign*19),P(5,sign*22),color,1.3f,true);
        }
        if(!DrawCachedDrone(u,p))DrawDroneBody(this,p,color);
        DrawLine(p+nose*2,p+nose*11,new Color("22303c"),2.4f,true);
        DrawCircle(p+nose*11,1.6f,new Color("ffd19a"));
    }
}
