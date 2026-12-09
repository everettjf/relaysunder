// Simulation.cs — 战斗世界的状态容器与固定步长主循环，协调经济、单位行为和延迟伤害结算。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Simulation 构造函数、Tick、TickWorldSystems、TickUnit。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// 本分文件负责：战斗世界的状态容器与固定步长主循环，协调经济、单位行为和延迟伤害结算；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
#if DIAGNOSTICS
    // Nested timing observations only; excluded from production and world snapshots.
    internal Action<string,double>? StepMeasured;
    // Each phase also reports what it allocated on this thread, as "alloc:<phase>" in kilobytes, so an
    // allocation-heavy fixture can be traced to a phase without a profiler.
    private long measuredAllocated;
    private static readonly Dictionary<string,string> allocationLabels=new();
    private void MeasureStepPhase(string phase,ref long started)
    {
        if(StepMeasured==null)return;
        long now=System.Diagnostics.Stopwatch.GetTimestamp();
        StepMeasured(phase,System.Diagnostics.Stopwatch.GetElapsedTime(started,now).TotalMilliseconds);
        long allocated=GC.GetAllocatedBytesForCurrentThread();
        // The label is cached: concatenating it on every call allocated ~70 bytes per measurement, which the
        // next phase then reported as its own (per-unit phases were inflated by that much a call).
        if(measuredAllocated!=0)
        {
            if(!allocationLabels.TryGetValue(phase,out var label))allocationLabels[phase]=label="alloc:"+phase;
            StepMeasured(label,(allocated-measuredAllocated)/1024.0);
            allocated=GC.GetAllocatedBytesForCurrentThread();
        }
        measuredAllocated=allocated;
        started=System.Diagnostics.Stopwatch.GetTimestamp();
    }
#endif
    public int Width => Map.Width;
    public int Height => Map.Height;
    public bool ExpandedMap { get; }
    // Independent of combat-rule revision: missing save metadata must keep historical city collisions.
    public int AtlasLayoutRevision { get; }
    private readonly CustomMap? customMap;
    private readonly ulong customMapHash;
    public CustomMap? CaptureCustomMap() => customMap?.DeepCopy();
    public MapDefinition Map => customMap?.Definition ?? participantMap ?? Maps.Get(MapIndex, ExpandedMap,AtlasLayoutRevision);

    public const int UnitCap = 64;
    public const float BuildingClearance = 3.5f;
    internal float DiagnosticBuildingClearance = BuildingClearance;
    internal float BuildingSeparation(Kind first, Kind second)
    {
        bool Compact(Kind kind) => kind is Kind.Turret or Kind.Sentinel or Kind.Aegis or Kind.PhotonArray;
        // Walls join each other cell to cell (diagonals too) and may stand one cell from ordinary structures, but keep
        // a two-cell lane around anything that produces, docks or launches, so a wall never closes an exit.
        if (first == Kind.Wall || second == Kind.Wall)
        {
            var other = first == Kind.Wall ? second : first;
            return other == Kind.Wall ? .9f : other is Kind.Base or Kind.Barracks or Kind.Factory or Kind.DroneBay or Kind.Shipyard or Kind.Refinery ? 2.9f : 1.9f;
        }
        // Archived compact maps have too little shoreline/build area for the new spacing.
        if (!ExpandedMap)
            return Compact(first) || Compact(second) ? 2 : 2.5f;
        return Compact(first) && Compact(second) ? 2.5f : DiagnosticBuildingClearance;
    }

    // The roster owns the list and its id index; Units is the read-only view over the same list.
    private readonly UnitRoster units = new();
    private readonly List<Unit> tickUnits = new();
    public UnitCollection Units { get; }
    internal UnitRoster MutableUnits => units;
    public readonly List<Shot> Shots = new();
    // Direct fire inside one tick is collected and applied after every unit has had its turn.
    // Applying it inside the loop made the result depend on unit list order: the unit processed
    // first could kill a target before that target fired back in the same tick. That gave the
    // owner spawned first a first-strike advantage and decided mirror matches by spawn slot
    // instead of by play, so an identical army on identical ground could not draw or be reversed.
    private readonly List<(Unit Target, float Amount, int Owner, bool DirectFire, bool Fragment, Unit? Source)> pendingDirectDamage = new();
    // Versioned so the vision pass can reuse line-of-sight results exactly (CellSet.Version, Vision.cs).
    public readonly CellSet Rocks = new();
    // Ground elevation per cell (0 = plain, 1..MaxElevation = high ground) and the cells that join two
    // heights. Built from map data; the diagnostic fixtures set cells directly through SetElevation.
    public const int MaxElevation = 3;
    public readonly byte[] Elevation = null!;
    public readonly bool[] RampCell = null!;
    public readonly List<Ore> Ores = new()
    {
        new(10000, new(2, 3)),
        new(10001, new(21, 17)),
        new(10002, new(8, 17)),
        new(10003, new(15, 3))
    };
    public readonly Economy[] Teams;
    public float Time;
    public int Winner = -1, Applied;
    public bool Finished, ComputerEnabled = true;
    public bool Surrender(int team)
    {
        if (Participants != null)
        {
            bool accepted = SurrenderParticipant(team);
            if (accepted && Recording)
                Replay.Add(new(TickIndex, team, "surrender", -1, 0, 0, "Surrender", false) { Owner = team });
            return accepted;
        }

        if (Finished || team < 0 || team > 1)
            return false;
        Finished = true;
        Winner = 1 - team;
        EndReason = GameText.T(team == 0 ? "You surrendered" : "Opponent surrendered");
        return true;
    }

    public string EndReason = "", Notice = "Build a power plant, then a refinery.";
    public bool StationaryArmorEnabled = true;
    public bool ActualStationaryArmor = true;
    private int nextId;
    private float directorAt;
    public int MapIndex { get; private set; }

    // Shared by the live lobby and its deterministic playtest. Opponent style is chosen by the caller.
    public const int DefaultSkirmishCredits=5000;
    internal static Simulation ForSkirmish(int map, Faction player, Faction opponent, OpponentDifficulty difficulty,
        int credits, bool modern, RuleSet style) => new(map, player, opponent, startingCredits: credits,
            wideOreFields: true, officeGarrisons: true)
    {
        Difficulty = difficulty, ModernControls = modern, SurfaceMovementRecovery = modern,
        SoftBodySpacing = modern, ShapedFootprints = modern, WideVehicleSpacing = modern,
        CombinedArms = modern, OpponentStyle = style, TerritorialOpening = modern && difficulty != OpponentDifficulty.Veteran
    };

    public Simulation(int mapIndex = 0, Faction playerFaction = Faction.Legacy, Faction enemyFaction = Faction.Legacy, bool expandedMap = true, MatchParticipants? participants = null, bool adaptiveParticipantLayout = false, int startingCredits = 1200, bool wideOreFields = false, int atlasLayoutRevision = 3, bool officeGarrisons = false, int officeRulesRevision = 14, CustomMap? customMap = null)
    {
        Units = new UnitCollection(units.Items);
        if (startingCredits is < 0 or > 100000)
            throw new ArgumentOutOfRangeException(nameof(startingCredits));
        if (mapIndex < 0 || mapIndex >= Maps.All.Length || !expandedMap && mapIndex >= Maps.LegacyCount)
            throw new ArgumentOutOfRangeException(nameof(mapIndex));
        if(atlasLayoutRevision is not (1 or 2 or 3))throw new ArgumentOutOfRangeException(nameof(atlasLayoutRevision));
        if (customMap != null)
        {
            customMap.ValidateStructure();
            if (!expandedMap || participants == null || participants.Players.Count != customMap.Definition.Players || customMap.Definition.Ore.Length == 0 || customMap.Definition.Relay == null)
                throw new ArgumentException("Custom maps require matching participants, expanded geometry and resources.");
            this.customMap = customMap.DeepCopy();
            customMapHash = this.customMap.ContentHash();
        }
        AtlasLayoutRevision=customMap != null ? 3 : (participants==null?WorldAtlas.Contains(mapIndex):(int)participants.Battlefield>=5)?atlasLayoutRevision:1;
        Participants = participants;
        AdaptiveParticipantLayout = participants != null && adaptiveParticipantLayout;
        SurfaceMovementRecovery = AdaptiveParticipantLayout;
        SoftBodySpacing = AdaptiveParticipantLayout;
        ShapedFootprints = AdaptiveParticipantLayout;
        WideVehicleSpacing = AdaptiveParticipantLayout;
        CombinedArms = AdaptiveParticipantLayout;
        if (AdaptiveParticipantLayout)
            ParticipantRulesRevision = 35;
        Lifecycle = participants == null ? null : new ParticipantLifecycle(participants);
        participantMap = customMap != null || participants == null ? null : ParticipantBattlefield.Create(participants.Players.Count, participants.Battlefield, AdaptiveParticipantLayout,AtlasLayoutRevision);
        Teams = Enumerable.Range(0, participants?.Players.Count ?? 2).Select(_ => new Economy { Credits = startingCredits }).ToArray();
        directorTimes = new float[Teams.Length];
        if (participants != null)
            foreach (var player in participants.Players)
                Teams[player.Id].Faction = player.Faction;
        else
        {
            Teams[0].Faction = playerFaction;
            Teams[1].Faction = enemyFaction;
        }

        if (participants != null && (int)participants.Battlefield >= 5)
            mapIndex = WorldAtlas.FirstIndex + (int)participants.Battlefield - 5;
        MapIndex = mapIndex;
        ExpandedMap = expandedMap;
        var map = Map;
        if(officeRulesRevision is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14))throw new ArgumentOutOfRangeException(nameof(officeRulesRevision));
        OfficeRulesRevision=officeRulesRevision;
        OfficeGarrisonsEnabled=officeGarrisons&&map.LayoutRevision>=2;
        if(OfficeGarrisonsEnabled)offices.AddRange(OfficePlot.FromMap(map).Select(p=>new OfficeGarrison(p)));
        Visible = new bool[Teams.Length, Width, Height];
        Explored = new bool[Teams.Length, Width, Height];
        Elevation = new byte[Width * Height];
        RampCell = new bool[Width * Height];
        if (map.Water != null)
            Water.UnionWith(map.Water);
        foreach (var rock in map.Rocks)
            Rocks.Add(rock);
        ApplyMapElevation(map);
        // Both paths build the list from the map. The two-player path used to reposition the four deposits the
        // field is seeded with and never add any, so the maps that author six or eight - Glacier Strait, Canyon
        // Pass, Ashfall Atoll and Bitumen Flats - silently dropped everything past the fourth in a normal 1v1,
        // including the central deposits their briefings promise. The ore check caught it.
        Ores.Clear();
        for (int i = 0; i < map.Ore.Length; i++)
            Ores.Add(new Ore(10000 + i, map.Ore[i]));
        if (participants == null)
        {
            Spawn(0, Kind.Base, map.PlayerStart ?? new(2, 10));
            Spawn(1, Kind.Base, map.EnemyStart ?? new(21, 10));
        }
        else
            foreach (var player in participants.Players)
                Spawn(player.Id, Kind.Base, customMap?.Definition.Spawns![player.SpawnSlot] ?? ParticipantBattlefield.StartForMap(participants.Players.Count, player.SpawnSlot, participants.Battlefield, AdaptiveParticipantLayout));
        if (wideOreFields)
            ExpandOreFields();
        AssignOreGrades();
        foreach (int team in Enumerable.Range(0, Teams.Length))
        {
            var home = Base(team).Position;
            var initialOre = customMap != null || participants?.Battlefield is ParticipantMap.FrontierExpanse or ParticipantMap.TempestCoast or ParticipantMap.MesaShelf ? Ores.OrderBy(ore => ore.Position.DistanceSquaredTo(home)).First() : Ores[participants?.Players[team].SpawnSlot ?? team];
            // Two guards stand one step in front of the core, one to each side of the facing
            // direction, so their placement is the same shape on every map orientation.
            var forward = HomeForward(team);
            var side = new Vector2(-forward.Y, forward.X);
            Spawn(team, Kind.Infantry, home + forward * 2 - side);
            Spawn(team, Kind.Infantry, home + forward * 2 + side);
            var h = Spawn(team, Kind.Harvester, expandedMap ? home + (initialOre.Position - home).Normalized() * 3 : new(team == 0 ? 2 : 21, team == 0 ? 7 : 13));
            Order(h, "harvest", initialOre.Id, initialOre.Position, "Initial mining assignment");
            h.Source = "Economy";
        }

        RefreshVision();
        for (int team = 0; team < Teams.Length; team++)
        {
            var home = Base(team).Position;
            var initialOre = customMap != null || participants?.Battlefield is ParticipantMap.FrontierExpanse or ParticipantMap.TempestCoast or ParticipantMap.MesaShelf ? Ores.OrderBy(ore => ore.Position.DistanceSquaredTo(home)).First() : Ores[participants?.Players[team].SpawnSlot ?? team];
            var c = Cell(initialOre.Position);
            Explored[team, c.X, c.Y] = true;
        }
    }

    public Unit Spawn(int team, Kind kind, Vector2 p)
    {
        var u = new Unit
        {
            SchedulingStartedAt = Time,
            BalanceEra = Rules.BalanceEra,
            Id = nextId++,
            Team = team,
            Kind = kind,
            Faction = Teams[team].Faction,
            Position = p,
            BracePosition = p,
            Goal = p,
            Rally = p + HomeForward(team) * 2,
            AiLevel = Teams[team].DefaultAi
        };
        if (kind == Kind.Shipyard)
        {
            var coast = SeaApproach(p, p);
            u.Rally = SeaApproach(p + (coast - p) * 3, coast);
        }

        u.Hp = u.MaxHp;
        MutableUnits.Add(u);
        return u;
    }

    // Index lookup; the alive test keeps the old scan's contract that a dead roster entry is not found.
    public Unit? Get(int id) => units.Find(id) is { Alive: true } unit ? unit : null;
    public Unit Base(int team) => Units.First(u => u.Team == team && u.Kind == Kind.Base);
    // Direct fire is queued during the unit pass and applied once every unit has had its turn, so a
    // unit destroyed in this tick still returns fire. Resolving each shot inside the loop gave
    // whichever owner appears first in the unit list a first-strike advantage, which decided mirror
    // matches by spawn slot instead of by play.
    // The optional source is the firing unit: from revision 24 its rank scales the hit and a kill it lands is
    // credited to it. Area and support damage have no single shooter and stay unranked.
    private void QueueDirectDamage(Unit target, float amount, int owner, bool directFire = true, Unit? source = null) => pendingDirectDamage.Add((target, amount * RankDamage(source), owner, directFire, false, source));
    private void QueueFragmentationDamage(Unit victim, float amount, int owner, Unit? source = null) => pendingDirectDamage.Add((victim, amount * RankDamage(source), owner, false, true, source));
    /// <summary>所有单位完成本步行动后再结算已排队伤害，保证同一轮齐射语义。</summary>
    private void ResolvePendingDirectDamage()
    {
        foreach (var shot in pendingDirectDamage)
        {
            if (shot.Target == null)
                continue;
            float before = shot.Target.Hp;
            bool aliveBefore = shot.Target.Alive;
            ApplyDamage(shot.Target, shot.Amount, shot.Owner, directFire: shot.DirectFire);
            if (aliveBefore && !shot.Target.Alive && shot.Source != null)
                CreditKill(shot.Source, shot.Target);
            if (shot.Fragment && shot.Target.Hp < before)
            {
                FragmentHits[shot.Owner] = FragmentHits.GetValueOrDefault(shot.Owner) + 1;
                FragmentDamage[shot.Owner] = FragmentDamage.GetValueOrDefault(shot.Owner) + before - MathF.Max(0, shot.Target.Hp);
            }
        }

        pendingDirectDamage.Clear();
    }

    // The direction a team faces: from its own core toward the enemy, or on a radial
    // participant map toward the map centre, which is where the relay and the other owners are.
    //
    // Owner IDs must never encode a compass direction. The classic two-player maps put owner 0 in
    // the west, so "team 0 faces +X" happened to hold there; the radial layout places owners at
    // arbitrary angles, so the same expression pointed one owner at the map edge and the other at
    // the enemy. That decided mirror matches by spawn slot rather than by play.
    public Vector2 HomeForward(int team)
    {
        if (Participants != null && team >= 0 && team < Participants.Players.Count)
        {
            int count = Participants.Players.Count;
            var centre = (customMap != null || Map.LayoutRevision > 0) ? new Vector2(Width / 2f, Height / 2f) : ParticipantBattlefield.Center(count, AdaptiveParticipantLayout);
            var start = (customMap != null || Map.LayoutRevision > 0) ? Map.Spawns![Participants.Players[team].SpawnSlot] : ParticipantBattlefield.Start(count, Participants.Players[team].SpawnSlot, AdaptiveParticipantLayout);
            var inward = centre - start;
            return inward.LengthSquared() > 1e-6f ? inward.Normalized() : Vector2.Right;
        }

        var toEnemy = (Map.EnemyStart ?? Vector2.Zero) - (Map.PlayerStart ?? Vector2.Zero);
        if (toEnemy.LengthSquared() > 1e-6f)
        {
            var forward = toEnemy.Normalized();
            return team == 0 ? forward : -forward;
        }

        // Archived maps predate the start metadata. They are the original east-west two-player
        // layouts, so owner order is the only orientation they carry; without this both owners
        // would face the same way and one would rally off the map edge.
        return team == 0 ? Vector2.Right : Vector2.Left;
    }

    // Plain loops: these are asked many times a tick (every structure shot and every service bay call
    // Efficiency), and the LINQ forms allocated an iterator and a closure per call. Same sums, same order.
    public bool Has(int team, Kind k)
    {
        foreach (var u in Units) if (u.Team == team && u.Kind == k && u.Ready) return true;
        return false;
    }
    public int Supply(int team)
    {
        int total = 0;
        foreach (var u in Units) if (u.Team == team && u.Ready && u.DisabledUntil <= Time) total += Math.Max(0, Content.Get(u.Kind).Power);
        return total;
    }
    public int Demand(int team)
    {
        int total = 0;
        foreach (var u in Units) if (u.Team == team && u.Ready) total += Math.Max(0, -Content.Get(u.Kind).Power);
        return total;
    }
    // One pass over the units for both sums; a powered-down structure counts toward demand but not supply.
    public float Efficiency(int team)
    {
        int supply = 0, demand = 0;
        foreach (var u in Units)
        {
            if (u.Team != team || !u.Ready) continue;
            int power = Content.Get(u.Kind).Power;
            if (power < 0) demand -= power;
            else if (u.DisabledUntil <= Time) supply += power;
        }
        return demand <= supply ? 1f : .35f;
    }
    public int MobileCount(int team)
    {
        int count = 0;
        foreach (var u in Units) if (u.Team == team && u.Alive && !u.Building) count++;
        return count + GarrisonCount(team);
    }
    // An intact bridge deck (revision 29) is land laid over water; ships still pass beneath it.
    public bool Terrain(Vector2I p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height && !Rocks.Contains(p) && (!Water.Contains(p) || bridgeDeck.Contains(p));
    public bool Walkable(Vector2I p) => Walkable(p,null);
    // A caller may supply its own structure-cell set; otherwise the tick's shared snapshot answers while a
    // tick is running (CurrentStructureCells, invalidated on every structure change), and outside a tick
    // ordinary path and command queries inspect live units.
    private bool Walkable(Vector2I p,IReadOnlySet<Vector2I>? buildingCells) =>
        Terrain(p) && !((buildingCells ?? CurrentStructureCells())?.Contains(p) ?? Units.Any(u => u.Alive && u.Building && Occupies(u, p)));
    public int ElevationAt(Vector2I p) => p.X < 0 || p.Y < 0 || p.X >= Width || p.Y >= Height ? 0 : Elevation[p.Y * Width + p.X];
    public bool IsRamp(Vector2I p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height && RampCell[p.Y * Width + p.X];
    // High ground is walkable terrain: a unit may step between equal heights freely, and between heights
    // that differ by one level only where a ramp cell joins them. Anything else is a cliff.
    public bool HeightStep(Vector2I from, Vector2I to)
    {
        int step = Math.Abs(ElevationAt(to) - ElevationAt(from));
        if (step == 0)
            return true;
        if (step > 1)
            return false;
        return IsRamp(to) || IsRamp(from);
    }

    // Map-authored elevation: plateaus raise walkable ground, ramps join two levels. Elevation is map data,
    // so a loaded save takes it from the map definition rather than carrying it in the file.
    public void ApplyMapElevation(MapDefinition map)
    {
        foreach (var plateau in map.Plateaus ?? System.Array.Empty<Plateau>())
            for (int x = plateau.X; x < plateau.X + plateau.Width; x++)
                for (int y = plateau.Y; y < plateau.Y + plateau.Height; y++)
                    if (x >= 0 && y >= 0 && x < Width && y < Height)
                        Elevation[y * Width + x] = (byte)Math.Clamp(Math.Max(Elevation[y * Width + x], plateau.Level), 1, MaxElevation);
        foreach (var ramp in map.Ramps ?? System.Array.Empty<Vector2I>())
            if (ramp.X >= 0 && ramp.Y >= 0 && ramp.X < Width && ramp.Y < Height)
                RampCell[ramp.Y * Width + ramp.X] = true;
    }

    // Diagnostic fixtures can override authored elevation directly; saves still reload shipped map data.
    public void SetElevation(Vector2I cell, int level, bool ramp = false)
    {
        if (cell.X < 0 || cell.Y < 0 || cell.X >= Width || cell.Y >= Height)
            return;
        Elevation[cell.Y * Width + cell.X] = (byte)Math.Clamp(level, 0, MaxElevation);
        if (ramp)
            RampCell[cell.Y * Width + cell.X] = true;
    }

    public const int MaxQueuedOrders = 8;
    // Replay support: the simulation is deterministic, so the only inputs that have to be replayed are
    // the ones that come from outside it. Player orders and model or scripted-player decisions are
    // recorded with the tick they arrived on; the rules AI runs inside Tick and is reproduced by
    // re-simulating rather than by recording.
    public bool Recording;
    public readonly List<ReplayEntry> Replay = new();
    // Derived from the clock rather than stored, so a restored world reports the same tick as the one
    // that was saved without needing extra serialisation.
    public int TickIndex => (int)MathF.Round(Time * 30f);

    private void RecordReplay(Unit u, string action, int target, Vector2 goal, string reason, bool queued, bool modelOrder = false)
    {
        if (!Recording)
            return;
        Replay.Add(new ReplayEntry(TickIndex, u.Id, action, target, goal.X, goal.Y, reason.Length > 70 ? reason[..70] : reason, queued) { FormationAnchor = action=="move"&&!queued?u.FormationAnchor:null, Owner = Participants == null ? -1 : u.Team, ModelOrder = Participants != null && modelOrder, Revision = Participants != null && modelOrder ? u.Revision : -1 });
    }

    // A stable hash of everything a replay must reproduce. Scheduling bookkeeping (revisions, request
    // ages, decision counters) is deliberately excluded: it does not affect the simulated world and
    // would turn harmless timing differences into false divergence reports.
    public ulong WorldHash()
    {
        ulong hash = 14695981039346656037UL;
        void Mix(long value)
        {
            unchecked
            {
                hash ^= (ulong)value;
                hash *= 1099511628211UL;
            }
        }

        void MixText(string text)
        {
            foreach (char c in text)
                Mix(c);
            Mix(0);
        }

        if (customMap != null) { MixText("custom-map-v1"); Mix(unchecked((long)customMapHash)); }
        if (AtlasLayoutRevision>=2)
            MixText("atlas-pedestrian-layout-v2");
        if (AtlasLayoutRevision>=3)
            MixText("atlas-roadside-offices-v3");
        if (DefensiveSuppressionBudget)
            MixText("defensive-suppression-budget-v1");
        if (AdaptiveParticipantLayout)
            MixText("adaptive-participant-layout-v1");
        if (ModernControls)
            MixText("modern-controls-v1");
        if (SurfaceMovementRecovery)
            MixText("surface-movement-recovery-v1");
        if (SoftBodySpacing)
            MixText("soft-body-spacing-v1");
        if (ShapedFootprints)
            MixText("shaped-footprints-v1");
        if (WideVehicleSpacing)
            MixText("wide-vehicle-spacing-v1");
        if (CombinedArms)
            MixText("combined-arms-v1");
        if (TerritorialOpening) MixText("territorial-opening");
        if (Participants == null && OpponentStyle != RuleSet.Balanced)
            MixText("opponent-style-" + (int)OpponentStyle);
        if (FastProduction)
        {
            MixText("player-fast-production");
        }

        if (PrismTechnology)
            MixText("prism-technology-v1");
        if (VehicleFootprints)
            MixText("vehicle-footprints-v1");
        if (WideConstructionArea)
            MixText("wide-construction-area-v1");
        if (StationaryArmorEnabled)
            MixText(ActualStationaryArmor ? "stationary-armor-v2" : "stationary-armor-v1");
        Mix(TickIndex);
        Mix(RelayOwner);
        Mix((long)MathF.Round(RelayProgress * 1000));
        Mix((long)MathF.Round(Teams[0].Credits));
        Mix((long)MathF.Round(Teams[1].Credits));
        Mix(Teams[0].Earned);
        Mix(Teams[1].Earned);
        Mix(Teams[0].Produced);
        Mix(Teams[1].Produced);
        if (Rules.Engineers)
        {
            Mix(TechSitesPlaced ? 1 : 0);
            foreach (var site in TechSites)
            { Mix(site.Id); Mix((int)site.Kind); Mix((long)MathF.Round(site.Position.X * 1000)); Mix((long)MathF.Round(site.Position.Y * 1000)); Mix(site.Owner); }
        }
        if (Mission != null)
        {
            MixText(Mission.Definition.Id); Mix((long)MathF.Round(Mission.StartedAt * 1000));
            foreach (var state in Mission.States.OrderBy(e => e.Key, StringComparer.Ordinal)) { MixText(state.Key); Mix((int)state.Value); }
            foreach (var id in Mission.Fired.OrderBy(id => id, StringComparer.Ordinal)) MixText(id);
            foreach (var id in Mission.Revealed.OrderBy(id => id, StringComparer.Ordinal)) MixText(id);
        }
        if (Rules.Bridges)
        {
            Mix(BridgesPlaced ? 1 : 0);
            foreach (var bridge in Bridges)
            { Mix(bridge.Id); Mix(bridge.EndA.X); Mix(bridge.EndA.Y); Mix(bridge.EndB.X); Mix(bridge.EndB.Y); Mix((long)MathF.Round(bridge.Hp * 1000)); }
            foreach (var attack in bridgeAttacks.OrderBy(e => e.Key)) { Mix(attack.Key); Mix(attack.Value); }
        }
        if (Rules.BonusCrates)
        {
            Mix(CratesSpawned); Mix(NextCrateTick);
            foreach (var crate in Crates)
            { Mix(crate.Id); Mix((int)crate.Kind); Mix((long)MathF.Round(crate.Position.X * 1000)); Mix((long)MathF.Round(crate.Position.Y * 1000)); }
        }
        if (ReadyStructuresEnabled)
            foreach (var team in Teams)
                for (int lane = 0; lane < 2; lane++)
                { Mix(team.LaneKind[lane]); Mix((long)MathF.Round(team.LaneRemaining[lane] * 1000)); }
        if (Participants != null)
        {
            Mix(Teams.Length);
            foreach (var player in Participants.Players)
            {
                Mix(player.Id);
                Mix(player.AllianceId);
                Mix((int)player.RuleSet);
                Mix((int)player.Controller);
                Mix((int)player.Difficulty);
                Mix((long)MathF.Round(Teams[player.Id].Credits * 1000));
                Mix(Teams[player.Id].Earned);
                Mix(Teams[player.Id].Produced);
                Mix(Lifecycle!.IsActive(player.Id) ? 1 : 0);
                Mix((long)MathF.Round(directorTimes[player.Id] * 1000));
            }
        }

        foreach (var strategy in ModelStrategies.Values.Where(p => p.Until > Time).OrderBy(p => p.Owner))
        {
            Mix(strategy.Owner);
            Mix(strategy.Enemy);
            MixText(strategy.Production);
            Mix(strategy.Expand ? 1 : 0);
            Mix((long)MathF.Round(strategy.Until * 1000));
        }

        foreach (var ore in Ores.OrderBy(o => o.Id))
        {
            Mix(ore.Id);
            Mix(ore.Amount);
            if (ore.FieldRadius > 0)
            {
                MixText("ore-field-v1");
                Mix((long)MathF.Round(ore.FieldRadius * 1000));
                Mix((long)MathF.Round(ore.Position.X * 1000));
                Mix((long)MathF.Round(ore.Position.Y * 1000));
            }
        }

        foreach (var unit in Units.OrderBy(u => u.Id))
        {
            if (Rules.ArtilleryPulse)
            {
                Mix(unit.PulseSource);
                Mix((long)MathF.Round(unit.PulseUntil * 1000));
                Mix((long)MathF.Round(unit.PulseCenter.X * 1000));
                Mix((long)MathF.Round(unit.PulseCenter.Y * 1000));
            }

            if (StationaryArmorEnabled)
                Mix((long)MathF.Round(unit.BraceTimer * 1000));
            if (Rules.VehicleTurning)
                Mix((long)MathF.Round(unit.Throttle * 1000));
            if (StationaryArmorEnabled && ActualStationaryArmor)
            {
                Mix((long)MathF.Round(unit.BracePosition.X * 1000));
                Mix((long)MathF.Round(unit.BracePosition.Y * 1000));
            }

            if (unit.Kind == Kind.PrismTank||OfficeDefenseEnabled&&unit.Kind==Kind.PhotonArray)
            {
                Mix(unit.PrismTarget);
                Mix((long)MathF.Round(unit.PhotonCharge * 1000));
            }

            if (unit.Kind == Kind.SignalSpire)
                Mix((long)MathF.Round(unit.SignalCharge * 1000));
            if(Rules.Veterancy)Mix((long)MathF.Round(unit.Experience*10));
            if(Rules.ProductionHold)Mix(unit.ProductionHeld?1:0);
            if(Rules.BattleUsability)
            {Mix(unit.Guarding?1:0);Mix((long)MathF.Round(unit.GuardOrigin.X*1000));Mix((long)MathF.Round(unit.GuardOrigin.Y*1000));}
            if(Rules.LocalCounterattack)
            {
                Mix((long)MathF.Round(unit.AlertUntil*1000));Mix((long)MathF.Round(unit.AlertOrigin.X*1000));
                Mix((long)MathF.Round(unit.AlertOrigin.Y*1000));Mix(unit.AlertReturning?1:0);
            }
            Mix(unit.Id);
            Mix((int)unit.Kind);
            Mix(unit.Team);
            Mix(unit.Alive ? 1 : 0);
            Mix(unit.Building ? 1 : 0);
            Mix((long)MathF.Round(unit.Position.X * 1000));
            Mix((long)MathF.Round(unit.Position.Y * 1000));
            Mix((long)MathF.Round(unit.Goal.X * 1000));
            Mix((long)MathF.Round(unit.Goal.Y * 1000));
            if(Rules.SurfaceRecovery&&unit.FormationAnchor is {} anchor)
            { Mix(0x61726561);Mix((long)MathF.Round(anchor.X*1000));Mix((long)MathF.Round(anchor.Y*1000));Mix((long)MathF.Round(unit.FormationWait*1000)); }
            Mix((long)MathF.Round(unit.Hp * 100));
            Mix((long)MathF.Round(unit.Construction * 100));
            Mix((long)MathF.Round(unit.Cooldown * 100));
            Mix((long)MathF.Round(unit.Deployed * 100));
            Mix((long)MathF.Round(unit.DisabledUntil * 100));
            Mix(unit.Cargo);
            Mix(unit.Target);
            MixText(unit.Action);
            Mix(unit.Path.Count);
            if (unit.Path.Count > 0)
            {
                Mix((long)MathF.Round(unit.Path[0].X * 1000));
                Mix((long)MathF.Round(unit.Path[0].Y * 1000));
            }

            Mix(unit.Queue.Count);
            Mix(unit.Orders.Count);
            if (unit.Orders.Count > 0)
                MixText(unit.Orders[0].Action);
        }

        foreach (var shell in Shells)
        {
            if (shell.SourceUnitId >= 0)
            {
                MixText("pulse-source");
                Mix(shell.SourceUnitId);
            }

            if (shell.SourceFaction.HasValue)
            {
                MixText("shell-faction");
                Mix((int)shell.SourceFaction.Value);
            }

            Mix(shell.Team);
            Mix((long)MathF.Round(shell.Impact * 1000));
            Mix((long)MathF.Round(shell.To.X * 1000));
            Mix((long)MathF.Round(shell.To.Y * 1000));
        }

        foreach (var field in Supports.Where(v => v.Faction == Faction.Resonance))
        {
            Mix(field.Team);
            Mix(field.Caster);
            Mix(field.Superweapon ? 1 : 0);
            Mix((long)MathF.Round(field.Activates * 1000));
            Mix((long)MathF.Round(field.Target.X * 1000));
            Mix((long)MathF.Round(field.Target.Y * 1000));
        }

        MixOfficeState(MixText);
        return hash;
    }

    public bool Order(Unit u, string action, int target, Vector2 goal, string reason, bool manual = false, bool queue = false, bool record = true, Vector2? formationAnchor = null)
    {
        if(formationAnchor is {} area && (!area.IsFinite()||area.X<0||area.Y<0||area.X>=Width||area.Y>=Height))return false;
        // A ground attack is refused outright for a unit without a siege weapon, so neither a live order nor a
        // replayed one can leave a tank parked in an action it cannot perform.
        if(action=="attack-ground"&&!CanAttackGround(u,goal))return false;
        // A patrol is a self-renewing queued attack-move; Patrol.cs owns its validation and recording.
        if(action==PatrolAction)return PatrolOrder(u,goal,reason,manual,queue,record);
        if(Rules.LocalCounterattack&&(!queue||u.Orders.Count<MaxQueuedOrders))
        {
            if(queue&&u.Source=="Alert"){u.CurrentAction=UnitAction.Hold;u.Path.Clear();u.Source="Pending";}
            ClearLocalAlert(u);
            if(Rules.BattleUsability){u.Guarding=false;u.GuardOrigin=Vector2.Zero;}
        }
        if(!queue){ResetOfficePrism(u);officeEntries.Remove(u.Id);officeAttacks.Remove(u.Id);bridgeAttacks.Remove(u.Id);}
        // A player order always replaces the plan, so a plain right-click drops anything still queued.
        // Shift-queued orders are appended instead and start when the current player order finishes.
        if (manual && !queue)
            u.Orders.Clear();
        if (queue)
        {
            if (u.Orders.Count >= MaxQueuedOrders)
                return false;
            RecordReplay(u, action, target, goal, reason, true);
            u.Orders.Add(new QueuedOrder(action, target, goal));
            if (manual)
            {
                u.LockUntil = float.PositiveInfinity;
                u.ServiceBay = -1;
            }

            // Nothing is running, so the first queued order becomes the current one immediately.
            if (u.Path.Count == 0 && u.CurrentAction == UnitAction.Hold)
                StartQueuedOrder(u);
            return true;
        }

        if(!queue){u.FormationAnchor=Rules.SurfaceRecovery&&manual&&action=="move"?formationAnchor:null;u.FormationWait=0;}
        if (manual&&record)
            RecordReplay(u, action, target, goal, reason, false);
        u.ResumeGroundAdvance = false;
        // A new order restarts the recovery clock: the wait belongs to one fall-back, not to the unit.
        if (action != "retreat")
            u.RetreatUntil = 0;
        u.Revision++;
        u.Action = action;
        u.Target = target;
        u.Reason = reason;
        u.Source = manual ? "Player" : "Ollama";
        Destination(u, goal);
        if (action == "hold")
        {
            u.Goal = u.Position;
            u.Path.Clear();
        }

        if (manual)
        {
            u.LockUntil = float.PositiveInfinity;
            u.ServiceBay = -1;
        }

        return true;
    }

    // Pop the next queued order and run it as a player order. Returns false when nothing was queued.
    private bool StartQueuedOrder(Unit u)
    {
        if (u.Orders.Count == 0)
            return false;
        var next = u.Orders[0];
        u.FormationAnchor=null;u.FormationWait=0;
        u.Orders.RemoveAt(0);
        u.Revision++;
        bool patrolLeg = next.Action == PatrolAction;
        u.Action = patrolLeg ? StartPatrolLeg(u) : next.Action;
        u.Target = next.Target;
        u.Reason = patrolLeg ? "Patrolling" : "Queued player order";
        u.Source = "Player";
        u.ResumeGroundAdvance = false;
        u.LockUntil = float.PositiveInfinity;
        u.ServiceBay = -1;
        Destination(u, next.Goal);
        if (next.Action == "hold")
        {
            u.Goal = u.Position;
            u.Path.Clear();
        }

        return true;
    }

    public bool Apply(int id, int revision, string action, int target, string reason, bool tactical) => Apply(id, revision, action, target, reason, tactical, out _);
    /// <summary>应用模型动作前重查版本、玩家锁定和紧急撤退；失败通过 rejection 返回原因，不覆盖更新的控制意图。</summary>
    public bool Apply(int id, int revision, string action, int target, string reason, bool tactical, out string rejection)
    {
        rejection = "Unit unavailable";
        var u = Get(id);
        if (u == null || u.Building)
            return false;
        rejection = "Order revision changed";
        if (u.Revision != revision)
            return false;
        rejection = "Player control active";
        if (Time < u.LockUntil)
            return false;
        rejection = "Emergency retreat in progress";
        if (RuleRetreatInProgress(u))
            return false;
        rejection = "Action requires target -1";
        if (action is "hold" or "advance" or "retreat" && target != -1)
            return false;
        rejection = "Action violates unit or target rules";
        var t = Get(target);
        Vector2 goal = u.Position;
        switch (action)
        {
            case "attack":
                rejection = "Attack target unavailable";
                if (t == null)
                    return false;
                rejection = "Attack target friendly";
                if (!AreHostile(t.Team, u.Team))
                    return false;
                rejection = "Attack target out of sight";
                if (!CanSee(u.Team, t))
                    return false;
                rejection = "Unit cannot attack";
                if (!u.Armed)
                    return false;
                rejection = "Weapon cannot target this layer";
                if (!Combat.CanTarget(u, t))
                    return false;
                rejection = "Opening attack constraint";
                if (Time < 150 && t.Position.DistanceTo(u.Position) > 4)
                    return false;
                goal = t.Position;
                break;
            case "repair":
                if (u.Kind != Kind.Medic || t == null || t.Team != u.Team || t.Id == u.Id || t.Airborne)
                    return false;
                goal = t.Position;
                break;
            case "harvest":
                var ore = Ores.FirstOrDefault(o => o.Id == target && o.Amount > 0);
                if (u.Kind != Kind.Harvester || ore == null || !InHarvestArea(u, ore.Position) || !IsExplored(u.Team, ore.Position) || KnownOreAmount(u.Team, ore) == 0)
                    return false;
                rejection = "No route to ore deposit";
                if (!CanReachOre(u, ore))
                    return false;
                goal = ore.Position;
                break;
            case "advance":
                if (!u.Armed || Time < 150)
                    return false;
                goal = EnemyBase(u.Team).Position;
                break;
            // Fall back behind the core, away from the enemy. The old team==0 offset sent owner 0
            // toward its own attacker while owner 1 retreated correctly.
            case "retreat":
                if (!tactical || u.AiLevel == 0)
                    return false;
                goal = Base(u.Team).Position - HomeForward(u.Team) * 2;
                break;
            case "capture":
                if (u.Kind is not (Kind.Infantry or Kind.Rocket) || target != 20000)
                    return false;
                goal = RelayPosition;
                break;
            case "scout":
                if (u.Kind != Kind.Wisp || !TryScoutSite(target, out goal))
                    return false;
                break;
            case "hold":
                break;
            default:
                return false;
        }

        rejection = "";
        RecordReplay(u, action, target, goal, reason, false, true);
        Order(u, action, target, goal, reason.Length > 70 ? reason[..70] : reason);
        u.Decisions++;
        u.LastDecisionAt = Time;
        ConfirmAiReview(u, revision);
        Applied++;
        return true;
    }

    /// <summary>推进一个模拟步；先更新世界系统，再遍历单位，最后统一结算直射伤害。阶段顺序影响回放哈希，不可随意交换。</summary>
    public void Tick(float dt)
    {
        trafficMovers.Clear();
        if (Finished)
            return;
        // The structure-cell snapshot is shared only for the duration of one tick (StructureFootprints.cs).
        BeginTickStructureCells();
        try { TickBody(dt); }
        finally { EndTickStructureCells(); }
    }

    private void TickBody(float dt)
    {
#if DIAGNOSTICS
        long phaseStarted=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        TickWorldSystems(dt);
#if DIAGNOSTICS
        MeasureStepPhase("worldSystems",ref phaseStarted);
#endif
        // Every unit in this pass sees the same starting health: the volley it fires is resolved
        // after the loop, in ResolvePendingDirectDamage, so turn order cannot decide a fight.
        TickLocalCounterattacks();
        pendingDirectDamage.Clear();pendingOfficeDamage.Clear();
        if (VehicleFootprints)
            RebuildCrowdBuckets();
        RebuildWeaponTargetBuckets();
        // Snapshot of this tick's live units in a reused buffer (the array it replaces was allocated every
        // tick): a unit that boards a transport mid-pass is still visited, one dropped mid-pass is not.
        tickUnits.Clear();
        foreach (var u in Units) if (u.Alive) tickUnits.Add(u);
        foreach (var u in tickUnits)
        {
            var previousBucket=WeaponTargetBucket(u.Position);
            TickUnit(u, dt);
            if (Rules.Veterancy) EliteRepair(u, dt);
            UpdateWeaponTargetBucket(u,previousBucket);
        }
#if DIAGNOSTICS
        MeasureStepPhase("units",ref phaseStarted);
        VerifyStructureCells("units");
#endif
        TickGarrisonWeapons(dt);
        ResolvePendingDirectDamage();
        ResolveOfficeDamage();
#if DIAGNOSTICS
        MeasureStepPhase("volleyResolution",ref phaseStarted);
        VerifyStructureCells("volleyResolution");
#endif
        ResolveCrowding(dt);
        if (Rules.InfantryCrush)
            ResolveCrush();
#if DIAGNOSTICS
        MeasureStepPhase("crowding",ref phaseStarted);
#endif
        if(OfficeGarrisonsEnabled){TickOfficeEntries();ResolveOfficeEliminations();}
#if DIAGNOSTICS
        MeasureStepPhase("officeEntries",ref phaseStarted);
#endif
        if (Participants != null)
        {
            ResolveParticipantEliminations();
            return;
        }

        if (!Base(0).Alive || !Base(1).Alive)
        {
            Finished = true;
            Winner = Base(0).Alive ? 0 : Base(1).Alive ? 1 : 2;
            EndReason = GameText.T("Command core destroyed");
        }
    }

    /// <summary>按既定顺序推进经济、技能、视野和导演状态；使用模拟步长而非墙钟时间。</summary>
    private void TickWorldSystems(float dt)
    {
        Time += dt;
        TickSignalCharge(dt);
        TickStormCharge(dt);
        TickStorms();
        TickNukeCharge(dt);
        TickRadiation(dt);
        if (StationaryArmorEnabled)
            foreach (var tank in Units)
            {
                if (!(tank.Alive && tank.Kind == Kind.Tank && tank.Faction == Faction.Bastion)) continue;
                bool still = ActualStationaryArmor ? tank.Position.DistanceSquaredTo(tank.BracePosition) < .00000001f : tank.Path.Count == 0 && !PathPending(tank);
                tank.BraceTimer = still ? MathF.Min(1.5f, tank.BraceTimer + dt) : 0;
                if (ActualStationaryArmor)
                    tank.BracePosition = tank.Position;
            }

        BattleScars.RemoveAll(e => Time - e.At >= 90);
        TickChronoFieldCharges(dt);
        TickChronoShifts();
        TickFields();
        DrainRepaths();
        if (Time >= visionAt)
            RefreshVision();
        Shots.RemoveAll(s => Time - s.At > .24f);
        Destructions.RemoveAll(e => Time - e.At > DestructionDuration);
        for (int owner = 0; owner < Teams.Length; owner++)
            RememberMissileThreat(owner);
        TickMissileDefense();
        ResolveShells();
        TickSupport();
        TickRelay(dt);
        TickTechSites();
        TickCrates();
        TickWallBreach();
        TickBridges();
        TickMission();
        TickOvertime(dt);
#if DIAGNOSTICS
        // Separate infrequent economy/director spikes from the enclosing worldSystems total.
        long economicPhaseStarted=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        EconomyTick(dt);
        TickDroneService(dt);
#if DIAGNOSTICS
        MeasureStepPhase("worldEconomy",ref economicPhaseStarted);
#endif
        ComputerTick();
#if DIAGNOSTICS
        MeasureStepPhase("computerDirector",ref economicPhaseStarted);
#endif
    }

    /// <summary>处理单个单位的生命周期与行为；直射伤害先入队，避免单位遍历顺序产生先手优势。</summary>
    private void TickUnit(Unit u, float dt)
    {
        if (!u.Ready)
            return;
        u.Cooldown -= dt * WeaponRecoveryRate(u);
        if(TickOfficeAttack(u,dt))return;
        if(TickBridgeAttack(u,dt))return;
        if (u.Kind == Kind.PhotonArray)
        {
            TickPhotonArray(u, dt);
            return;
        }

        if (u.Building && u.DisabledUntil > Time)
            return;
        // Production rallies retain their move mission after arrival. A stopped
        // battery must still deploy; actual movement/crowding resets it below.
        if (u.Kind is Kind.Artillery or Kind.Atlas)
            u.Deployed = u.Path.Count > 0 && u.CurrentAction is UnitAction.Move or UnitAction.Retreat ? 0 : u.Deployed + dt;
        if (u.Kind == Kind.Harvester && u.CurrentAction == UnitAction.Harvest)
            Harvest(u, dt);
        if (TickGroundAttack(u, dt))
            return;
        var target = Get(u.Target);
        if (u.CurrentAction == UnitAction.Repair && target != null && target.Team == u.Team && u.Kind == Kind.Medic && !target.Airborne && u.Position.DistanceTo(target.Position) <= u.Range && ClearShot(u.Position, target.Position))
        {
            if (TryEngineeringReset(u, target))
                return;
            if (u.Cooldown <= 0 && target.Hp < target.MaxHp && !OvertimeBlocksRepair(target) && Teams[u.Team].Credits >= 3)
            {
                target.Hp = MathF.Min(target.MaxHp, target.Hp + u.Variant.RepairAmount);
                Teams[u.Team].Credits -= 3;
                u.LastVisualRepairAt = Time;
                RepairResonanceNeighbors(u, target);
                u.Cooldown = .7f;
                Shots.Add(new(u.Position, target.Position, true, Time));
            }

            FollowRepairTarget(u, target, dt);
            return;
        }

        if (u.Armed && !servicedUnits.Contains(u.Id))
        {
            var airFocus = NearbyAirFocusTarget(u);
            if (airFocus != null && u.Position.DistanceTo(airFocus.Position) > u.Range)
            {
                var next = u.Position.MoveToward(airFocus.Position, u.Speed * dt);
                if (InAirBounds(next))
                {
                    u.Facing = (airFocus.Position - u.Position).Normalized();
                    u.Position = next;
                    trafficMovers.Add(u.Id);
                    return;
                }
            }

            // Revision 30: a player's explicit attack order is focused on its target. While that target cannot be
            // shot from here the unit keeps closing in (TickUnitMovement) and only fires at other enemies in
            // passing; before, it stopped at the first enemy in range and never chased the one it was given.
            // The same order may name an own or allied unit (Ctrl/Cmd force fire), which is hostile to no one.
            bool focused = FocusedPlayerAttack(u, target);
            var enemy = airFocus ?? (target != null && (focused || AreHostile(target.Team, u.Team)) && Combat.CanTarget(u, target) && CanSee(u.Team, target) && ClearWeaponLine(u, target) && u.Position.DistanceTo(target.Position) >= u.MinRange ? target : null);
            if (enemy == null || u.Position.DistanceTo(enemy.Position) > u.Range)
            {
                enemy = FindWeaponTarget(u);
            }
            bool chasing = focused && enemy != target;

            if (u.Kind == Kind.PrismTank && (enemy == null || u.Position.DistanceTo(enemy.Position) > u.Range) &&
                !(OfficePrismEnabled&&u.PrismTarget < -1&&enemy==null))
            {
                u.PhotonCharge = 0;
                u.PrismTarget = -1;
            }

            if (enemy != null && u.Position.DistanceTo(enemy.Position) <= u.Range)
            {
                // Revision 31: a turreted hull keeps its heading and lets the turret aim (presentation);
                // everything else still turns to face what it shoots.
                if (!(Rules.VehicleTurning && Content.HasTurret(u.Kind)))
                    u.Facing = (enemy.Position - u.Position).Normalized();
                float deploy = u.Kind == Kind.Atlas ? 2 : u.Kind == Kind.Artillery ? 1.25f : 0;
                bool prismReady = true;
                if (u.Kind == Kind.PrismTank)
                {
                    if (u.PrismTarget != enemy.Id || u.Cooldown > 0 || u.CurrentAction is UnitAction.Move or UnitAction.Retreat)
                        u.PhotonCharge = 0;
                    u.PrismTarget = enemy.Id;
                    if (u.Cooldown <= 0 && u.CurrentAction is not (UnitAction.Move or UnitAction.Retreat))
                        u.PhotonCharge = Math.Min(.85f, u.PhotonCharge + dt);
                    prismReady = u.PhotonCharge >= .85f;
                }

                if (u.Cooldown <= 0 && u.Deployed >= deploy && prismReady)
                {
                    u.LastVisualShotAt = Time;
                    if (u.Kind == Kind.PrismTank)
                        FirePrismTank(u, enemy);
                    else if (u.Kind == Kind.Atlas || u.Kind == Kind.Artillery && !(Rules.PrecisionSiege && u.Faction == Faction.Veil))
                        Shells.Add(new(u.Team, u.Position, enemy.Position, Time, Time + (u.Kind == Kind.Atlas ? 3 : 1.2f), u.Kind == Kind.Atlas, SourceFaction: Rules.FactionShells ? u.Faction : null, SourceUnitId: Rules.ArtilleryPulse && u.Kind == Kind.Artillery && u.Faction == Faction.Resonance ? u.Id : -1));
                    else
                    {
                        float directDamage = DirectFireDamage(u, enemy), focusBonus = directDamage - Combat.Damage(u, enemy);
                        if (u.Kind == Kind.Hornet)
                        {
                            RaiderShots[u.Team] = RaiderShots.GetValueOrDefault(u.Team) + 1;
                            if (focusBonus > 0)
                            {
                                RaiderFocusShots[u.Team] = RaiderFocusShots.GetValueOrDefault(u.Team) + 1;
                                RaiderFocusRawBonus[u.Team] = RaiderFocusRawBonus.GetValueOrDefault(u.Team) + focusBonus;
                            }
                        }

                        if (focusBonus > 0)
                        {
                            SignalFocusShots[u.Team] = SignalFocusShots.GetValueOrDefault(u.Team) + 1;
                            SignalFocusRawBonus[u.Team] = SignalFocusRawBonus.GetValueOrDefault(u.Team) + focusBonus;
                        }

                        QueueDirectDamage(enemy, directDamage, u.Team, source: u);
                        QueueFragmentation(u, enemy);
                        Shots.Add(new(u.Position, enemy.Position, false, Time, u.Airborne, enemy.Airborne, SourceKind: u.Kind, SourceFaction: u.Faction));
                    }

                    u.Cooldown = Combat.Reload(u) / (u.Building ? Efficiency(u.Team) : 1);
                    if (u.Kind == Kind.Skyhammer && !(Rules.LocalCounterattack&&u.Source=="Alert"))
                    {
                        var heading = (enemy.Position - u.Position);
                        u.PassHeading = heading.LengthSquared() > .01f ? heading.Normalized() : u.Facing;
                        u.PassUntil = Time + 1.6f;
                        u.Reason = "Bomb released / breaking away";
                    }
                }

                // A strike fighter on its pass keeps flying even while a target is in range: that is the
                // difference between a pass and a hover.
                TrySkirmishStep(u, enemy, dt);
                TryOrbitFireStep(u, enemy, dt);
                if (u.CurrentAction != UnitAction.Move && u.CurrentAction != UnitAction.Retreat && !(u.Kind == Kind.Skyhammer && u.PassUntil > Time) && !chasing)
                    return;
            }
        }

        if(AutoAttackOffice(u,dt))return;
        TickUnitMovement(u, target, dt);
    }

    // Game-thread, unit-phase-only broad phase. World systems (including transport,
    // chrono shifts and production) finish before rebuilding. TickUnit moves only
    // its own unit; update that member immediately so later guns see its live position.
    // Damage resolution, crowding and office transfers happen afterward; the next
    // phase rebuilds from Units and never reuses stale membership across ticks.
    private const float WeaponTargetBucketSize=8;
    private readonly Dictionary<Vector2I,List<Unit>> weaponTargetBuckets=new();
    private readonly Stack<List<Unit>> weaponTargetBucketPool=new();
    private static Vector2I WeaponTargetBucket(Vector2 position)=>new(
        (int)MathF.Floor(position.X/WeaponTargetBucketSize),(int)MathF.Floor(position.Y/WeaponTargetBucketSize));
    private List<Unit> WeaponTargetBucketMembers(Vector2I key)
    {
        if(weaponTargetBuckets.TryGetValue(key,out var members))return members;
        members=weaponTargetBucketPool.Count>0?weaponTargetBucketPool.Pop():new List<Unit>();
        weaponTargetBuckets.Add(key,members);return members;
    }
    private void RebuildWeaponTargetBuckets()
    {
        foreach(var members in weaponTargetBuckets.Values){members.Clear();weaponTargetBucketPool.Push(members);}
        weaponTargetBuckets.Clear();
        foreach(var unit in Units)if(unit.Alive)WeaponTargetBucketMembers(WeaponTargetBucket(unit.Position)).Add(unit);
    }
    private void UpdateWeaponTargetBucket(Unit unit,Vector2I previous)
    {
        var current=WeaponTargetBucket(unit.Position);
        if(current==previous)return;
        weaponTargetBuckets[previous].Remove(unit);
        WeaponTargetBucketMembers(current).Add(unit);
    }
#if DIAGNOSTICS
    // Reference scan for paired correctness/CPU audits only; absent from production.
    internal bool LinearWeaponTargetsForAudit;
#endif

    /// <summary>按射程邻域选敌；保留火炮建筑优先、距离及 ID 的确定性排序，最终仍核对实时可见性和射线。</summary>
    private Unit? FindWeaponTarget(Unit u)
    {
#if DIAGNOSTICS
        long phaseStarted=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        // Single pass with the cheapest tests first. This replaces a per-unit
        // Where/OrderBy/ThenBy query that allocated and sorted for every armed unit
        // on every tick, and it hoists the Range/MinRange switch expressions out of
        // the candidate loop. Selection is unchanged: artillery still prefers
        // buildings, then the nearest target, then the lowest id.
        bool artillery = u.Kind == Kind.Artillery;
        var weapon=u.Variant;
        float rangeSquared = weapon.Range * weapon.Range, minRangeSquared = weapon.MinRange * weapon.MinRange;
        var targetLayers=weapon.Economy.Targets;var position=u.Position;int team=u.Team;
        Unit? best = null;
        float bestDistanceSquared = 0;
        bool bestPreferred = false;
        void Consider(Unit candidate)
        {
            // Walls are only shot on an explicit order or by a breach (WallBreach), never picked up in passing.
            if (!candidate.Alive || candidate.Kind == Kind.Wall || !AreHostile(candidate.Team, team))
                return;
            // Reject range and rank before querying variants, visibility or terrain.
            // The immutable weapon profile is constant during this game-thread scan.
            float distanceSquared = candidate.Position.DistanceSquaredTo(position);
            if (distanceSquared > rangeSquared || distanceSquared < minRangeSquared)
                return;
            bool preferred = artillery && candidate.Building;
            // A lower-ranked candidate cannot replace a confirmed clear target.
            // Test the same priority/distance/id ordering before the pure raycast.
            if (best == null || preferred && !bestPreferred || preferred == bestPreferred && (distanceSquared < bestDistanceSquared || distanceSquared == bestDistanceSquared && candidate.Id < best.Id))
            {
                if (!Combat.Supports(targetLayers,candidate.Layer) || !CanSee(team,candidate) || !ClearWeaponLine(u, candidate))
                    return;
                best = candidate;
                bestDistanceSquared = distanceSquared;
                bestPreferred = preferred;
            }
        }
#if DIAGNOSTICS
        if(LinearWeaponTargetsForAudit)
        {
            foreach(var candidate in Units)Consider(candidate);
        }
        else
#endif
        {
            var low=WeaponTargetBucket(position-Vector2.One*weapon.Range);
            var high=WeaponTargetBucket(position+Vector2.One*weapon.Range);
            for(int y=low.Y;y<=high.Y;y++)for(int x=low.X;x<=high.X;x++)
                if(weaponTargetBuckets.TryGetValue(new(x,y),out var members))
                    foreach(var candidate in members)Consider(candidate);
        }

#if DIAGNOSTICS
        MeasureStepPhase("weaponTargetSubset",ref phaseStarted);
#endif
        return best;
    }

    // Loop forms of three Units.Any lambdas in TickUnitMovement, same predicates and short-circuit. Each lambda
    // captured the unit, so C# allocated that capture on entry to TickUnitMovement for every unit every tick.
    private bool TouchingFriendlyHull(Unit u)
    {
        foreach(var other in Units)
            if(other != u && other.Ready && !other.Building && other.Team == u.Team && SolidVehicle(other) &&
                other.Position.DistanceTo(u.Position) < BodyRadius(u) + BodyRadius(other) + .25f)return true;
        return false;
    }
    private bool TouchingSettledFormationMate(Unit u)
    {
        foreach(var other in Units)
            if(other!=u&&other.Ready&&other.Team==u.Team&&
                other.FormationAnchor==u.FormationAnchor&&other.CurrentAction==UnitAction.Hold&&other.Path.Count==0&&!PathPending(other)&&
                SolidVehicle(other)&&other.Position.DistanceTo(u.Position)<BodyRadius(u)+BodyRadius(other)+.15f)return true;
        return false;
    }
    private bool ParkedFriendBesideGoal(Unit u)
    {
        bool exact=Rules.GroundTraffic&&u.Source=="Player"&&!u.FormationAnchor.HasValue;
        foreach(var other in Units)
            if(other != u && other.Ready && !other.Building && other.Team == u.Team && other.Path.Count == 0 &&
            other.Position.DistanceTo(u.Goal) < (exact?.75f:Rules.SurfaceRecovery?BodyRadius(u)+BodyRadius(other)+.15f:1.5f) &&
            (!Rules.SurfaceRecovery||other.Position.DistanceTo(u.Position)<BodyRadius(u)+BodyRadius(other)+.25f))return true;
        return false;
    }
    /// <summary>在当前命令与目标约束下推进移动；与寻路预算和局部避让共同工作。</summary>
    private void TickUnitMovement(Unit u, Unit? target, float dt)
    {
        if (u.Kind == Kind.Skyhammer && u.PassUntil > Time && !(Rules.LocalCounterattack&&u.Source=="Alert"))
        {
            var exit = u.Position + u.PassHeading * 7f;
            exit = new(Math.Clamp(exit.X, 0.5f, Width - .5f), Math.Clamp(exit.Y, 0.5f, Height - .5f));
            u.Path.Clear();
            u.Path.Add(exit);
            u.RepathAt = Time + .5f;
        }
        else if (u.Kind == Kind.Skyhammer && u.PassUntil > 0)
        {
            // The bombing pass is temporary steering, not a replacement mission.
            u.PassUntil = 0;
            u.Path.Clear();
            u.RepathAt = Time;
            if (u.CurrentAction is UnitAction.Move or UnitAction.Advance or UnitAction.Retreat)
                RequestPath(u);
        }

        // A completed rally is idle, not a permanent move order. In particular prism
        // tanks must be allowed to charge once parked; manual movement stays untouched.
        if (Rules.ProductionSpacing && u.Source == "Rally" && u.CurrentAction == UnitAction.Move &&
            u.Path.Count == 0 && !PathPending(u) && u.Position.DistanceTo(u.Goal) <= .6f)
        {
            u.CurrentAction = UnitAction.Hold;
            u.Source = "Pending";
            u.Reason = "Rally complete: awaiting orders";
            u.Revision++;
        }
        if (u.Building || u.CurrentAction == UnitAction.Hold)
            return;
        // Revision 24: a chase follows a target that has slipped well away from the chase goal at once instead of
        // driving on to where it stood for the rest of the 1.2-second refresh; in range, nothing needs replanning.
        if (target != null && (u.CurrentAction == UnitAction.Repair || (u.CurrentAction == UnitAction.Attack && Combat.CanTarget(u, target) && CanSee(u.Team, target))) &&
            (Time >= u.RepathAt || Rules.ResponsiveMovement && !PathPending(u) && target.Position.DistanceSquaredTo(u.Goal) > 2.25f && u.Position.DistanceSquaredTo(target.Position) > u.Range * u.Range))
            Destination(u, target.Position);
        // Revision 24: a player move that ends pressed against a friendly hull within about a tile of its slot has
        // arrived. Recovery also accepts one hull diameter when touching another
        // hull: dense arrivals can mutually block before either becomes idle.
        // Formation neighbours park two tiles apart, so without this the last units nudge each other
        // around their slots indefinitely and never report the order complete.
        if (Rules.ResponsiveMovement && VehicleFootprints && SolidVehicle(u) && u.Source == "Player" && u.CurrentAction == UnitAction.Move &&
            u.Orders.Count == 0 && (u.Path.Count > 0 || PathPending(u)) && u.Position.DistanceTo(u.Goal) < (Rules.SurfaceRecovery?BodyRadius(u)*2:1.1f) &&
            (!Rules.SurfaceRecovery||PathStepClear(u.Position,u.Goal,u.Seaborne)) &&
            (!Rules.GroundTraffic||u.FormationAnchor.HasValue||ParkedFriendBesideGoal(u)) &&
            TouchingFriendlyHull(u))
        {
            u.Goal = u.Position;
            u.Path.Clear();
            pendingRepathGoals.Remove(u.Id);
            retainedRouteRefresh.Remove(u.Id);
        }
        // A group order targets an area, while its individual slots remain useful
        // until the area fills. A hull blocked beside a settled member of that
        // same order for 1.2 seconds may finish close to the player's actual click, rather than
        // circle through the parked group to insist on its exact slot. The anchor
        // travels through commands, snapshots and replay; old inputs carry null.
        if(Rules.SurfaceRecovery&&u.FormationAnchor is {} areaGoal&&u.Source=="Player"&&SolidVehicle(u)&&
            !u.Airborne&&!u.Seaborne&&u.CurrentAction==UnitAction.Move&&u.Orders.Count==0&&
            (u.Path.Count>0||PathPending(u))&&u.Position.DistanceSquaredTo(areaGoal)<=9&&
            PathStepClear(u.Position,areaGoal)&&TouchingSettledFormationMate(u))
        {
            u.FormationWait+=dt;
            if(u.FormationWait>=1.2f){u.Goal=u.Position;u.Path.Clear();pendingRepathGoals.Remove(u.Id);retainedRouteRefresh.Remove(u.Id);}
        }
        else u.FormationWait=0;
        // A movement order with no path is either still waiting for its turn or has lost its route,
        // for example across a save and restore. Both cases re-request rather than completing.
        // Only a unit that is genuinely away from its goal re-requests: a unit that has effectively
        // arrived must stay settled, otherwise it would oscillate between "arrived" and "moving" and
        // the rules that watch for a settled group would never see one.
        if (u.Path.Count == 0 && !PathPending(u) && Time >= u.RepathAt && u.Position.DistanceTo(u.Goal) > .6f && u.CurrentAction is UnitAction.Move or UnitAction.Advance or UnitAction.Retreat or UnitAction.Capture)
            RequestPath(u);
        if ((!Rules.GroundTraffic || u.Seaborne) && BodyAwareRoute(u) && SolidVehicle(u) &&
            u.Path.Count > 0 && Time >= u.RepathAt && !PathPending(u))
            RequestPath(u, refresh: true);
        // A vehicle with nowhere to go has stopped: the next drive starts from a standstill.
        if (u.Path.Count == 0 && TurnsLikeVehicle(u))
            u.Throttle = 0;
        if (u.Path.Count > 0)
        {
            if (!(CanMoveTo(u, u.Path[0])))
            {
                RequestPath(u);
                return;
            }

            var delta = u.Path[0] - u.Position;
            float stepLength = u.Speed * dt;
            // Revision 31: ground speed is the same in every direction, so the scaling below is history only.
            if (EightWayRoutes && !Rules.EuclideanSpeed)
            {
                // A straight segment crosses less ground than the staircase the four-way search would have
                // walked between the same two points, and a unit that simply follows the shorter line would
                // arrive sooner than it used to. Scaling the step by the segment's Euclidean-over-Manhattan
                // ratio keeps the travel time of every segment equal to the grid route it replaced - an axis
                // leg is unchanged, a 45-degree leg is walked at 1/sqrt(2) - so the smoother route is not a
                // free speed increase. Airborne movement is straight-line already and is not scaled.
                float manhattan = Math.Abs(delta.X) + Math.Abs(delta.Y);
                if (manhattan > .0001f)
                    stepLength *= delta.Length() / manhattan;
            }

            // Revision 31: a ground vehicle swings its hull toward the next waypoint at its rate of turn. A sharp
            // turn is made on the spot before it drives off; a gentle one is steered through. Speed then runs up
            // over a short ramp from a standstill, so a column reads as weight rather than as sliding sprites.
            bool vehicle = TurnsLikeVehicle(u);
            if (vehicle)
            {
                if (TurnHull(u, delta, dt))
                    return;
                u.Throttle = MathF.Min(1, u.Throttle + dt / ThrottleRampSeconds);
                stepLength *= u.Throttle;
            }
            var intended = u.Position + delta.LimitLength(stepLength);
            // Crowd separation can displace a unit beside a wall after route planning.
            // A legal endpoint does not imply that its approach from this new position
            // is still clear. Replan when the intended step hits static terrain, before
            // local vehicle steering can oscillate indefinitely against the same corner.
            // Traffic-only waits keep their route and do not consume search budget.
            if (!u.Airborne && !CanMoveTo(u, intended) && !PathPending(u) && Time >= u.RepathAt)
            {
                RequestPath(u);
                return;
            }
            var p = TrafficStep(u, intended, out bool following);
            if(Rules.LocalCounterattack&&u.Source=="Alert"&&u.AlertUntil>0&&
                p.DistanceTo(u.AlertOrigin)>Math.Max(CounterattackRadius,u.Position.DistanceTo(u.AlertOrigin)))
                p=u.Position;
            if (!following && BodyAwareRoute(u) && SolidVehicle(u) &&
                p.DistanceSquaredTo(u.Position) < .000001f && Time >= u.RepathAt && !PathPending(u))
            { RequestPath(u, refresh: true); return; }
            if (u.Kind == Kind.PrismTank && p.DistanceSquaredTo(u.Position) > .000001f)
                u.PhotonCharge = 0;
            if (CanMoveTo(u, p))
            {
                if (u.Kind is Kind.Artillery or Kind.Atlas && p.DistanceTo(u.Position) > .0001f)
                    u.Deployed = 0;
                if (p.DistanceSquaredTo(u.Position) > .00000001f)
                    trafficMovers.Add(u.Id);
                if (StationaryArmorEnabled && ActualStationaryArmor && p.DistanceSquaredTo(u.Position) > .00000001f)
                    u.BraceTimer = 0;
                u.Position = p;
            }

            if (delta.Length() > .01f && !vehicle)
                u.Facing = delta.Normalized();
            // Surface steering may pass an intermediate node within its cell,
            // instead of forcing opposing vehicles through the exact same point.
            // Final destinations and aircraft retain their precise arrival tolerance.
            float waypointTolerance = BodyAwareRoute(u) && SolidVehicle(u) ?
                Rules.SurfaceRecovery&&u.Path.Count>1?(Rules.GroundTraffic?.95f:.6f):.08f :
                u.Path.Count>1&&!u.Airborne?(Rules.GroundTraffic&&!u.Seaborne?.95f:
                VehicleFootprints?Math.Max(.42f,BodyRadius(u)*2.25f):.42f):.08f;
            if (u.Position.DistanceTo(u.Path[0]) < waypointTolerance && (!VehicleFootprints || u.Path.Count == 1 || PathStepClear(u.Position, u.Path[1], u.Seaborne)))
                u.Path.RemoveAt(0);
            // A building can appear on the following segment after this route was planned.
            // At the reached node, retaining it cannot improve clearance: delta is already zero.
            // Replan through the normal budget instead of waiting forever on this stale route.
            // Near a corner we still finish approaching the node before making this decision.
            else if (VehicleFootprints && u.Path.Count > 1 && u.Position.DistanceTo(u.Path[0]) < .08f && !PathPending(u) && Time >= u.RepathAt)
            {
                RequestPath(u);
                return;
            }
        }

        // Shared AI rally/recovery points are areas: settle beside a parked ally
        // instead of waiting forever for its occupied final waypoint. From revision 24 a player's vehicle
        // formation slot is treated the same way once a nudged neighbour has come to rest on it.
        // An office door is an exact transfer point, not an area rally. Settling beside a
        // parked ally would discard the door goal but leave an entry reservation forever.
        if (VehicleFootprints && (!OfficePreciseEntryEnabled || !officeEntries.ContainsKey(u.Id)) && !u.Airborne && (u.Source is "Rules" or "Rally" || Rules.ResponsiveMovement && u.Source == "Player" && SolidVehicle(u) && u.Orders.Count == 0) && u.CurrentAction is UnitAction.Move or UnitAction.Retreat && u.Path.Count > 0 && u.Position.DistanceTo(u.Goal) < 2.5f && (!Rules.SurfaceRecovery||PathStepClear(u.Position,u.Goal,u.Seaborne)) && ParkedFriendBesideGoal(u))
        {
            u.Goal = u.Position;
            u.Path.Clear();
        }

        // Revision 30: an attack-move with queued orders behind it hands over like a move does: at its destination, or
        // when its route has run out (an unreachable leg is skipped, as for a move), once nothing is left in weapon
        // range. A unit that is shooting never reaches this point (TickUnit returns after firing), so the scan only
        // runs for a unit that has stopped with its queue waiting.
        bool advanceDone = Rules.QueuedAdvance && u.CurrentAction == UnitAction.Advance && u.Orders.Count > 0 && u.Path.Count == 0 &&
            (!u.Armed || FindWeaponTarget(u) == null);
        if (float.IsPositiveInfinity(u.LockUntil) && !PathPending(u) && !(u.Kind == Kind.Skyhammer && u.PassUntil > Time) && ((u.CurrentAction == UnitAction.Move && u.Path.Count == 0 && (ReachedMovementDestination(u) || u.Orders.Count > 0)) || (u.CurrentAction == UnitAction.Attack && target == null) || advanceDone))
        {
            // Queued plans may skip an unreachable leg; the final movement intent waits
            // for a route instead of treating a temporarily empty path as arrival.
            if (!StartQueuedOrder(u))
            {
                u.LockUntil = 0;
                u.CurrentAction = UnitAction.Hold;
                u.Reason = "Player objective complete";
                u.Revision++;
            }
        }
    }
}
