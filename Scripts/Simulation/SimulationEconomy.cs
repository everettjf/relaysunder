// SimulationEconomy.cs — 校验和执行建造、招募、取消与经济进度。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：BuildRequirement、CanBuild、BuildSiteRequirement、Build。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// 本分文件负责：校验和执行建造、招募、取消与经济进度；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public string BuildRequirement(int team,Kind kind)
    {
        if(!Content.Buildings.Contains(kind))return "Not a buildable structure.";
        var variant=FactionRoster.Get(Teams[team].Faction,kind);
        var definition=variant.Economy;
        // Stable rejection keys are shared by UI and computer planning. Legacy scenarios retain all technology.
        if(!variant.Available)return $"{definition.Owner} technology only.";
        if(kind==Kind.Radar&&!Rules.RadarStation)return "Radar station is not part of these rules.";
        if(kind==Kind.Wall&&!Rules.Walls)return "Walls are not part of these rules.";
        if(Finished||!Base(team).Alive)return "No command core.";
        if(Teams[team].Credits<definition.Cost)return "Insufficient credits.";
        if(definition.Prereq is { } prereq&&!Has(team,prereq))
            return $"Requires completed {Content.Get(prereq).Name.ToLowerInvariant()}.";
        if(kind==Kind.Shipyard&&Water.Count==0)return "This map has no navigable sea.";
        return "";
    }
    public string CanBuild(int team,Kind kind,Vector2 p)
    {
        string requirement=BuildRequirement(team,kind);if(requirement!="")return requirement;
        return BuildSiteRequirement(team,kind,p);
    }
    internal string BuildSiteRequirement(int team,Kind kind,Vector2 p)
    {
        if(!Terrain(Cell(p))||bridgeDeck.Contains(Cell(p)))return "Invalid terrain.";
        // Revision 31: the whole footprint has to stand on land (a shipyard's piers may reach over water) and
        // nothing may be standing on it.
        if(Rules.StructureFootprints)
        {
            // The footprint is listed once per site; the old query re-enumerated it for every unit, which at a
            // computer owner's turn on a large map (thousands of candidate sites, hundreds of units) was most of
            // the director's cost and allocation.
            siteCells.Clear();
            foreach(var cell in StructureCells(kind,p))
            {
                if(!(Terrain(cell)||kind==Kind.Shipyard&&Water.Contains(cell)&&!Rocks.Contains(cell))||bridgeDeck.Contains(cell))return "Invalid terrain.";
                siteCells.Add(cell);
            }
            if(placementIndexValid)
            {
                foreach(var cell in siteCells)
                    if(placementCells.TryGetValue(cell,out var standing)&&standing.Count>0)return "Area occupied.";
            }
            else
                foreach(var u in Units)
                    if(u.Alive&&!u.Building&&!u.Airborne&&!u.Seaborne&&siteCells.Contains(Cell(u.Position)))return "Area occupied.";
        }
        if(kind==Kind.Shipyard&&!Shoreline(Cell(p)))return "Shipyard requires a shoreline.";
        if(!InBuildArea(team,p))return "Build near a completed friendly structure or capture the relay.";
        if(p.DistanceTo(Base(team).Position)>6.5f&&!IsVisible(team,p))return "Scout the forward construction site first.";
        if(p.DistanceTo(RelayPosition)<2)return "Keep the relay approach clear.";
        // First match in roster order, as the query it replaces: the message depends on what blocks first.
        if(placementIndexValid)
        {
            // Every separation threshold is below the four-cell bucket, so the nine buckets around the site hold
            // every unit that can block it; the earliest roster index among them is the unit the scan would find.
            Unit? blocker=null;int blockerIndex=int.MaxValue;var key=PlacementBucket(p);
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                if(placementBuckets.TryGetValue(key+new Vector2I(x,y),out var bucket))
                    foreach(var (u,index) in bucket)
                        if(index<blockerIndex&&u.Position.DistanceTo(p)<(u.Building?BuildingSeparation(kind,u.Kind):0.85f)){blocker=u;blockerIndex=index;}
            if(blocker!=null)return blocker.Building?"Leave more space between buildings.":"Area occupied.";
        }
        else
            foreach(var u in Units)
                if(u.Alive&&!u.Airborne&&u.Position.DistanceTo(p)<(u.Building?BuildingSeparation(kind,u.Kind):0.85f))
                    return u.Building?"Leave more space between buildings.":"Area occupied.";
        if(Ores.Any(o=>o.Position.DistanceTo(p)<Math.Max(1.8f,o.FieldRadius+.3f)))return "Too close to ore.";
        return "";
    }
    private readonly List<Vector2I> siteCells=new();
    // Placement index for the director's site scan: alive non-airborne units by four-cell bucket with their
    // roster index, and standing ground units by exact cell. It exists only between BeginPlacementScan and
    // EndPlacementScan, during which nothing moves, spawns or dies (the scan stops at its first successful
    // build), so each site is answered from a few buckets instead of a pass over every unit. Every other
    // caller - the player's placement preview included - still scans the live roster.
    private readonly Dictionary<Vector2I,List<(Unit Unit,int Index)>> placementBuckets=new();
    private readonly Dictionary<Vector2I,List<Unit>> placementCells=new();
    private bool placementIndexValid;
    private static Vector2I PlacementBucket(Vector2 point)=>new((int)MathF.Floor(point.X/4),(int)MathF.Floor(point.Y/4));
    private void BeginPlacementScan()
    {
        foreach(var bucket in placementBuckets.Values)bucket.Clear();
        foreach(var cell in placementCells.Values)cell.Clear();
        int index=0;
        foreach(var u in Units)
        {
            if(u.Alive&&!u.Airborne)
            {
                var key=PlacementBucket(u.Position);
                if(!placementBuckets.TryGetValue(key,out var bucket))placementBuckets[key]=bucket=new();
                bucket.Add((u,index));
                if(!u.Building&&!u.Seaborne)
                {
                    var cell=Cell(u.Position);
                    if(!placementCells.TryGetValue(cell,out var standing))placementCells[cell]=standing=new();
                    standing.Add(u);
                }
            }
            index++;
        }
        placementIndexValid=true;
    }
    private void EndPlacementScan()=>placementIndexValid=false;
    public bool Build(int team,Kind kind,Vector2 p,out string message,bool external=false)
    {
        p=Cell(p);message=CanBuild(team,kind,p);if(message!="")return false;
        PlaceStructure(team,kind,p,external);
        message=GameText.F("Constructing {0}.",Content.Get(kind).Name);return true;
    }
    // The director's site loop has already established the owner-level requirement (credits, prerequisite,
    // core) and it cannot change until a build succeeds, so each candidate site is checked for the site
    // requirement alone - the same test Build makes, without repeating the owner scan per site.
    private bool BuildAtCheckedSite(int team,Kind kind,Vector2 p)
    {
        p=Cell(p);if(BuildSiteRequirement(team,kind,p)!="")return false;
        PlaceStructure(team,kind,p,external:false);return true;
    }
    private void PlaceStructure(int team,Kind kind,Vector2 p,bool external)
    {
        // Construction started by a scripted or model player is an external input; the rules AI builds
        // inside Tick and is re-derived on replay.
        if(external&&Recording)Replay.Add(new ReplayEntry(TickIndex,team,$"build:{(int)kind}",0,p.X,p.Y,"Build",false));
        var def=Content.Get(kind);Teams[team].Credits-=def.Cost;Teams[team].Spent+=def.Cost;
        var b=Spawn(team,kind,p);b.Construction=def.Seconds;b.Hp=def.Health*.3f;
        RepathAroundStructures(StructureCells(kind,p).Select(c=>(Vector2)c));
    }
    public bool CancelBuilding(Unit b,out string message)
    {
        if(Finished||!b.Alive||b.Construction<=0){message=GameText.T("Only unfinished buildings can be cancelled.");return false;}
        Teams[b.Team].Credits+=Content.Get(b.Kind).Cost*.75f;b.Hp=0;InvalidateStructureCells();message=GameText.T("Construction cancelled. 75% refunded.");return true;
    }
    public string RecruitmentRequirement(int team,Kind kind,int producerId)
    {
        if(Finished)return "Match has ended.";
        var def=Content.Get(kind);var producer=Get(producerId);
        if(kind==Kind.PrismTank&&!PrismTechnology)return "Technology unavailable in this recording.";
        if(kind==Kind.Engineer&&!Rules.Engineers)return "Engineers are not part of these rules.";
        if(!FactionRoster.Get(Teams[team].Faction,kind).Available)return "Bastion technology only.";
        if(producer==null||producer.Team!=team||producer.Kind!=def.Producer||!producer.Ready)return "Select a completed production building.";
        if(kind==Kind.PrismTank&&!Has(team,Kind.PhotonArray))return "Requires completed photon array.";
        if(def.Prereq is { } gate&&!Has(team,gate))return $"Requires completed {Content.Get(gate).Name.ToLowerInvariant()}.";
        if(producer.Queue.Count>=5)return "Queue full (5).";
        if(ReservedMobileCount(team)>=UnitCap)return $"Unit limit reached ({UnitCap}).";
        if(Teams[team].Credits<def.Cost)return "Insufficient credits.";
        return "";
    }
    public bool Enqueue(int team,Kind kind,int producerId,out string message,bool external=false)
    {
        message=RecruitmentRequirement(team,kind,producerId);if(message!="")return false;
        // A scripted or model-driven player recruits from outside the simulation, so the replay log has
        // to carry it exactly like an order; the rules AI recruits inside Tick and is re-derived.
        if(external&&Recording)Replay.Add(new ReplayEntry(TickIndex,team,$"enqueue:{(int)kind}",producerId,0,0,"Recruit",false));
        var def=Content.Get(kind);var producer=Get(producerId)!;
        Teams[team].Credits-=def.Cost;Teams[team].Spent+=def.Cost;producer.Queue.Add(new(kind));message=GameText.F("Queued {0}.",def.Name);return true;
    }
    public bool CancelProduction(Unit b)
    {if(Finished||!b.Alive||b.Queue.Count==0)return false;Teams[b.Team].Credits+=Content.Get(b.Queue[^1].Kind).Cost;b.Queue.RemoveAt(b.Queue.Count-1);if(b.Queue.Count==0)b.ProductionHeld=false;return true;}
    private void Harvest(Unit u,float dt)
    {
        var ore=Ores.FirstOrDefault(o=>o.Id==u.Target&&o.Amount>0&&IsExplored(u.Team,o.Position)&&InHarvestArea(u,o.Position));
        if(u.Cargo<160&&Time>=u.RepathAt)
        {
            if(ore!=null&&!CanReachOre(u,ore))ore=null;
            ore??=PreferredOre(u);
            if(ore==null&&u.Cargo==0)
            {u.Path.Clear();u.RepathAt=Time+1.2f;u.Reason="No known ore reachable / scout or clear a route";return;}
        }
        if(ore==null&&u.Cargo==0){u.Path.Clear();u.Reason="No known ore reachable / scout or clear a route";return;}
        if(ore!=null)u.Target=ore.Id;
        var refinery=Units.Where(b=>b.Team==u.Team&&b.Kind==Kind.Refinery&&b.Ready).OrderBy(b=>b.Position.DistanceSquaredTo(u.Position)).FirstOrDefault();
        if(u.Cargo>=160||ore==null)
        {
            if(refinery==null){u.Reason="Cargo full / build a refinery";u.Path.Clear();return;}
            if(u.Position.DistanceTo(refinery.Position)<1.6f+StructureReach(refinery)){Teams[u.Team].Credits+=u.Cargo;Teams[u.Team].Earned+=u.Cargo;if(u.Cargo>0)u.LastVisualDeliveryAt=Time;u.Cargo=0;u.Reason="Cargo delivered";}
            else if(Time>=u.RepathAt)
            {
                // A nearby refinery may be enclosed. Choose a reachable service
                // approach only when replanning, not once per simulation frame.
                var reachable=Units.Where(b=>b.Team==u.Team&&b.Kind==Kind.Refinery&&b.Ready)
                    .OrderBy(b=>b.Position.DistanceSquaredTo(u.Position))
                    .FirstOrDefault(b=>Approach(b.Position,u.Position).DistanceTo(b.Position)<1.6f+StructureReach(b));
                if(reachable!=null)Destination(u,reachable.Position);
                else {u.Path.Clear();u.Reason="No reachable refinery / clear a delivery route";u.RepathAt=Time+1.2f;}
            }
        }
        else
        {
            if(u.Position.DistanceTo(ore.Position)<1.2f)
            {u.Path.Clear();if(u.Cooldown<=0){int take=Math.Min(40,Math.Min(160-u.Cargo,ore.Amount));u.Cargo+=take;ore.Amount-=take;if(take>0)u.LastVisualHarvestAt=Time;u.Cooldown=Content.MiningBatchSeconds;u.Reason="Extracting ore";}}
            else if(Time>=u.RepathAt)Destination(u,ore.Position);
        }
    }
    // Reserve separate reachable parking slots for new ground vehicles. Stable ordering
    // preserves determinism; historical replays retain their shared rally destination.
    private Vector2 ProductionRallyPosition(Unit born,Unit producer)
    {
        var rally=producer.Rally;
        if(!Rules.ProductionSpacing||born.Kind is not (Kind.Tank or Kind.PrismTank or Kind.Artillery or Kind.Atlas))return rally;
        var neighbors=Units.Where(u=>u!=born&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne).ToArray();
        bool Free(Vector2 p)=>p.DistanceTo(producer.Position)>=3.5f&&Walkable(Cell(p))&&!neighbors.Any(u=>
            p.DistanceTo(u.Position)<BodyRadius(born)+BodyRadius(u)+.15f||
            u.Source=="Rally"&&p.DistanceTo(u.Goal)<BodyRadius(born)+BodyRadius(u)+.15f);
        var candidates=Enumerable.Range(-6,13).SelectMany(x=>Enumerable.Range(-6,13).Select(y=>rally+new Vector2(x,y)))
            .Where(Free).OrderBy(p=>p.DistanceSquaredTo(rally)).ThenBy(p=>p.Y).ThenBy(p=>p.X);
        foreach(var point in candidates)
            if(ProductionExitReaches(born.Kind,born.Position,point))return point;
        return born.Position; // No legal space: settle at the exit instead of forcing an overlap.
    }
    private readonly List<Unit> economyStructures=new();
    private void EconomyTick(float dt)
    {
        AdvanceStructureLanes(dt);
        RegrowOre();
        // Reused snapshot: a structure finished this pass may spawn a unit, which must not be visited here.
        economyStructures.Clear();
        foreach(var u in Units)if(u.Alive&&u.Building)economyStructures.Add(u);
        foreach(var b in economyStructures)
        {
            if(b.Construction>0)
            {float step=MathF.Min(b.Construction,FastProduction&&b.Team==LocalHumanOwner?b.Construction:dt);b.Construction-=step;b.Hp=MathF.Min(b.MaxHp,b.Hp+b.MaxHp*.7f*step/Content.Get(b.Kind).Seconds);if(b.Construction<=0&&b.Team==LocalHumanOwner)Notice=b.Name+" ready.";continue;}
            if(b.RepairEnabled&&b.Hp<b.MaxHp&&Teams[b.Team].Credits>=dt*5){b.Hp=MathF.Min(b.MaxHp,b.Hp+dt*10);Teams[b.Team].Credits-=dt*5;}
            if(b.Queue.Count==0)continue;
            if(b.ProductionHeld&&Rules.ProductionHold)continue;
            var job=b.Queue[0];job.Remaining=Math.Max(0,job.Remaining-(FastProduction&&b.Team==LocalHumanOwner&&BuildingEfficiency(b)>0?job.Remaining:dt*BuildingEfficiency(b)));
            if(job.Remaining>0||BuildingEfficiency(b)<=0)continue;
            var exits=new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up}.Select(d=>b.Position+d*(1.2f+StructureReach(b))).Where(p=>(job.Kind==Kind.Tidebreaker?SeaWalkable(Cell(p)):Content.Get(job.Kind).Layer==CombatLayer.Air?InAirBounds(p):Walkable(Cell(p)))&&!Units.Any(u=>u.Alive&&!u.Building&&u.Layer==Content.Get(job.Kind).Layer&&u.Position.DistanceTo(p)<(Rules.ProductionSpacing&&job.Kind is Kind.Tank or Kind.PrismTank or Kind.Artillery or Kind.Atlas? .85f+BodyRadius(u):.5f))).ToArray();
            if(exits.Length==0)continue;
            // Choose the exit nearest the rally instead of a fixed compass order. A fixed Right-first
            // order sent both owners' units east, which is one owner's front and the other's back, so
            // the rule was not the same rule under the map mirror that relates two spawn slots.
            // Distance and Y are both preserved by that mirror, so this order is.
            var launch=job.Kind==Kind.Harvester?exits[0]
                :exits.OrderBy(p=>p.DistanceSquaredTo(b.Rally)).ThenBy(p=>p.Y)
                    .FirstOrDefault(p=>ProductionExitReaches(job.Kind,p,b.Rally),exits.OrderBy(p=>p.DistanceSquaredTo(b.Rally)).First());
            var born=Spawn(b.Team,job.Kind,launch);Teams[b.Team].Produced++;b.Queue.RemoveAt(0);
            if(born.Kind==Kind.Harvester){var ore=RefineryRallyOre(b)??PreferredOre(born);if(ore!=null){Order(born,"harvest",ore.Id,ore.Position,"Automatic mining cycle");born.Source="Economy";}}
            else {Order(born,"move",-1,ProductionRallyPosition(born,b),"Factory rally point");born.Source="Rally";}
            if(b.Team==LocalHumanOwner)Notice=GameText.F("{0} ready.",born.Name);
        }
    }
}
