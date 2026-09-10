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
