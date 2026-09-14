using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
public enum Kind { Infantry, Tank, Medic, Base, Harvester, PowerPlant, Refinery, Barracks, Factory, Turret, Rocket, Artillery, DroneBay, Wisp, Sentinel, Hornet, PhotonArray, Kestrel, Atlas, Aegis, Shipyard, Tidebreaker, StormConduit, MissileSilo, ChronoChamber, FieldEmitter, Skyhammer, Marauder, Lifter }
public enum RetreatPolicy { Balanced, Cautious, Aggressive }
public sealed class Unit
{
    public int Id, Team, Revision, Target = -1, Decisions, AiLevel = 1, Cargo;
    public RetreatPolicy RetreatPolicy;
    public int ServiceBay=-1;
    public int MiningRally=-1;
    public float RetreatThreshold=>RetreatPolicy switch { RetreatPolicy.Cautious=>.45f, RetreatPolicy.Aggressive=>.15f, _=>.25f };
    public float HarvestRadius = 11;
    public Kind Kind;
    public Faction Faction;
    public float DisabledUntil;
    public float LastDecisionAt=-1;
    [System.Text.Json.Serialization.JsonIgnore] public float SchedulingStartedAt;
    public Vector2 Position, Goal, Rally, Facing = Vector2.Right;
    public float Deployed, PhotonCharge;
    public float Hp, Cooldown, LockUntil, LastRequest = -100, Construction, RepathAt;
    // A strike fighter releases on a pass and keeps flying: the heading it will leave on and how long that
    // run lasts. Deterministic (a heading, not a random spread), so a replay agrees.
    // Riders inside a lifter: they are out of `Units`, so nothing in the world can see, target or damage
    // them until they are unloaded.
    public List<Unit> Passengers = new();
    public float PassUntil;
    public Vector2 PassHeading = Vector2.Right;
    public bool RepairEnabled;
    public bool ResumeGroundAdvance;
    public string Action = "hold", Reason = "Awaiting local AI orders", Source = "Pending";
    public List<Vector2> Path = new();
    public List<Production> Queue = new();
    // Shift-queued player orders, executed in order as each one finishes. Bounded, saved with the unit,
    // and only ever written by the player: local AI and model orders replace the current action instead.
    public List<QueuedOrder> Orders = new();
    public bool Building => Kind is Kind.Base or Kind.PowerPlant or Kind.Refinery or Kind.Barracks or Kind.Factory or Kind.Turret or Kind.DroneBay or Kind.Sentinel or Kind.PhotonArray or Kind.Aegis or Kind.Shipyard or Kind.StormConduit or Kind.MissileSilo or Kind.ChronoChamber or Kind.FieldEmitter;
    public CombatLayer Layer => Content.Get(Kind).Layer;
    public bool Seaborne => Kind==Kind.Tidebreaker;
    public bool Airborne => Layer==CombatLayer.Air;
    public bool Armed => Content.Get(Kind).Targets!=CombatLayer.None;
    public bool Ready => Alive && Construction <= 0;
    public float MaxHp => Content.Get(Kind).Health*(Faction==Faction.Bastion&&Kind is Kind.Tank or Kind.Medic or Kind.Artillery or Kind.Atlas or Kind.Tidebreaker?1.15f:1);
    public float Speed => (Faction==Faction.Veil&&Kind!=Kind.Harvester?1.15f:1)*(Building ? 0 : Kind == Kind.Tidebreaker ? 1.1f : Kind == Kind.Atlas ? .65f : Kind == Kind.Kestrel ? 3.2f : Kind == Kind.Lifter ? 2.2f : Kind == Kind.Skyhammer ? 2.88f : Kind == Kind.Marauder ? 1.44f : Kind == Kind.Wisp ? 2.1f : Kind == Kind.Hornet ? 1.8f : Kind == Kind.Artillery ? .7f : Kind == Kind.Rocket ? 1.1f : Kind == Kind.Tank ? 1.05f : Kind == Kind.Harvester ? 1.25f : 1.4f);
    public float Range => Kind switch { Kind.Lifter => 0, Kind.Skyhammer => 3.2f, Kind.Marauder => 4.4f, Kind.Tidebreaker => 7, Kind.Aegis => 4.5f, Kind.Atlas => 10, Kind.Kestrel => 4.6f, Kind.PhotonArray => 5, Kind.Sentinel => 5.8f, Kind.Rocket => 4.2f, Kind.Artillery => 6.5f, Kind.Base => 3.3f, Kind.Tank => 3.7f, Kind.Turret => 4.1f, Kind.Medic => 2.3f, _ => 2.8f };
    public float MinRange => Kind == Kind.Atlas ? 4 : Kind == Kind.Artillery ? 2.5f : Kind == Kind.Skyhammer ? 1.2f : 0;
    public bool Alive => Hp > 0;
    public string Name => Factions.UnitName(Kind,Faction);
}
public sealed class Production(Kind kind) { public Kind Kind = kind; public float Remaining = Content.Get(kind).Seconds; }
public sealed class QueuedOrder(string action,int target,Vector2 goal) { public string Action = action; public int Target = target; public Vector2 Goal = goal; }
// One external input, stamped with the tick it arrived on and enough information to replay it.
public sealed record ReplayEntry(int Tick,int UnitId,string Action,int Target,float GoalX,float GoalY,string Reason,bool Queued)
{
    public int Owner {get;init;}=-1;
    public bool ModelOrder {get;init;}
    public int Revision {get;init;}=-1;
    public ParticipantStrategy? Strategy {get;init;}
    public ParticipantModelUsage? Usage {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? PassengerIds {get;init;}
}
public sealed class Ore(int id, Vector2 position) { public int Id = id; public Vector2 Position = position; public int Amount = 8000; }
public sealed class Economy { public Faction Faction; public float SupportReadyAt=90; public float MissileThreatUntil;
    // Superweapon charge, owned by the conduit: StormCharge counts up while it stands powered, StormConduit
    // names the building the charge belongs to, and StormChargedAt is when it last completed (the computer
    // waits a moment after that before it calls the storm).
    public float StormCharge; public int StormConduit=-1; public float StormChargedAt=-1;
    public float NukeCharge; public int NukeSilo=-1; public float NukeChargedAt=-1;
    public float ChronoCharge; public int ChronoChamber=-1; public float ChronoChargedAt=-1;
    public float FieldCharge; public int FieldEmitter=-1; public float FieldChargedAt=-1; public float Credits = 1200; public int Earned, Spent, Produced; public int DefaultAi = 1; }
public sealed record Shot(Vector2 From, Vector2 To, bool Heal, float At, bool FromAir=false, bool ToAir=false, bool Photon=false, bool PhotonLink=false, Kind? SourceKind=null);
public sealed partial class Simulation
{
    public int Width=>Map.Width;
    public int Height=>Map.Height;
    public bool ExpandedMap {get;}
    public MapDefinition Map=>participantMap??Maps.Get(MapIndex,ExpandedMap);
    public const int UnitCap = 64;
    public const float BuildingClearance=3.5f;
    internal float DiagnosticBuildingClearance=BuildingClearance;
    internal float BuildingSeparation(Kind first,Kind second)
    {
        bool Compact(Kind kind)=>kind is Kind.Turret or Kind.Sentinel or Kind.Aegis or Kind.PhotonArray;
        // Archived compact maps have too little shoreline/build area for the new spacing.
        if(!ExpandedMap)return Compact(first)||Compact(second)?2:2.5f;
        return Compact(first)&&Compact(second)?2.5f:DiagnosticBuildingClearance;
    }
    public readonly List<Unit> Units = new();
    public readonly List<Shot> Shots = new();
    public readonly HashSet<Vector2I> Rocks = new();
    // Ground elevation per cell (0 = plain, 1..MaxElevation = high ground) and the cells that join two
    // heights. Built from map data; the diagnostic fixtures set cells directly through SetElevation.
    public const int MaxElevation=3;
    public readonly byte[] Elevation=null!;
    public readonly bool[] RampCell=null!;
    public readonly List<Ore> Ores = new() { new(10000, new(2,3)), new(10001,new(21,17)), new(10002,new(8,17)), new(10003,new(15,3)) };
    public readonly Economy[] Teams;
    public float Time;
    public int Winner = -1, Applied;
    public bool Finished, ComputerEnabled = true;
    public bool Surrender(int team)
    {
        if(Participants!=null)
        {
            bool accepted=SurrenderParticipant(team);
            if(accepted&&Recording)Replay.Add(new(TickIndex,team,"surrender",-1,0,0,"Surrender",false){Owner=team});
            return accepted;
        }
        if(Finished||team<0||team>1)return false;
        Finished=true;Winner=1-team;EndReason=Loc.T(team==0?"You surrendered":"Opponent surrendered");
        return true;
    }
    public string EndReason = "", Notice = "Build a power plant, then a refinery.";
    private int nextId;
    private float directorAt;
    public int MapIndex {get;private set;}
    public Simulation(int mapIndex=0,Faction playerFaction=Faction.Legacy,Faction enemyFaction=Faction.Legacy,bool expandedMap=true,MatchParticipants? participants=null)
    {
        if(mapIndex<0||mapIndex>=Maps.All.Length||!expandedMap&&mapIndex>=Maps.LegacyCount)throw new ArgumentOutOfRangeException(nameof(mapIndex));
        Participants=participants;
        Lifecycle=participants==null?null:new ParticipantLifecycle(participants);
        participantMap=participants==null?null:ParticipantBattlefield.Create(participants.Players.Count,participants.Battlefield);
        Teams=Enumerable.Range(0,participants?.Players.Count??2).Select(_=>new Economy()).ToArray();
        directorTimes=new float[Teams.Length];
        if(participants!=null)foreach(var player in participants.Players)Teams[player.Id].Faction=player.Faction;
        else {Teams[0].Faction=playerFaction;Teams[1].Faction=enemyFaction;}
        MapIndex=mapIndex;ExpandedMap=expandedMap;var map=Map;
        Visible=new bool[Teams.Length,Width,Height];Explored=new bool[Teams.Length,Width,Height];Elevation=new byte[Width*Height];RampCell=new bool[Width*Height];
        if(map.Water!=null)Water.UnionWith(map.Water);foreach(var rock in map.Rocks)Rocks.Add(rock);
        ApplyMapElevation(map);
        if(participants!=null){Ores.Clear();for(int i=0;i<map.Ore.Length;i++)Ores.Add(new Ore(10000+i,map.Ore[i]));}
        else for(int i=0;i<Ores.Count;i++)Ores[i].Position=map.Ore[i];
        if(participants==null){Spawn(0,Kind.Base,map.PlayerStart??new(2,10)); Spawn(1,Kind.Base,map.EnemyStart??new(21,10));}
        else foreach(var player in participants.Players)Spawn(player.Id,Kind.Base,ParticipantBattlefield.Start(participants.Players.Count,player.SpawnSlot));
        foreach (int team in Enumerable.Range(0,Teams.Length))
        {
            var initialOre=Ores[participants?.Players[team].SpawnSlot??team];
            var home=Base(team).Position;float x=home.X+(team==0?2:-2);
            Spawn(team,Kind.Infantry,new(x,home.Y-1)); Spawn(team,Kind.Infantry,new(x,home.Y+1));
            var h=Spawn(team,Kind.Harvester,expandedMap?home+(initialOre.Position-home).Normalized()*3:new(team==0?2:21,team==0?7:13));
            Order(h,"harvest",initialOre.Id,initialOre.Position,"Initial mining assignment"); h.Source="Economy";
        }
        RefreshVision();
        for(int team=0;team<Teams.Length;team++){var c=Cell(Ores[participants?.Players[team].SpawnSlot??team].Position);Explored[team,c.X,c.Y]=true;}
    }
    public Unit Spawn(int team, Kind kind, Vector2 p)
    {
        var u=new Unit{SchedulingStartedAt=Time,Id=nextId++,Team=team,Kind=kind,Faction=Teams[team].Faction,Position=p,Goal=p,Rally=p+new Vector2(team==0?2:-2,0),AiLevel=Teams[team].DefaultAi};
        if(kind==Kind.Shipyard)
        {
            var coast=SeaApproach(p,p);
            u.Rally=SeaApproach(p+(coast-p)*3,coast);
        }
        u.Hp=u.MaxHp; Units.Add(u); return u;
    }
    public Unit? Get(int id) => Units.FirstOrDefault(u=>u.Id==id && u.Alive);
    public Unit Base(int team) => Units.First(u=>u.Team==team && u.Kind==Kind.Base);
    public bool Has(int team,Kind k) => Units.Any(u=>u.Team==team&&u.Kind==k&&u.Ready);
    public int Supply(int team)=>Units.Where(u=>u.Team==team&&u.Ready&&u.DisabledUntil<=Time).Sum(u=>Math.Max(0,Content.Get(u.Kind).Power));
    public int Demand(int team)=>Units.Where(u=>u.Team==team&&u.Ready).Sum(u=>Math.Max(0,-Content.Get(u.Kind).Power));
    public float Efficiency(int team)=>Demand(team)<=Supply(team)?1f:.35f;
    public int MobileCount(int team)=>Units.Count(u=>u.Team==team&&u.Alive&&!u.Building);
    public bool Terrain(Vector2I p) => p.X>=0 && p.Y>=0 && p.X<Width && p.Y<Height && !Rocks.Contains(p)&&!Water.Contains(p);
    public bool Walkable(Vector2I p)=>Terrain(p)&&!Units.Any(u=>u.Alive&&u.Building&&Cell(u.Position)==p);
    public int ElevationAt(Vector2I p)=>p.X<0||p.Y<0||p.X>=Width||p.Y>=Height?0:Elevation[p.Y*Width+p.X];
    public bool IsRamp(Vector2I p)=>p.X>=0&&p.Y>=0&&p.X<Width&&p.Y<Height&&RampCell[p.Y*Width+p.X];
    // High ground is walkable terrain: a unit may step between equal heights freely, and between heights
    // that differ by one level only where a ramp cell joins them. Anything else is a cliff.
    public bool HeightStep(Vector2I from,Vector2I to)
    {
        int step=Math.Abs(ElevationAt(to)-ElevationAt(from));
        if(step==0)return true;
        if(step>1)return false;
        return IsRamp(to)||IsRamp(from);
    }
    // Map-authored elevation: plateaus raise walkable ground, ramps join two levels. Elevation is map data,
    // so a loaded save takes it from the map definition rather than carrying it in the file.
    public void ApplyMapElevation(MapDefinition map)
    {
        foreach(var plateau in map.Plateaus??System.Array.Empty<Plateau>())
            for(int x=plateau.X;x<plateau.X+plateau.Width;x++)
            for(int y=plateau.Y;y<plateau.Y+plateau.Height;y++)
                if(x>=0&&y>=0&&x<Width&&y<Height)
                    Elevation[y*Width+x]=(byte)Math.Clamp(Math.Max(Elevation[y*Width+x],plateau.Level),1,MaxElevation);
        foreach(var ramp in map.Ramps??System.Array.Empty<Vector2I>())
            if(ramp.X>=0&&ramp.Y>=0&&ramp.X<Width&&ramp.Y<Height)RampCell[ramp.Y*Width+ramp.X]=true;
    }
    // Fixtures and future map tooling set elevation directly; the shipped maps leave it at zero.
    public void SetElevation(Vector2I cell,int level,bool ramp=false)
    {
        if(cell.X<0||cell.Y<0||cell.X>=Width||cell.Y>=Height)return;
        Elevation[cell.Y*Width+cell.X]=(byte)Math.Clamp(level,0,MaxElevation);
        if(ramp)RampCell[cell.Y*Width+cell.X]=true;
    }
    public static Vector2I Cell(Vector2 p)=>new((int)MathF.Round(p.X),(int)MathF.Round(p.Y));
    private static readonly Vector2I[] PathDirections={new(1,0),new(-1,0),new(0,1),new(0,-1)};
    // Reused A* scratch, indexed by y*Width+x. One FindPath call owns these for its whole
    // duration: nothing reachable from the search calls FindPath again, so no dictionary or
    // hash-set needs to be allocated per path. A whole-army order previously allocated about
    // 131 KB per path, which drove generation-0 collections.
    private float[] pathCost=System.Array.Empty<float>();
    private int[] pathPrevious=System.Array.Empty<int>();
    private int[] pathVisitedStamp=System.Array.Empty<int>();
    private int[] pathBlockedStamp=System.Array.Empty<int>();
    private int pathVisit,pathBlockedVisit;
    // Diagnostics for the routing benchmark: how many cells a search expanded and how many searches it
    // ran, so a pathfinding change is judged on expansions and search count as well as on wall time.
    public int LastPathExpansions;
    private readonly PriorityQueue<int,float> pathQueue=new();
    // Burst smoothing. A whole-army order used to compute sixty-four long paths inside one tick, which
    // measured 33.7 ms at the unit cap on the largest map — a whole 30 Hz step. Requests are now served
    // from a per-tick budget and the rest wait for the following ticks, each revalidated against the
    // unit's current goal before it is applied. A single order is unaffected: while nothing is queued and
    // the budget is free it is still resolved immediately, which is what every existing caller expects.
    public const int MaxRepathsPerTick=8;
    // One queue of waiting units plus the latest goal for each of them: a unit that is re-ordered while
    // waiting keeps its place in the queue but the goal is overwritten, so the drain always serves the
    // newest plan and a superseded request can never leave a unit marked as waiting.
    private readonly Queue<int> pendingRepathOrder=new();
    private readonly Dictionary<int,(int X,int Y)> pendingRepathGoals=new();
    private int repathBudget=MaxRepathsPerTick;
    public int PendingRepaths=>pendingRepathOrder.Count;
    public long RepathTicks;public long RepathComputations;
    public long DrainSuperseded,DrainGone,DrainAlready,DrainGoalChanged;
    public void ResetPathPlanning(){pendingRepathOrder.Clear();pendingRepathGoals.Clear();repathBudget=MaxRepathsPerTick;}
    public long PathSearches,PathExpansions;
    public List<Vector2> FindPath(Vector2 from,Vector2 to,bool sea=false,Vector2I? excluded=null,bool partial=false)
    {
        var start=Cell(from);var end=Cell(to);var result=new List<Vector2>();
        if(start.X<0||start.Y<0||start.X>=Width||start.Y>=Height)return result;
        int cells=Width*Height;
        if(pathCost.Length<cells){pathCost=new float[cells];pathPrevious=new int[cells];pathVisitedStamp=new int[cells];pathBlockedStamp=new int[cells];}
        // Stamps avoid clearing the scratch arrays between searches; reset them on the
        // practically unreachable wrap so a long session can never read a stale stamp.
        if(pathVisit==int.MaxValue){System.Array.Clear(pathVisitedStamp);System.Array.Clear(pathBlockedStamp);pathVisit=0;pathBlockedVisit=0;}
        int visit=++pathVisit;
        PathSearches++;LastPathExpansions=0;
        bool blockedBuilt=false;
        bool Occupied(Vector2I p)
        {
            if(!blockedBuilt)
            {
                blockedBuilt=true;int stamp=++pathBlockedVisit;
                foreach(var u in Units)if(u.Alive&&u.Building)
                {
                    var c=Cell(u.Position);
                    if(c.X>=0&&c.Y>=0&&c.X<Width&&c.Y<Height)pathBlockedStamp[c.Y*Width+c.X]=stamp;
                }
            }
            return pathBlockedStamp[p.Y*Width+p.X]==pathBlockedVisit;
        }
        bool CanEnter(Vector2I p)=>p!=excluded&&(sea?SeaWalkable(p):Terrain(p)&&!Occupied(p));
        if(end.X<0||end.Y<0||end.X>=Width||end.Y>=Height)return result;
        bool endOpen=CanEnter(end);
        if(!endOpen&&!partial)return result;
        int startIndex=start.Y*Width+start.X,endIndex=end.Y*Width+end.X;
        int closest=startIndex;float closestDistance=start.DistanceSquaredTo(end);
        // One queue reused for every search: an identical heap with identical insertion order, so routes
        // are unchanged, but a whole-army burst no longer allocates a fresh queue per path.
        var queue=pathQueue;queue.Clear();
        pathVisitedStamp[startIndex]=visit;pathCost[startIndex]=0;queue.Enqueue(startIndex,0);
        while(queue.TryDequeue(out var index,out _))
        {
            var p=new Vector2I(index%Width,index/Width);
            float distance=p.DistanceSquaredTo(end);
            if(distance<closestDistance){closest=index;closestDistance=distance;}
            if(index==endIndex||partial&&!endOpen&&distance==1)
            {
                while(index!=startIndex){result.Add(new Vector2I(index%Width,index/Width));index=pathPrevious[index];}
                result.Reverse();return result;
            }
            LastPathExpansions++;PathExpansions++;
            float next=pathCost[index]+1;
            // A tile already reached passed CanEnter when it was added, and terrain cannot change
            // during one request, so the terrain and building tests are only needed for tiles not
            // yet reached. The shared direction array removes one allocation per expansion.
            foreach(var d in PathDirections)
            {
                var n=p+d;
                if(n.X<0||n.Y<0||n.X>=Width||n.Y>=Height)continue;
                if(!sea&&!HeightStep(p,n))continue;
                int nIndex=n.Y*Width+n.X;
                if(pathVisitedStamp[nIndex]==visit){if(pathCost[nIndex]<=next)continue;}
                else if(!CanEnter(n))continue;
                pathVisitedStamp[nIndex]=visit;pathCost[nIndex]=next;pathPrevious[nIndex]=index;
                queue.Enqueue(nIndex,next+Math.Abs(n.X-end.X)+Math.Abs(n.Y-end.Y));
            }
        }
        // Attack-move can reach a defensive perimeter even when the destination is
        // enclosed. Keep the original mission; ordinary combat still requires vision.
        if(partial)
        {
            while(closest!=startIndex){result.Add(new Vector2I(closest%Width,closest/Width));closest=pathPrevious[closest];}
            result.Reverse();
        }
        return result;
    }
    public Vector2 Approach(Vector2 goal,Vector2 from)
    {
        if(Walkable(Cell(goal)))return Cell(goal);
        // A free adjacent tile can still be sealed off by terrain. Try reachable
        // approaches in distance order instead of stranding the unit at the closest one.
        return new[]{Vector2.Right,Vector2.Left,Vector2.Up,Vector2.Down}.Select(d=>(Vector2)Cell(goal+d))
            .Where(p=>Walkable(Cell(p))).OrderBy(p=>p.DistanceSquaredTo(from))
            .FirstOrDefault(p=>Cell(p)==Cell(from)||FindPath(from,p).Count>0,from);
    }
    private void Destination(Unit u,Vector2 goal)
    {
        if(u.Seaborne)goal=SeaApproach(goal,u.Position);
        u.Goal=goal;u.RepathAt=Time+1.2f;
        RequestPath(u);
    }
    // Resolve a path now when the tick still has budget and nothing is waiting; otherwise queue it. The
    // request records the goal cell so a newer order can supersede it instead of being overwritten.
    private void RequestPath(Unit u)
    {
        if(u.Building)return;
        // Air movement is a single destination point, so there is nothing to compute or defer: keeping it
        // immediate preserves the behaviour aircraft had before burst smoothing existed.
        if(u.Airborne){u.Path=InAirBounds(u.Goal)?new(){u.Goal}:new();return;}
        if(repathBudget>0&&pendingRepathOrder.Count==0)
        {
            repathBudget--;pendingRepathGoals.Remove(u.Id);ComputePath(u);return;
        }
        var cell=Cell(u.Goal);
        if(!pendingRepathGoals.ContainsKey(u.Id))pendingRepathOrder.Enqueue(u.Id);
        pendingRepathGoals[u.Id]=(cell.X,cell.Y);
    }
    // Exposed so the rule suite can tell "still waiting for its turn" apart from "has no route".
    public bool PathPending(Unit u)=>pendingRepathGoals.ContainsKey(u.Id);
    private void ComputePath(Unit u)
    {
        u.Path=u.Seaborne?FindPath(u.Position,u.Goal,true):u.Airborne?(InAirBounds(u.Goal)?new(){u.Goal}:new()):
            u.Action=="advance"?FindPath(u.Position,u.Goal,partial:true):PlanPath(u.Position,Approach(u.Goal,u.Position));
        // Failed/partial routes must not retry every simulation tick once the
        // original order's deadline has passed.
        u.RepathAt=Time+1.2f;
        RepathComputations++;
    }
    // Serve the deferred requests from this tick's budget, dropping anything a newer order replaced.
    private void DrainRepaths()
    {
        RepathTicks++;
        repathBudget=MaxRepathsPerTick;
        while(pendingRepathOrder.Count>0&&repathBudget>0)
        {
            repathBudget--;
            int id=pendingRepathOrder.Dequeue();
            if(!pendingRepathGoals.Remove(id,out var goal)){DrainSuperseded++;continue;}
            var unit=Get(id);
            if(unit==null||!unit.Alive||unit.Building){DrainGone++;continue;}
            if(unit.Path.Count>0){DrainAlready++;continue;}
            var cell=Cell(unit.Goal);
            if(cell.X!=goal.X||cell.Y!=goal.Y){DrainGoalChanged++;continue;}
            ComputePath(unit);
        }
    }
    public const int MaxQueuedOrders=8;
    // Replay support: the simulation is deterministic, so the only inputs that have to be replayed are
    // the ones that come from outside it. Player orders and model or scripted-player decisions are
    // recorded with the tick they arrived on; the rules AI runs inside Tick and is reproduced by
    // re-simulating rather than by recording.
    public bool Recording;
    public readonly List<ReplayEntry> Replay=new();
    // Derived from the clock rather than stored, so a restored world reports the same tick as the one
    // that was saved without needing extra serialisation.
    public int TickIndex=>(int)MathF.Round(Time*30f);
    private void RecordReplay(Unit u,string action,int target,Vector2 goal,string reason,bool queued,bool modelOrder=false)
    {
        if(!Recording)return;
        Replay.Add(new ReplayEntry(TickIndex,u.Id,action,target,goal.X,goal.Y,reason.Length>70?reason[..70]:reason,queued)
            {Owner=Participants==null?-1:u.Team,ModelOrder=Participants!=null&&modelOrder,Revision=Participants!=null&&modelOrder?u.Revision:-1});
    }
    // A stable hash of everything a replay must reproduce. Scheduling bookkeeping (revisions, request
    // ages, decision counters) is deliberately excluded: it does not affect the simulated world and
    // would turn harmless timing differences into false divergence reports.
    public ulong WorldHash()
    {
        ulong hash=14695981039346656037UL;
        void Mix(long value){unchecked{hash^=(ulong)value;hash*=1099511628211UL;}}
        void MixText(string text){foreach(char c in text)Mix(c);Mix(0);}
        Mix(TickIndex);Mix(RelayOwner);Mix((long)MathF.Round(RelayProgress*1000));
        Mix((long)MathF.Round(Teams[0].Credits));Mix((long)MathF.Round(Teams[1].Credits));
        Mix(Teams[0].Earned);Mix(Teams[1].Earned);Mix(Teams[0].Produced);Mix(Teams[1].Produced);
        if(Participants!=null)
        {
            Mix(Teams.Length);
            foreach(var player in Participants.Players)
            {
                Mix(player.Id);Mix(player.AllianceId);Mix((int)player.RuleSet);Mix((int)player.Controller);Mix((int)player.Difficulty);
                Mix((long)MathF.Round(Teams[player.Id].Credits*1000));Mix(Teams[player.Id].Earned);Mix(Teams[player.Id].Produced);
                Mix(Lifecycle!.IsActive(player.Id)?1:0);Mix((long)MathF.Round(directorTimes[player.Id]*1000));
            }
        }
        foreach(var strategy in ModelStrategies.Values.Where(p=>p.Until>Time).OrderBy(p=>p.Owner))
        {Mix(strategy.Owner);Mix(strategy.Enemy);MixText(strategy.Production);Mix(strategy.Expand?1:0);Mix((long)MathF.Round(strategy.Until*1000));}
        foreach(var ore in Ores.OrderBy(o=>o.Id)){Mix(ore.Id);Mix(ore.Amount);}
        foreach(var unit in Units.OrderBy(u=>u.Id))
        {
            Mix(unit.Id);Mix((int)unit.Kind);Mix(unit.Team);Mix(unit.Alive?1:0);Mix(unit.Building?1:0);
            Mix((long)MathF.Round(unit.Position.X*1000));Mix((long)MathF.Round(unit.Position.Y*1000));
            Mix((long)MathF.Round(unit.Goal.X*1000));Mix((long)MathF.Round(unit.Goal.Y*1000));
            Mix((long)MathF.Round(unit.Hp*100));Mix((long)MathF.Round(unit.Construction*100));
            Mix((long)MathF.Round(unit.Cooldown*100));Mix((long)MathF.Round(unit.Deployed*100));
            Mix((long)MathF.Round(unit.DisabledUntil*100));Mix(unit.Cargo);Mix(unit.Target);
            MixText(unit.Action);Mix(unit.Path.Count);
            if(unit.Path.Count>0){Mix((long)MathF.Round(unit.Path[0].X*1000));Mix((long)MathF.Round(unit.Path[0].Y*1000));}
            Mix(unit.Queue.Count);Mix(unit.Orders.Count);
            if(unit.Orders.Count>0)MixText(unit.Orders[0].Action);
        }
        foreach(var shell in Shells){Mix(shell.Team);Mix((long)MathF.Round(shell.Impact*1000));
            Mix((long)MathF.Round(shell.To.X*1000));Mix((long)MathF.Round(shell.To.Y*1000));}
        return hash;
    }
    public void Order(Unit u,string action,int target,Vector2 goal,string reason,bool manual=false,bool queue=false)
    {
        // A player order always replaces the plan, so a plain right-click drops anything still queued.
        // Shift-queued orders are appended instead and start when the current player order finishes.
        if(manual&&!queue)u.Orders.Clear();
        if(queue)
        {
            RecordReplay(u,action,target,goal,reason,true);
        if(u.Orders.Count<MaxQueuedOrders)u.Orders.Add(new QueuedOrder(action,target,goal));
            if(manual){u.LockUntil=float.PositiveInfinity;u.ServiceBay=-1;}
            // Nothing is running, so the first queued order becomes the current one immediately.
            if(u.Path.Count==0&&u.Action=="hold")StartQueuedOrder(u);
            return;
        }
        if(manual)RecordReplay(u,action,target,goal,reason,false);
        u.ResumeGroundAdvance=false;
        u.Revision++;u.Action=action;u.Target=target;u.Reason=reason;u.Source=manual?"Player":"Ollama";Destination(u,goal);
        if(action=="hold"){u.Goal=u.Position;u.Path.Clear();}
        if(manual){u.LockUntil=float.PositiveInfinity;u.ServiceBay=-1;}
    }
    // Pop the next queued order and run it as a player order. Returns false when nothing was queued.
    private bool StartQueuedOrder(Unit u)
    {
        if(u.Orders.Count==0)return false;
        var next=u.Orders[0];u.Orders.RemoveAt(0);
        u.Revision++;u.Action=next.Action;u.Target=next.Target;u.Reason="Queued player order";u.Source="Player";
        u.ResumeGroundAdvance=false;u.LockUntil=float.PositiveInfinity;u.ServiceBay=-1;
        Destination(u,next.Goal);
        if(next.Action=="hold"){u.Goal=u.Position;u.Path.Clear();}
        return true;
    }
    public bool Apply(int id,int revision,string action,int target,string reason,bool tactical)=>Apply(id,revision,action,target,reason,tactical,out _);
    public bool Apply(int id,int revision,string action,int target,string reason,bool tactical,out string rejection)
    {
        rejection="Unit unavailable";var u=Get(id);if(u==null||u.Building)return false;
        rejection="Order revision changed";if(u.Revision!=revision)return false;
        rejection="Player control active";if(Time<u.LockUntil)return false;
        rejection="Emergency retreat in progress";if(RuleRetreatInProgress(u))return false;
        rejection="Action requires target -1";if(action is "hold" or "advance" or "retreat"&&target!=-1)return false;
        rejection="Action violates unit or target rules";
        var t=Get(target);Vector2 goal=u.Position;
        switch(action)
        {
            case "attack":
                rejection="Attack target unavailable";if(t==null)return false;
                rejection="Attack target friendly";if(!AreHostile(t.Team,u.Team))return false;
                rejection="Attack target out of sight";if(!CanSee(u.Team,t))return false;
                rejection="Unit cannot attack";if(!u.Armed)return false;
                rejection="Weapon cannot target this layer";if(!Combat.CanTarget(u,t))return false;
                rejection="Opening attack constraint";if(Time<150&&t.Position.DistanceTo(u.Position)>4)return false;
                goal=t.Position;break;
            case "repair":if(u.Kind!=Kind.Medic||t==null||t.Team!=u.Team||t.Id==u.Id||t.Airborne)return false;goal=t.Position;break;
            case "harvest":var ore=Ores.FirstOrDefault(o=>o.Id==target&&o.Amount>0);if(u.Kind!=Kind.Harvester||ore==null||!InHarvestArea(u,ore.Position)||!IsExplored(u.Team,ore.Position)||KnownOreAmount(u.Team,ore)==0)return false;rejection="No route to ore deposit";if(!CanReachOre(u,ore))return false;goal=ore.Position;break;
            case "advance":if(!u.Armed||Time<150)return false;goal=EnemyBase(u.Team).Position;break;
            case "retreat":if(!tactical||u.AiLevel==0)return false;goal=Base(u.Team).Position+new Vector2(u.Team==0?1:-1,2);break;
            case "capture":if(u.Kind is not (Kind.Infantry or Kind.Rocket)||target!=20000)return false;goal=RelayPosition;break;
            case "scout":if(u.Kind!=Kind.Wisp||!TryScoutSite(target,out goal))return false;break;
            case "hold":break;
            default:return false;
        }
        rejection="";RecordReplay(u,action,target,goal,reason,false,true);Order(u,action,target,goal,reason.Length>70?reason[..70]:reason);u.Decisions++;u.LastDecisionAt=Time;ConfirmAiReview(u,revision);Applied++;return true;
    }
    public string BuildRequirement(int team,Kind kind)
    {
        if(!Content.Buildings.Contains(kind))return "Not a buildable structure.";
        // Faction technology is answered first: telling a player they need a factory for a building they may
        // never own would be a lie, and the computer reads the two stable keys rather than parsing a sentence.
        // Only the two playable factions have a tech tree; the independent faction used by fixtures and
        // scenarios owns nothing and may therefore build anything.
        if(Content.Get(kind).Owner is { } owner&&Teams[team].Faction is Faction.Bastion or Faction.Veil
            &&owner!=Teams[team].Faction)
            return owner==Faction.Bastion?"Bastion technology only.":"Veil technology only.";
        if(Finished||!Base(team).Alive)return "No command core.";
        if(Teams[team].Credits<Content.Get(kind).Cost)return "Insufficient credits.";
        if(kind is Kind.DroneBay or Kind.Sentinel&&!Has(team,Kind.Barracks))return "Requires completed barracks.";
        if(kind is Kind.PhotonArray or Kind.Aegis or Kind.Shipyard&&!Has(team,Kind.Factory))return "Requires completed vehicle factory.";
        if(kind==Kind.Shipyard&&Water.Count==0)return "This map has no navigable sea.";
        if(kind==Kind.Factory&&!Has(team,Kind.Barracks))return "Requires completed barracks.";
        if(kind==Kind.Turret&&!Has(team,Kind.Barracks))return "Requires completed barracks.";
        // The content table can gate any structure or unit behind one completed building, which is how the
        // superweapon requires a vehicle factory and how later aircraft will require their own tech.
        if(Content.Get(kind).Prereq is { } prereq&&!Has(team,prereq))
            return $"Requires completed {Content.Get(prereq).Name.ToLowerInvariant()}.";
        return "";
    }
    public string CanBuild(int team,Kind kind,Vector2 p)
    {
        string requirement=BuildRequirement(team,kind);if(requirement!="")return requirement;
        return BuildSiteRequirement(team,kind,p);
    }
    internal string BuildSiteRequirement(int team,Kind kind,Vector2 p)
    {
        if(!Terrain(Cell(p)))return "Invalid terrain.";
        if(kind==Kind.Shipyard&&!Shoreline(Cell(p)))return "Shipyard requires a shoreline.";
        if(!InBuildArea(team,p))return "Capture the relay to build beyond your core.";
        if(p.DistanceTo(Base(team).Position)>6.5f&&!IsVisible(team,p))return "Scout the forward construction site first.";
        if(p.DistanceTo(RelayPosition)<2)return "Keep the relay approach clear.";
        var blocker=Units.FirstOrDefault(u=>u.Alive&&!u.Airborne&&u.Position.DistanceTo(p)<(u.Building?BuildingSeparation(kind,u.Kind):0.85f));
        if(blocker!=null)return blocker.Building?"Leave more space between buildings.":"Area occupied.";
        if(Ores.Any(o=>o.Position.DistanceTo(p)<1.8f))return "Too close to ore.";
        return "";
    }
    public bool Build(int team,Kind kind,Vector2 p,out string message,bool external=false)
    {
        p=Cell(p);message=CanBuild(team,kind,p);if(message!="")return false;
        // Construction started by a scripted or model player is an external input; the rules AI builds
        // inside Tick and is re-derived on replay.
        if(external&&Recording)Replay.Add(new ReplayEntry(TickIndex,team,$"build:{(int)kind}",0,p.X,p.Y,"Build",false));
        var def=Content.Get(kind);Teams[team].Credits-=def.Cost;Teams[team].Spent+=def.Cost;
        var b=Spawn(team,kind,p);b.Construction=def.Seconds;b.Hp=def.Health*.3f;
        foreach(var u in Units.Where(u=>u.Alive&&!u.Building))Destination(u,u.Goal);
        message=Loc.F("Constructing {0}.",def.Name);return true;
    }
    public bool CancelBuilding(Unit b,out string message)
    {
        if(Finished||!b.Alive||b.Construction<=0){message=Loc.T("Only unfinished buildings can be cancelled.");return false;}
        Teams[b.Team].Credits+=Content.Get(b.Kind).Cost*.75f;b.Hp=0;message=Loc.T("Construction cancelled. 75% refunded.");return true;
    }
    public string RecruitmentRequirement(int team,Kind kind,int producerId)
    {
        if(Finished)return "Match has ended.";
        var def=Content.Get(kind);var producer=Get(producerId);
        if(producer==null||producer.Team!=team||producer.Kind!=def.Producer||!producer.Ready)return "Select a completed production building.";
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
        Teams[team].Credits-=def.Cost;Teams[team].Spent+=def.Cost;producer.Queue.Add(new(kind));message=Loc.F("Queued {0}.",def.Name);return true;
    }
    public bool CancelProduction(Unit b)
    {if(Finished||!b.Alive||b.Queue.Count==0)return false;Teams[b.Team].Credits+=Content.Get(b.Queue[^1].Kind).Cost;b.Queue.RemoveAt(b.Queue.Count-1);return true;}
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
            if(u.Position.DistanceTo(refinery.Position)<1.6f){Teams[u.Team].Credits+=u.Cargo;Teams[u.Team].Earned+=u.Cargo;u.Cargo=0;u.Reason="Cargo delivered";}
            else if(Time>=u.RepathAt)
            {
                // A nearby refinery may be enclosed. Choose a reachable service
                // approach only when replanning, not once per simulation frame.
                var reachable=Units.Where(b=>b.Team==u.Team&&b.Kind==Kind.Refinery&&b.Ready)
                    .OrderBy(b=>b.Position.DistanceSquaredTo(u.Position))
                    .FirstOrDefault(b=>Approach(b.Position,u.Position).DistanceTo(b.Position)<1.6f);
                if(reachable!=null)Destination(u,reachable.Position);
                else {u.Path.Clear();u.Reason="No reachable refinery / clear a delivery route";u.RepathAt=Time+1.2f;}
            }
        }
        else
        {
            if(u.Position.DistanceTo(ore.Position)<1.2f)
            {u.Path.Clear();if(u.Cooldown<=0){int take=Math.Min(40,Math.Min(160-u.Cargo,ore.Amount));u.Cargo+=take;ore.Amount-=take;u.Cooldown=Content.MiningBatchSeconds;u.Reason="Extracting ore";}}
            else if(Time>=u.RepathAt)Destination(u,ore.Position);
        }
    }
    private void EconomyTick(float dt)
    {
        foreach(var b in Units.Where(u=>u.Alive&&u.Building).ToArray())
        {
            if(b.Construction>0)
            {float step=MathF.Min(b.Construction,dt);b.Construction-=step;b.Hp=MathF.Min(b.MaxHp,b.Hp+b.MaxHp*.7f*step/Content.Get(b.Kind).Seconds);if(b.Construction<=0&&b.Team==0)Notice=b.Name+" ready.";continue;}
            if(b.RepairEnabled&&b.Hp<b.MaxHp&&Teams[b.Team].Credits>=dt*5){b.Hp=MathF.Min(b.MaxHp,b.Hp+dt*10);Teams[b.Team].Credits-=dt*5;}
            if(b.Queue.Count==0)continue;
            var job=b.Queue[0];job.Remaining=Math.Max(0,job.Remaining-dt*BuildingEfficiency(b));
            if(job.Remaining>0||BuildingEfficiency(b)<=0)continue;
            var exits=new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up}.Select(d=>b.Position+d*1.2f).Where(p=>(job.Kind==Kind.Tidebreaker?SeaWalkable(Cell(p)):Content.Get(job.Kind).Layer==CombatLayer.Air?InAirBounds(p):Walkable(Cell(p)))&&!Units.Any(u=>u.Alive&&!u.Building&&u.Layer==Content.Get(job.Kind).Layer&&u.Position.DistanceTo(p)<.5f)).ToArray();
            if(exits.Length==0)continue;
            var launch=job.Kind==Kind.Harvester?exits[0]:exits.FirstOrDefault(p=>ProductionExitReaches(job.Kind,p,b.Rally),exits[0]);
            var born=Spawn(b.Team,job.Kind,launch);Teams[b.Team].Produced++;b.Queue.RemoveAt(0);
            if(born.Kind==Kind.Harvester){var ore=RefineryRallyOre(b)??PreferredOre(born);if(ore!=null){Order(born,"harvest",ore.Id,ore.Position,"Automatic mining cycle");born.Source="Economy";}}
            else {Order(born,"move",-1,b.Rally,"Factory rally point");born.Source="Rally";}
            if(b.Team==0)Notice=Loc.F("{0} ready.",born.Name);
        }
    }
    // Exposed for the rule suite: the director normally runs on its own cadence inside Tick.
    internal void RunComputerDirectorForTest()=>ComputerTick();
    private void ComputerTick()
    {
        if(!ComputerEnabled)return;
        if(Participants==null){if(Time<directorAt)return;directorAt=Time+Difficulties.Get(Difficulty).DirectorInterval;ComputerTick(1);return;}
        foreach(var player in Participants.Players)
        {
            int team=player.Id;
            if(!IsComputer(team)||Time<directorTimes[team])continue;
            directorTimes[team]=Time+Difficulties.Get(DifficultyFor(team)).DirectorInterval;
            ComputerTick(team);
        }
    }
    private void ComputerTick(int team)
    {
        var pressure=Difficulties.Get(DifficultyFor(team));
        pressure=pressure with {RecruitAt=Math.Max(10,pressure.RecruitAt+RulesFor(team).RecruitShift)};
        TryRuleExpansion(team);
        if(FundRelayRecovery(team))return;
        if(TryRecoverMiningExpansion(team))return;
        bool recovering=ReserveRecoveryFunds(team);
        if(!recovering&&RecruitRecoveryMedic(team,pressure.ArmyTarget,pressure.QueueDepth))return;
        var plan=recovering?new[]{Kind.Refinery,Kind.PowerPlant}:new[]{Kind.PowerPlant,Kind.Refinery,Kind.Barracks,Kind.Factory};
        Kind? need=plan.Where(k=>k!=Kind.Refinery||PotentialMiningIncome(team)||NeedsOreDelivery(team)).Where(k=>!Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==k)).Select(k=>(Kind?)k).FirstOrDefault();
        if(need==null&&Supply(team)<Demand(team)+20&&!Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PowerPlant&&!u.Ready))need=Kind.PowerPlant;
        if(need==null&&!recovering&&Has(team,Kind.Barracks)&&!Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Sentinel)&&Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Airborne&&CanSee(team,u)))need=Kind.Sentinel;
        if(need==null&&!recovering)need=PlannedMissileDefense(team);
        bool airEconomy=!recovering&&Has(team,Kind.Factory)&&CountWithQueues(team,Kind.Harvester)>=2;
        int scoutTarget=DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2;
        if(need==null&&airEconomy&&Time>pressure.RecruitAt+45&&Teams[team].Credits>=Content.Get(Kind.DroneBay).Cost+350&&!Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.DroneBay))need=Kind.DroneBay;
        if(need==null&&!recovering)need=PlannedShipyard(team);
        if(need==null&&!recovering)need=PlannedPhotonDefense(team);
        // A mature economy adds the superweapon: one conduit, funded with a margin so the charge is not the
        // only thing the computer owns.
        // Superweapons are faction technology, so the computer asks for the ones it can actually build; a
        // refusal from BuildRequirement would otherwise leave it retrying a building it may never own.
        bool ownsBastion=Teams[team].Faction==Faction.Bastion;
        if(need==null&&!recovering&&Time>420&&CountWithQueues(team,Kind.Harvester)>=2&&ownsBastion&&
            Teams[team].Credits>=Content.Get(Kind.StormConduit).Cost+400&&
            !Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.StormConduit))need=Kind.StormConduit;
        if(need==null&&!recovering&&Time>420&&CountWithQueues(team,Kind.Harvester)>=2&&!ownsBastion&&
            Teams[team].Credits>=Content.Get(Kind.MissileSilo).Cost+400&&
            !Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.MissileSilo))need=Kind.MissileSilo;
        if(need==null&&!recovering&&Time>480&&CountWithQueues(team,Kind.Harvester)>=2&&ownsBastion&&
            Teams[team].Credits>=Content.Get(Kind.FieldEmitter).Cost+400&&
            !Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.FieldEmitter))need=Kind.FieldEmitter;
        if(need==null&&!recovering&&Time>480&&CountWithQueues(team,Kind.Harvester)>=2&&!ownsBastion&&
            Teams[team].Credits>=Content.Get(Kind.ChronoChamber).Cost+400&&
            !Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.ChronoChamber))need=Kind.ChronoChamber;
        int airDefenseReserve=0;
        if(need!=null)
        {
            var offsets=new[]{new Vector2(-1,3),new Vector2(-3,3),new Vector2(-3,0),new Vector2(0,-3),new Vector2(-3,-3),new Vector2(-5,1),new Vector2(-5,-2),new Vector2(-1,-5)};
            var home=Base(team).Position;
            if(Participants!=null&&RadialBuildSites)
            {
                var inward=(RelayPosition-home).Normalized();var tangent=new Vector2(-inward.Y,inward.X);
                offsets=offsets.Select(off=>inward*off.X+tangent*off.Y).ToArray();
            }
            var anchor=need==Kind.PhotonArray?home+(EnemyBase(team).Position-home).Normalized()*3:home;
            var fallback=from x in Enumerable.Range(0,Width)
                         from y in Enumerable.Range(0,Height)
                         let position=new Vector2(x,y)
                         orderby position.DistanceSquaredTo(anchor)
                         select position;
            var sites=need==Kind.Sentinel&&!LegacyAirDefensePlacement?AirDefenseSites(team,fallback):need is Kind.PhotonArray or Kind.Aegis?fallback:offsets.Select(off=>home+off).Concat(fallback);
            if(Participants!=null&&RadialBuildSites&&need==Kind.Refinery)
            {
                // Use only known nonempty deposits; construction legality still protects
                // mineral clearance, visibility, building spacing and the core radius.
                var deposit=Ores.Where(o=>IsExplored(team,o.Position)&&KnownOreAmount(team,o)>0)
                    .OrderBy(o=>o.Position.DistanceSquaredTo(home)).ThenBy(o=>o.Id).FirstOrDefault();
                if(deposit!=null)sites=fallback.OrderBy(p=>p.DistanceSquaredTo(deposit.Position)).ThenBy(p=>p.DistanceSquaredTo(home));
            }
            foreach(var site in sites)
            {
                if(need==Kind.Sentinel&&BuildSiteRequirement(team,need.Value,site)=="")airDefenseReserve=Content.Get(Kind.Sentinel).Cost;
                if(Build(team,need.Value,site,out _)){airDefenseReserve=0;break;}
            }
        }
        var supportTarget=recovering?null:ComputerSupportTarget(team);
        int supportReserve=ComputerSupportReserve(team,supportTarget);
        if(supportTarget!=null&&Teams[team].Credits>=400+Math.Max(250,ComputerTechnologyReserve(team))&&
            CastSupport(team,supportTarget.Position,out _))supportReserve=0;
        TickComputerStorm(team);
        TickComputerWarhead(team);
        TickComputerChronoField(team);
        TickComputerTransport(team);
        if(!recovering&&ComputerTechnologyReserve(team)==0&&supportReserve==0)ExpandComputer(team);
        if(!recovering)RecruitComputerNavy(team,pressure.ArmyTarget,pressure.QueueDepth);
        int nonNavalLimit=pressure.ArmyTarget-(!recovering&&NavalCapacityPlan(team)?Math.Max(0,(DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2)-CountWithQueues(team,Kind.Tidebreaker)):0);
        bool missilePlan=airEconomy&&Time>=240&&Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Building&&CanSee(team,u));
        if(missilePlan&&CountWithQueues(team,Kind.Atlas)<1&&Teams[team].Credits>=Content.Get(Kind.Atlas).Cost+350&&ReservedMobileCount(team)<nonNavalLimit)
        {
            var factory=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.Factory&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(factory!=null)Enqueue(team,Kind.Atlas,factory.Id,out _);
        }
        bool airThreat=Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Airborne&&CanSee(team,u));
        int technologyReserve=recovering?0:Math.Max(airDefenseReserve,Math.Max(ComputerTechnologyReserve(team),supportReserve));
        if(!recovering&&!HomeThreatened(team))technologyReserve=Math.Max(technologyReserve,RulesFor(team).Reserve);
        if(airEconomy&&airThreat&&Time>=180&&Teams[team].Credits>=Content.Get(Kind.Kestrel).Cost+350&&CountWithQueues(team,Kind.Kestrel)<1&&ReservedMobileCount(team)<nonNavalLimit)
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Kestrel,bay.Id,out _);
        }
        if(airEconomy&&Time>pressure.RecruitAt+45&&Teams[team].Credits>=Content.Get(Kind.Wisp).Cost+Math.Max(350,technologyReserve)&&CountWithQueues(team,Kind.Wisp)<scoutTarget&&ReservedMobileCount(team)<nonNavalLimit)
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Wisp,bay.Id,out _);
        }
        if(airEconomy&&Time>200&&Teams[team].Credits>=Content.Get(Kind.Skyhammer).Cost+Math.Max(400,technologyReserve)&&
            CountWithQueues(team,Kind.Skyhammer)<1&&Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Building&&CanSee(team,u))&&
            ReservedMobileCount(team)<nonNavalLimit&&Has(team,Kind.Factory))
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Skyhammer,bay.Id,out _);
        }
        if(airEconomy&&Time>240&&Teams[team].Credits>=Content.Get(Kind.Marauder).Cost+Math.Max(400,technologyReserve)&&
            CountWithQueues(team,Kind.Marauder)<1&&Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&!u.Building&&!u.Airborne&&CanSee(team,u))&&
            ReservedMobileCount(team)<nonNavalLimit&&Has(team,Kind.Barracks))
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Marauder,bay.Id,out _);
        }
        int plannedRaiders=DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2;
        int raiderTarget=Time>150?plannedRaiders:0;
        if(airEconomy&&Teams[team].Credits>=Content.Get(Kind.Hornet).Cost+Math.Max(350,technologyReserve)&&CountWithQueues(team,Kind.Hornet)<raiderTarget&&ReservedMobileCount(team)<nonNavalLimit)
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Hornet,bay.Id,out _);
        }
        int groundLimit=pressure.ArmyTarget-(!recovering&&NavalCapacityPlan(team)?Math.Max(0,(DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2)-CountWithQueues(team,Kind.Tidebreaker)):0)-(missilePlan?Math.Max(0,1-CountWithQueues(team,Kind.Atlas)):0)-(airEconomy&&airThreat&&Time>=180?Math.Max(0,1-CountWithQueues(team,Kind.Kestrel)):0)-(airEconomy?Math.Max(0,scoutTarget-CountWithQueues(team,Kind.Wisp))+Math.Max(0,plannedRaiders-CountWithQueues(team,Kind.Hornet)):0);
        int harvesterTarget=ComputerHarvesterTarget(team);
        foreach(var b in Units.Where(u=>u.Team==team&&u.Ready&&u.Queue.Count<pressure.QueueDepth).ToArray())
        {
            if(b.Kind==Kind.Refinery&&PotentialMiningIncome(team)&&CountWithQueues(team,Kind.Harvester)<harvesterTarget&&ReservedMobileCount(team)<pressure.ArmyTarget)Enqueue(team,Kind.Harvester,b.Id,out _);
            var infantry=Teams[team].Produced%(RuleSetFor(team)==RuleSet.Counterattack?2:3)==(RuleSetFor(team)==RuleSet.Counterattack?1:2)?Kind.Rocket:Kind.Infantry;
            if(StrategyFor(team)?.Production=="armor")infantry=Kind.Rocket;
            if(!recovering&&Time>pressure.RecruitAt&&ReservedMobileCount(team)<groundLimit&&b.Kind==Kind.Barracks&&Teams[team].Credits>180&&Teams[team].Credits>=Content.Get(infantry).Cost+technologyReserve)Enqueue(team,infantry,b.Id,out _);
            var vehicle=Teams[team].Produced%5==4?Kind.Medic:Teams[team].Produced%5==3?Kind.Artillery:Kind.Tank;
            if(StrategyFor(team)?.Production=="siege"&&Teams[team].Produced%3==0)vehicle=Kind.Artillery;
            if(!recovering&&(DifficultyFor(team)==OpponentDifficulty.Standard||Time>pressure.RecruitAt)&&ReservedMobileCount(team)<groundLimit&&b.Kind==Kind.Factory&&Teams[team].Credits>=Content.Get(vehicle).Cost+technologyReserve)Enqueue(team,vehicle,b.Id,out _);
        }
    }
    public void Tick(float dt)
    {
        trafficMovers.Clear();
        if(Finished)return;Time+=dt;TickStormCharge(dt);TickStorms();TickNukeCharge(dt);TickRadiation(dt);
        BattleScars.RemoveAll(e=>Time-e.At>=90);
        TickChronoFieldCharges(dt);TickChronoShifts();TickFields();DrainRepaths();if(Time>=visionAt)RefreshVision();Shots.RemoveAll(s=>Time-s.At>.24f);Destructions.RemoveAll(e=>Time-e.At>DestructionDrawing.Duration);foreach(var owner in Enumerable.Range(0,Teams.Length))RememberMissileThreat(owner);TickMissileDefense();ResolveShells();TickSupport();TickRelay(dt);EconomyTick(dt);TickDroneService(dt);ComputerTick();
        foreach(var u in Units.Where(u=>u.Alive).ToArray())
        {
            if(!u.Ready)continue;u.Cooldown-=dt;if(u.Kind==Kind.PhotonArray){TickPhotonArray(u,dt);continue;}if(u.Building&&u.DisabledUntil>Time)continue;
            // Production rallies retain their move mission after arrival. A stopped
            // battery must still deploy; actual movement/crowding resets it below.
            if(u.Kind is Kind.Artillery or Kind.Atlas)u.Deployed=u.Path.Count>0&&u.Action is "move" or "retreat"?0:u.Deployed+dt;
            if(u.Kind==Kind.Harvester&&u.Action=="harvest")Harvest(u,dt);
            var target=Get(u.Target);
            if(u.Action=="repair"&&target!=null&&target.Team==u.Team&&u.Kind==Kind.Medic&&!target.Airborne&&u.Position.DistanceTo(target.Position)<=u.Range&&ClearShot(u.Position,target.Position))
            {if(u.Cooldown<=0&&target.Hp<target.MaxHp&&Teams[u.Team].Credits>=3){target.Hp=MathF.Min(target.MaxHp,target.Hp+(u.Faction==Faction.Bastion?12:9));Teams[u.Team].Credits-=3;u.Cooldown=.7f;Shots.Add(new(u.Position,target.Position,true,Time));}continue;}
            if(u.Armed&&!servicedUnits.Contains(u.Id))
            {
                var enemy=target!=null&&AreHostile(target.Team,u.Team)&&Combat.CanTarget(u,target)&&CanSee(u.Team,target)&&ClearWeaponLine(u,target)&&u.Position.DistanceTo(target.Position)>=u.MinRange?target:null;
                if(enemy==null||u.Position.DistanceTo(enemy.Position)>u.Range)
                {
                    // Single pass with the cheapest tests first. This replaces a per-unit
                    // Where/OrderBy/ThenBy query that allocated and sorted for every armed unit
                    // on every tick, and it hoists the Range/MinRange switch expressions out of
                    // the candidate loop. Selection is unchanged: artillery still prefers
                    // buildings, then the nearest target, then the lowest id.
                    bool artillery=u.Kind==Kind.Artillery;
                    float rangeSquared=u.Range*u.Range,minRangeSquared=u.MinRange*u.MinRange;
                    Unit? best=null;float bestDistanceSquared=0;bool bestPreferred=false;
                    for(int i=0;i<Units.Count;i++)
                    {
                        var candidate=Units[i];
                        if(!candidate.Alive||!AreHostile(candidate.Team,u.Team)||!Combat.CanTarget(u,candidate))continue;
                        // The visibility grid lookup is cheap and rejects most candidates, so it
                        // stays ahead of the distance arithmetic; the weapon-line raycast is the
                        // expensive test and stays last, after the range rejection.
                        if(!CanSee(u.Team,candidate))continue;
                        float distanceSquared=candidate.Position.DistanceSquaredTo(u.Position);
                        if(distanceSquared>rangeSquared||distanceSquared<minRangeSquared)continue;
                        if(!ClearWeaponLine(u,candidate))continue;
                        bool preferred=artillery&&candidate.Building;
                        if(best==null||preferred&&!bestPreferred
                            ||preferred==bestPreferred&&(distanceSquared<bestDistanceSquared||distanceSquared==bestDistanceSquared&&candidate.Id<best.Id))
                        {best=candidate;bestDistanceSquared=distanceSquared;bestPreferred=preferred;}
                    }
                    enemy=best;
                }
                if(enemy!=null&&u.Position.DistanceTo(enemy.Position)<=u.Range)
                {
                    u.Facing=(enemy.Position-u.Position).Normalized();
                    float deploy=u.Kind==Kind.Atlas?2:u.Kind==Kind.Artillery?1.25f:0;
                    if(u.Cooldown<=0&&u.Deployed>=deploy)
                    {
                        if(u.Kind is Kind.Artillery or Kind.Atlas)
                            Shells.Add(new(u.Team,u.Position,enemy.Position,Time,Time+(u.Kind==Kind.Atlas?3:1.2f),u.Kind==Kind.Atlas));
                        else {ApplyDamage(enemy,Combat.Damage(u,enemy),u.Team);Shots.Add(new(u.Position,enemy.Position,false,Time,u.Airborne,enemy.Airborne,SourceKind:u.Kind));}
                        u.Cooldown=Combat.Reload(u.Kind)/(u.Building?Efficiency(u.Team):1);
                        if(u.Kind==Kind.Skyhammer)
                        {
                            var heading=(enemy.Position-u.Position);
                            u.PassHeading=heading.LengthSquared()>.01f?heading.Normalized():u.Facing;
                            u.PassUntil=Time+1.6f;
                            u.Reason="Bomb released / breaking away";
                        }
                    }
                    // A strike fighter on its pass keeps flying even while a target is in range: that is the
                    // difference between a pass and a hover.
                    if(u.Action!="move"&&u.Action!="retreat"&&!(u.Kind==Kind.Skyhammer&&u.PassUntil>Time))continue;
                }
            }
            if(u.Kind==Kind.Skyhammer&&u.PassUntil>Time)
            {
                var exit=u.Position+u.PassHeading*7f;
                exit=new(Math.Clamp(exit.X,0.5f,Width-.5f),Math.Clamp(exit.Y,0.5f,Height-.5f));
                u.Path.Clear();u.Path.Add(exit);u.RepathAt=Time+.5f;
            }
            else if(u.Kind==Kind.Skyhammer&&u.PassUntil>0)
            {
                // The bombing pass is temporary steering, not a replacement mission.
                u.PassUntil=0;u.Path.Clear();u.RepathAt=Time;
                if(u.Action is "move" or "advance" or "retreat")RequestPath(u);
            }
            if(u.Building||u.Action=="hold")continue;
            if(target!=null&&(u.Action=="repair"||(u.Action=="attack"&&Combat.CanTarget(u,target)&&CanSee(u.Team,target)))&&Time>=u.RepathAt)Destination(u,target.Position);
            // A movement order with no path is either still waiting for its turn or has lost its route,
            // for example across a save and restore. Both cases re-request rather than completing.
            // Only a unit that is genuinely away from its goal re-requests: a unit that has effectively
            // arrived must stay settled, otherwise it would oscillate between "arrived" and "moving" and
            // the rules that watch for a settled group would never see one.
            if(u.Path.Count==0&&!PathPending(u)&&Time>=u.RepathAt&&u.Position.DistanceTo(u.Goal)>.6f
                &&u.Action is "move" or "advance" or "retreat")
                RequestPath(u);
            if(u.Path.Count>0)
            {
                if(!(CanMoveTo(u,u.Path[0]))){RequestPath(u);continue;}
                var delta=u.Path[0]-u.Position;var p=u.Position+delta.LimitLength(u.Speed*dt);if(CanMoveTo(u,p)){if(u.Kind is Kind.Artillery or Kind.Atlas&&p.DistanceTo(u.Position)>.0001f)u.Deployed=0;if(p.DistanceSquaredTo(u.Position)>.00000001f)trafficMovers.Add(u.Id);u.Position=p;}
                if(delta.Length()>.01f)u.Facing=delta.Normalized();
                // Surface steering may pass an intermediate node within its cell,
                // instead of forcing opposing vehicles through the exact same point.
                // Final destinations and aircraft retain their precise arrival tolerance.
                float waypointTolerance=u.Path.Count>1&&!u.Airborne?.42f:.08f;
                if(u.Position.DistanceTo(u.Path[0])<waypointTolerance)u.Path.RemoveAt(0);
            }
            if(float.IsPositiveInfinity(u.LockUntil)&&!PathPending(u)&&!(u.Kind==Kind.Skyhammer&&u.PassUntil>Time)
                &&((u.Action=="move"&&u.Path.Count==0)||(u.Action=="attack"&&target==null)))
            {
                // A queued plan continues from here; without one the unit stops and stays player-locked.
                if(!StartQueuedOrder(u)){u.LockUntil=0;u.Action="hold";u.Reason="Player objective complete";u.Revision++;}
            }
        }
        ResolveCrowding(dt);
        if(Participants!=null){ResolveParticipantEliminations();return;}
        if(!Base(0).Alive||!Base(1).Alive){Finished=true;Winner=Base(0).Alive?0:Base(1).Alive?1:2;EndReason=Loc.T("Command core destroyed");}
    }
}
