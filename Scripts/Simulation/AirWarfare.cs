// AirWarfare.cs — 实现空军目标、编队、出厂与空地战斗相关规则。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：NearbyAirFocusTarget、QueueFragmentation、ProductionExitReaches、CanSetRally。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：实现空军目标、编队、出厂与空地战斗相关规则；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal Unit? NearbyAirFocusTarget(Unit aircraft)
    {
        if(!Rules.AirFormation||aircraft.Kind!=Kind.Hornet||aircraft.Faction!=Faction.Resonance||
            aircraft.Source!="Rules"||aircraft.Action!="advance"||aircraft.Target>=0||aircraft.ServiceBay>=0||
            aircraft.Hp<aircraft.MaxHp*.5f||aircraft.DisabledUntil>Time)return null;
        return SafeAirFocusTarget(aircraft);
    }
    // Split from the guard above, which every unit passes through every tick: the query captures the aircraft,
    // and C# allocates that capture on entry to the method that declares it.
    private Unit? SafeAirFocusTarget(Unit aircraft)
    {
        foreach(var target in Units.Where(t=>t.Alive&&t.Position.DistanceSquaredTo(aircraft.Position)<=Mathf.Pow(aircraft.Range+1.2f,2)&&
            CanSee(aircraft.Team,t)&&ResonanceFocusActive(aircraft,t)&&ClearWeaponLine(aircraft,t))
            .OrderBy(t=>t.Position.DistanceSquaredTo(aircraft.Position)).ThenBy(t=>t.Id))
        {
            var approach=aircraft.Position.MoveToward(target.Position,Math.Max(0,aircraft.Position.DistanceTo(target.Position)-aircraft.Range*.9f));
            bool unsafeApproach=Units.Any(e=>e.Ready&&e.DisabledUntil<=Time&&AreHostile(aircraft.Team,e.Team)&&Combat.CanTarget(e,aircraft)&&CanSee(aircraft.Team,e)&&
                Geometry2D.GetClosestPointToSegment(e.Position,aircraft.Position,approach).DistanceTo(e.Position)<=e.Range+.5f);
            if(!unsafeApproach)return target;
        }
        return null;
    }
    // Fragmentation is part of the same simultaneous volley as the raider's direct hit, so it is
    // queued with it rather than applied inside the firing unit's own turn.
    private void QueueFragmentation(Unit aircraft,Unit primary)
        =>QueueFragmentation(aircraft,primary.Position,primary.Id);
    // A window impact has no Unit ID; use the same simultaneous fragmentation rules.
    private void QueueFragmentation(Unit aircraft,Vector2 impact,int primaryId)
    {
        if(!Rules.Fragmentation||aircraft.Kind!=Kind.Hornet||aircraft.Faction!=Faction.Bastion)return;
        foreach(var victim in Units.Where(u=>u.Alive&&u.Id!=primaryId&&u.Kind is Kind.Infantry or Kind.Rocket&&
            AreHostile(aircraft.Team,u.Team)&&u.Position.DistanceSquaredTo(impact)<=.65f*.65f).ToArray())
        {
            QueueFragmentationDamage(victim,Combat.Damage(aircraft,victim)*.5f,aircraft.Team,aircraft);
            Shots.Add(new(victim.Position,victim.Position,false,Time,false,false,SourceKind:Kind.Hornet,SourceFaction:aircraft.Faction));
        }
    }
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
            .Any(d=>ProductionExitReaches(kind,producer.Position+d*(1.2f+StructureReach(producer.Kind,d)),point));
    }
    public bool InAirBounds(Vector2 p)=>float.IsFinite(p.X)&&float.IsFinite(p.Y)&&p.X>=0&&p.Y>=0&&p.X<Width&&p.Y<Height;
    /// <summary>侦察目标的稳定标识与世界坐标。</summary>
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
