// Bridges.cs — 规则 revision 29：在狭窄水道上确定性地架设可摧毁的桥，地面单位可通行，船只从桥下通过；工程师可修复。
// 学习顺序：Scripts/Simulation/TechSites.cs → Scripts/Simulation/Walls.cs → 当前文件。
// 使用方式：TickBridges 在世界阶段首次运行时按地图放置桥梁；桥面格经 Terrain 视为陆地。桥梁受显式攻击（AttackBridge，经 AttackBridgeCommand 记录回放）、炮弹与导弹落点及战术弹头伤害；被毁时桥上的地面单位一同坠毁，所有地面单位重新寻路。
// 阅读入口：PlaceBridges、AttackBridge、TickBridgeAttack、DamageBridgesAt、RepairBridge。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>架在水道上的桥。Deck 为桥面格，EndA/EndB 为两端岸上的格子；Hp 为 0 表示已断。</summary>
public sealed class Bridge(int id,Vector2I[] deck,Vector2I endA,Vector2I endB,float maxHp)
{
    public int Id=id;
    public Vector2I[] Deck=deck;
    public Vector2I EndA=endA,EndB=endB;
    public float MaxHp=maxHp,Hp=maxHp;
    public bool Intact=>Hp>0;
    public Vector2 Center=>((Vector2)EndA+(Vector2)EndB)*.5f;
    public bool Horizontal=>EndA.Y==EndB.Y;
}

// Authored spans use the same IDs and lifecycle as automatically placed bridges. A null list retains
// the existing terrain search. An explicit empty list preserves source maps with no bridges.
public sealed partial class Simulation
{
    public const int BridgeIdBase=23000,MaxBridges=3;
    public const float BridgeHealth=1200;
    public readonly List<Bridge> Bridges=new();
    public bool BridgesPlaced;
    // Intact deck cells; Terrain treats them as land. Rebuilt whenever a bridge falls or is repaired.
    private readonly HashSet<Vector2I> bridgeDeck=new();
    // Bumped on every change so cached routing knows the terrain moved.
    public int BridgeEpoch;
    private readonly Dictionary<int,int> bridgeAttacks=new();

    public Bridge? GetBridge(int id)=>id>=BridgeIdBase&&id<BridgeIdBase+1000?Bridges.FirstOrDefault(b=>b.Id==id):null;
    public bool BridgeDeckAt(Vector2I cell)=>bridgeDeck.Contains(cell);
    public Bridge? BridgeAt(Vector2I cell)=>Bridges.FirstOrDefault(b=>b.Deck.Contains(cell));
    internal IReadOnlyDictionary<int,int> BridgeAttacks=>bridgeAttacks;

    private void TickBridges()
    {
        if(!Rules.Bridges)return;
        if(!BridgesPlaced){PlaceBridges();BridgesPlaced=true;RebuildBridgeDeck();}
    }

    private void RebuildBridgeDeck()
    {
        bridgeDeck.Clear();
        foreach(var bridge in Bridges)if(bridge.Intact)foreach(var cell in bridge.Deck)bridgeDeck.Add(cell);
        BridgeEpoch++;
    }

    // Ground steps between two land cells, up to a cap; unreachable counts as the cap.
    private int GroundDistance(Vector2I from,Vector2I to,int cap)
    {
        if(from==to)return 0;
        var seen=new HashSet<Vector2I>{from};var frontier=new List<Vector2I>{from};
        for(int step=1;step<=cap&&frontier.Count>0;step++)
        {
            var next=new List<Vector2I>();
            foreach(var cell in frontier)
                foreach(var d in new[]{Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up})
                {
                    var n=cell+d;
                    if(!seen.Add(n)||!Terrain(n)||!HeightStep(cell,n))continue;
                    if(n==to)return step;
                    next.Add(n);
                }
            frontier=next;
        }
        return cap;
    }

    private void PlaceBridges()
    {
        if (Map.AuthoredBridges is {} spans)
        {
            foreach (var span in spans)
                if (CanPlaceAuthoredBridge(span))
                    Bridges.Add(new(BridgeIdBase + Bridges.Count, span.Deck().ToArray(), span.EndA, span.EndB, BridgeHealth));
            return;
        }
        if(Water.Count==0)return;
        var cores=Units.Where(u=>u.Kind==Kind.Base).Select(u=>u.Position).ToArray();
        var candidates=new List<(int Benefit,Vector2I[] Deck,Vector2I A,Vector2I B)>();
        bool Land(Vector2I c)=>Terrain(c)&&!IsRamp(c);
        foreach(bool horizontal in new[]{true,false})
        {
            int outer=horizontal?Height:Width,inner=horizontal?Width:Height;
            for(int o=1;o<outer-1;o++)
            for(int i=1;i<inner-1;i++)
            {
                Vector2I At(int k)=>horizontal?new(k,o):new(o,k);
                if(!Land(At(i-1))||!Water.Contains(At(i)))continue;
                int end=i;while(end<inner-1&&Water.Contains(At(end)))end++;
                int length=end-i;
                if(length<2||length>6||!Land(At(end)))continue;
                var deck=Enumerable.Range(i,length).Select(At).ToArray();
                var a=At(i-1);var b=At(end);
                // The run has to cross a channel, not run along it: every deck cell has water on at least one side.
                var side=horizontal?Vector2I.Down:Vector2I.Right;
                if(!deck.All(c=>Water.Contains(c+side)||Water.Contains(c-side)))continue;
                int level=ElevationAt(a);
                if(ElevationAt(b)!=level||deck.Any(c=>ElevationAt(c)!=level))continue;
                if(cores.Any(core=>core.DistanceTo(((Vector2)a+(Vector2)b)*.5f)<8))continue;
                int benefit=GroundDistance(a,b,400)-length-1;
                if(benefit<24)continue;
                candidates.Add((benefit,deck,a,b));
            }
        }
        foreach(var c in candidates.OrderByDescending(c=>c.Benefit).ThenBy(c=>c.Deck.Length).ThenBy(c=>c.A.Y).ThenBy(c=>c.A.X).ThenBy(c=>c.B.Y))
        {
            if(Bridges.Count>=MaxBridges)break;
            var center=((Vector2)c.A+(Vector2)c.B)*.5f;
            if(Bridges.Any(b=>b.Center.DistanceTo(center)<14))continue;
            Bridges.Add(new(BridgeIdBase+Bridges.Count,c.Deck,c.A,c.B,BridgeHealth));
        }
    }

    /// <summary>Checks whether the authored deck still connects flat dry banks across water.</summary>
    internal bool CanPlaceAuthoredBridge(MapBridgeSpan span)
    {
        int level = ElevationAt(span.EndA);
        return Terrain(span.EndA) && !Water.Contains(span.EndA) && Terrain(span.EndB) && !Water.Contains(span.EndB) &&
            ElevationAt(span.EndB) == level &&
            span.Deck().All(cell => Water.Contains(cell) && !Rocks.Contains(cell) && ElevationAt(cell) == level);
    }

    internal void PreviewAuthoredBridges()
    {
        if (Map.AuthoredBridges != null) TickBridges();
    }

    /// <summary>The land cell at either end nearest to a point (where units stand to reach the bridge).</summary>
    public Vector2I BridgeEndNear(Bridge bridge,Vector2 point)=>
        ((Vector2)bridge.EndA).DistanceSquaredTo(point)<=((Vector2)bridge.EndB).DistanceSquaredTo(point)?bridge.EndA:bridge.EndB;

    private static Vector2 NearestDeckPoint(Bridge bridge,Vector2 from)=>
        bridge.Deck.Select(c=>(Vector2)c).OrderBy(p=>p.DistanceSquaredTo(from)).ThenBy(p=>p.X).ThenBy(p=>p.Y).First();

    public bool CanAttackBridge(Unit unit)=>Rules.Bridges&&unit.Alive&&unit.Ready&&!unit.Building&&unit.Armed&&
        Combat.Supports(unit.Variant.Economy.Targets,CombatLayer.Ground)&&unit.Kind is not (Kind.Artillery or Kind.Atlas);

    /// <summary>Order a unit to fire on an intact, explored bridge until it falls.</summary>
    public bool AttackBridge(Unit unit,int bridgeId,out string message,bool record=true)
    {
        message=GameText.T("Bridge unavailable");
        if(Finished||!CanAttackBridge(unit)||GetBridge(bridgeId) is not {Intact:true} bridge||!IsExplored(unit.Team,bridge.Center))return false;
        var point=NearestDeckPoint(bridge,unit.Position);
        var goal=unit.Airborne||unit.Position.DistanceTo(point)<=unit.Range?unit.Position:(Vector2)BridgeEndNear(bridge,unit.Position);
        Order(unit,"move",-1,goal,"Attack bridge",true,record:false);
        bridgeAttacks[unit.Id]=bridgeId;
        if(record&&Recording)Replay.Add(new(TickIndex,unit.Id,"bridge-attack",bridgeId,0,0,"Attack bridge",false){Owner=unit.Team});
        message="";return true;
    }

    // Runs inside TickUnit for a unit with a bridge order: close to weapon range of the nearest deck cell, then fire
    // with the weapon's structure damage until the bridge is down. Any new order clears the bridge order.
    private bool TickBridgeAttack(Unit unit,float dt)
    {
        if(!Rules.Bridges||!bridgeAttacks.TryGetValue(unit.Id,out int id))return false;
        if(GetBridge(id) is not {Intact:true} bridge||!unit.Alive){bridgeAttacks.Remove(unit.Id);return false;}
        var point=NearestDeckPoint(bridge,unit.Position);
        if(unit.Position.DistanceTo(point)<=unit.Range+.5f)
        {
            unit.Path.Clear();unit.Goal=unit.Position;
            if(unit.Cooldown<=0&&unit.DisabledUntil<=Time)
            {
                Shots.Add(new(unit.Position,point,false,Time,SourceKind:unit.Kind,SourceFaction:unit.Faction));
                DamageBridge(bridge,unit.Variant.Weapon.StructureDamage*RankDamage(unit),unit.Team);
                unit.Cooldown=Combat.Reload(unit);
            }
            return true;
        }
        TickUnitMovement(unit,null,dt);return true;
    }

    internal void ClearBridgeOrder(int unitId)=>bridgeAttacks.Remove(unitId);

    private void DamageBridge(Bridge bridge,float damage,int team)
    {
        if(!bridge.Intact||damage<=0)return;
        bridge.Hp=MathF.Max(0,bridge.Hp-damage);
        if(bridge.Intact)return;
        // The deck goes: anything standing on it falls into the water, and every ground route is planned again.
        RebuildBridgeDeck();
        foreach(var unit in Units.Where(u=>u.Alive&&!u.Building&&!u.Airborne&&!u.Seaborne&&bridge.Deck.Contains(Cell(u.Position))).ToArray())
            ApplyDamage(unit,unit.Hp+1,team);
        foreach(var id in bridgeAttacks.Where(e=>e.Value==bridge.Id).Select(e=>e.Key).ToArray())bridgeAttacks.Remove(id);
        foreach(var u in Units.Where(u=>u.Alive&&!u.Building&&!u.Airborne&&!u.Seaborne))Destination(u,u.Goal);
        Notice=GameText.T("A bridge has been destroyed.");
    }

    /// <summary>Area damage from shells, missiles and blasts to any intact bridge with a deck cell in the radius.</summary>
    internal void DamageBridgesAt(Vector2 point,float radius,float damage,int team)
    {
        if(!Rules.Bridges)return;
        foreach(var bridge in Bridges.Where(b=>b.Intact&&b.Deck.Any(c=>((Vector2)c).DistanceTo(point)<=radius+.5f)).ToArray())
            DamageBridge(bridge,damage,team);
    }

    // An engineer that reaches either end restores the bridge to full strength, standing or fallen.
    internal void RepairBridge(Bridge bridge,int team)
    {
        bool fallen=!bridge.Intact;
        bridge.Hp=bridge.MaxHp;
        if(fallen)
        {
            RebuildBridgeDeck();
            foreach(var u in Units.Where(u=>u.Alive&&!u.Building&&!u.Airborne&&!u.Seaborne))Destination(u,u.Goal);
        }
        if(team==LocalHumanOwner)Notice=GameText.T(fallen?"Bridge rebuilt.":"Bridge repaired.");
    }
}
