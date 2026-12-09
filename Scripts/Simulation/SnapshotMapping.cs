// SnapshotMapping.cs — 在整个世界与存档之间映射地形、单位、经济和规划状态。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Snapshot、Restore。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// 本分文件负责：在整个世界与存档之间映射地形、单位、经济和规划状态；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    /// <summary>捕获独立的世界快照；新增可变状态时同时更新 Restore、哈希和隔离测试。</summary>
    public SavedGame Snapshot(string model = "qwen2.5:7b", bool tactical = true, float gap = 1)
    {
        var explored = new bool[Teams.Length * Width * Height];
        for (int t = 0; t < Teams.Length; t++)
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    explored[(t * Width + x) * Height + y] = Explored[t, x, y];
        return new()
        {
            DefensiveSuppressionBudget = DefensiveSuppressionBudget,
            ActualStationaryArmor = ActualStationaryArmor,
            StationaryArmorEnabled = StationaryArmorEnabled,
            PathBudget = repathBudget,
            PathRequests = pendingRepathOrder.Select(id => pendingRepathGoals.TryGetValue(id, out var goal) ? new SavedPathRequest(id, goal.X, goal.Y, retainedRouteRefresh.Contains(id)) : new SavedPathRequest(id, null, null, retainedRouteRefresh.Contains(id))).ToList(),
            EightWayRoutes = EightWayRoutes,
            ModernControls = ModernControls,
            SurfaceMovementRecovery = SurfaceMovementRecovery,
            SoftBodySpacing = SoftBodySpacing,
            ShapedFootprints = ShapedFootprints,
            WideVehicleSpacing = WideVehicleSpacing,
            CombinedArms = CombinedArms,
            TerritorialOpening = TerritorialOpening,
            OpponentStyle = Participants == null ? (int)OpponentStyle : 0,
            TechSites = TechSitesPlaced ? TechSites.Select(t => new SavedTechSite(t.Id, (int)t.Kind, t.Position.X, t.Position.Y, t.Owner)).ToList() : null,
            TechSitesPlaced = TechSitesPlaced,
            Crates = Rules.BonusCrates ? Crates.Select(c => new SavedCrate(c.Id, (int)c.Kind, c.Position.X, c.Position.Y)).ToList() : null,
            CratesSpawned = CratesSpawned,
            NextCrateTick = Rules.BonusCrates ? NextCrateTick : 0,
            Bridges = BridgesPlaced ? Bridges.Select(b => new SavedBridge(b.Id, b.Deck.SelectMany(c => new[] { c.X, c.Y }).ToArray(), b.EndA.X, b.EndA.Y, b.EndB.X, b.EndB.Y, b.MaxHp, b.Hp)).ToList() : null,
            BridgesPlaced = BridgesPlaced,
            Mission = Mission == null ? null : new SavedMission(Mission.Definition,
                Mission.States.ToDictionary(e => e.Key, e => (int)e.Value), Mission.Revealed.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
                Mission.Fired.OrderBy(id => id, StringComparer.Ordinal).ToArray(), Mission.Tags.ToDictionary(e => e.Key, e => e.Value.ToArray()), Mission.StartedAt),
            BridgeAttacks = bridgeAttacks.Count > 0 ? bridgeAttacks.OrderBy(e => e.Key).Select(e => new SavedBridgeAttack(e.Key, e.Value)).ToList() : null,
            AdaptiveParticipantLayout = AdaptiveParticipantLayout,
            FastProduction = FastProduction,
            ExpandingBuildArea = ExpandingBuildArea,
            WideConstructionArea = WideConstructionArea,
            VehicleFootprints = VehicleFootprints,
            PrismTechnology = PrismTechnology,
            ModelUsage = ModelUsage.Values.ToList(),
            ModelStrategies = ModelStrategies.Values.Where(p => p.Until > Time).ToList(),
            CustomMap = CaptureCustomMap(),
            Version = customMap != null ? 10 : OfficeGarrisonsEnabled ? 9 : AtlasLayoutRevision>=2 ? 8 : AdaptiveParticipantLayout ? 7 : Teams.Any(t => t.Faction == Faction.Resonance) || Units.Any(u => u.Kind == Kind.SignalSpire) ? 6 : Participants == null ? 4 : 5,
            ParticipantRulesRevision = Participants == null && !Teams.Any(t => t.Faction == Faction.Resonance) ? 0 : ParticipantRulesRevision,
            Participants = Participants?.Players.ToArray(),
            SharedAllianceVision = Participants?.SharedAllianceVision ?? false,
            Battlefield = Participants?.Battlefield ?? ParticipantMap.Convergence,
            ParticipantDirectorTimes = Participants == null ? null : directorTimes.ToArray(),
            OfficeGarrisonsEnabled=OfficeGarrisonsEnabled,
            OfficeRulesRevision=OfficeRulesRevision,
            OfficeVision=CaptureOfficeVision(),
            OfficeAttacks=officeAttacks.OrderBy(e=>e.Key).Select(e=>new OfficeEntry(e.Key,e.Value)).ToList(),
            Offices=offices.Select(o=>o.Capture(OfficeMemoryEnabled,OfficeEmpEnabled)).ToList(),
            OfficeEntries=officeEntries.OrderBy(e=>e.Key).Select(e=>new OfficeEntry(e.Key,e.Value)).ToList(),
            AtlasLayoutRevision = AtlasLayoutRevision,
            ExpandedMap = ExpandedMap,
            Difficulty = Difficulty,
            MapIndex = MapIndex,
            Model = model,
            Tactical = tactical,
            Gap = gap,
            Time = Time,
            DirectorAt = directorAt,
            NextPlayerDefenseAt = nextPlayerDefenseAt,
            NextBaseDefenseAt = nextBaseDefenseAt,
            Applied = Applied,
            ComputerEnabled = ComputerEnabled,
            Units = Units.Select(UnitSnapshot.Capture).ToList(),
            Ores = Ores.Select(o => new Ore(o.Id, o.Position) { Amount = o.Amount, Grade = o.Grade, FieldRadius = o.FieldRadius }).ToList(),
            Shells = Shells.ToList(),
            Supports = Supports.ToList(),
            Storms = Storms.ToList(),
            Radiation = Radiation.ToList(),
            ChronoShifts = ChronoShifts.ToList(),
            Fields = Fields.ToList(),
            Teams = Teams.Select(EconomySnapshot.Capture).ToArray(),
            Rocks = Rocks.Select(r => (Vector2)r).ToList(),
            Explored = explored,
            Memory = knownOre.Select(p => new OreMemory(p.Key.Team, p.Key.Ore, p.Value)).ToList(),
            RelayOwner = RelayOwner,
            RelayCapturing = RelayCapturing,
            RelayProgress = RelayProgress,
            RelayContested = RelayContested,
        };
    }

    /// <summary>从已校验存档重建世界并使旧请求版本失效；回放会单独恢复录制所需的版本语义。</summary>
    public static Simulation Restore(SavedGame s)
    {
        var sim = new Simulation(s.MapIndex, expandedMap: s.Version >= 3 && s.ExpandedMap, participants: s.Participants == null ? null : new MatchParticipants(s.Participants, s.SharedAllianceVision, s.Battlefield), adaptiveParticipantLayout: s.AdaptiveParticipantLayout,atlasLayoutRevision:s.AtlasLayoutRevision,officeGarrisons:s.OfficeGarrisonsEnabled,officeRulesRevision:s.OfficeRulesRevision,customMap:s.CustomMap)
        {
            DefensiveSuppressionBudget = s.DefensiveSuppressionBudget,
            ActualStationaryArmor = s.ActualStationaryArmor,
            StationaryArmorEnabled = s.StationaryArmorEnabled,
            FastProduction = s.FastProduction,
            ExpandingBuildArea = s.ExpandingBuildArea,
            WideConstructionArea = s.WideConstructionArea,
            VehicleFootprints = s.VehicleFootprints,
            PrismTechnology = s.PrismTechnology,
            ParticipantRulesRevision = s.ParticipantRulesRevision,
            EightWayRoutes = s.EightWayRoutes ?? EightWayMovement,
            ModernControls = s.ModernControls,
            SurfaceMovementRecovery = s.SurfaceMovementRecovery,
            SoftBodySpacing = s.SoftBodySpacing,
            ShapedFootprints = s.ShapedFootprints,
            WideVehicleSpacing = s.WideVehicleSpacing,
            CombinedArms = s.CombinedArms,
            TerritorialOpening = s.TerritorialOpening,
            OpponentStyle = (RuleSet)s.OpponentStyle,
            TechSitesPlaced = s.TechSitesPlaced,
            CratesSpawned = s.CratesSpawned,
            BridgesPlaced = s.BridgesPlaced,
            Difficulty = s.Difficulty,
            Time = s.Time,
            directorAt = s.DirectorAt,
            nextPlayerDefenseAt = s.NextPlayerDefenseAt,
            nextBaseDefenseAt = s.NextBaseDefenseAt,
            Applied = s.Applied,
            ComputerEnabled = s.ComputerEnabled,
            RelayOwner = s.RelayOwner,
            RelayCapturing = s.RelayCapturing,
            RelayProgress = s.RelayProgress,
            RelayContested = s.RelayContested,
        };
        sim.MutableUnits.Clear();
        sim.MutableUnits.AddRange(s.Units.Select(u => u.Restore()));
        sim.ApplyBalanceEra(); // A lifter holds its passengers outside `Units`, so their ids count when the next one is allocated.
        if(sim.OfficeGarrisonsEnabled)
        {
            var plots=OfficePlot.FromMap(sim.Map).ToDictionary(p=>p.Id);
            sim.offices.Clear();sim.offices.AddRange(s.Offices.Select(o=>OfficeGarrison.Restore(plots[o.Id],o)));
            foreach(var entry in s.OfficeEntries)sim.officeEntries.Add(entry.UnitId,entry.OfficeId);
            foreach(var entry in s.OfficeAttacks)sim.officeAttacks.Add(entry.UnitId,entry.OfficeId);
        }
        var allIds = sim.offices.SelectMany(o=>o.Occupants).Select(u=>u.Id).Concat(sim.Units.Select(u => u.Id).Concat(sim.Units.SelectMany(u => u.Passengers).Select(p => p.Id))).ToArray();
        sim.nextId = (allIds.Length == 0 ? 0 : allIds.Max()) + 1;
        foreach (var u in sim.Units)
        {
            u.Revision++;
            u.LastRequest = -100;
            u.SchedulingStartedAt = s.Time;
        }

        sim.Ores.Clear();
        sim.Ores.AddRange(s.Ores.Select(o => new Ore(o.Id, o.Position) { Amount = o.Amount, Grade = o.Grade, FieldRadius = o.FieldRadius }));
        sim.Shells.Clear();
        sim.Shells.AddRange(s.Shells);
        sim.Supports.AddRange(s.Supports);
        sim.Storms.Clear();
        foreach (var storm in s.Storms)
            sim.Storms.Add(storm);
        sim.Radiation.Clear();
        foreach (var zone in s.Radiation)
            sim.Radiation.Add(zone);
        sim.ChronoShifts.Clear();
        foreach (var shift in s.ChronoShifts)
            sim.ChronoShifts.Add(shift);
        sim.Fields.Clear();
        foreach (var field in s.Fields)
            sim.Fields.Add(field);
        sim.Rocks.Clear();
        foreach (var p in s.Rocks)
            sim.Rocks.Add(Cell(p));
        for (int t = 0; t < sim.Teams.Length; t++)
        {
            sim.Teams[t] = s.Teams[t].Restore();
            for (int x = 0; x < sim.Width; x++)
                for (int y = 0; y < sim.Height; y++)
                    sim.Explored[t, x, y] = s.Explored[(t * sim.Width + x) * sim.Height + y];
        }

        if (s.TechSites != null)
            foreach (var t in s.TechSites)
                sim.TechSites.Add(new TechSite(t.Id, (TechKind)t.Kind, new Vector2(t.X, t.Y)) { Owner = t.Owner });
        if (s.Crates != null)
        {
            foreach (var c in s.Crates)
                sim.Crates.Add(new Crate(c.Id, (CrateKind)c.Kind, new Vector2(c.X, c.Y)));
            sim.NextCrateTick = s.NextCrateTick;
        }
        if (s.Bridges != null)
        {
            foreach (var b in s.Bridges)
                sim.Bridges.Add(new Bridge(b.Id, Enumerable.Range(0, b.Deck.Length / 2).Select(i => new Vector2I(b.Deck[i * 2], b.Deck[i * 2 + 1])).ToArray(),
                    new Vector2I(b.AX, b.AY), new Vector2I(b.BX, b.BY), b.MaxHp) { Hp = b.Hp });
            if (sim.Bridges.Any(b => b.Deck.Append(b.EndA).Append(b.EndB).Any(c => c.X >= sim.Width || c.Y >= sim.Height)))
                throw new System.IO.InvalidDataException("Bridge outside the map.");
            sim.RebuildBridgeDeck();
        }
        if (s.Mission is { } mission)
        {
            sim.Mission = new MissionRuntime(mission.Definition) { StartedAt = mission.StartedAt };
            foreach (var state in mission.States) sim.Mission.States[state.Key] = (ObjectiveState)state.Value;
            sim.Mission.Revealed.Clear(); sim.Mission.Revealed.UnionWith(mission.Revealed);
            sim.Mission.Fired.UnionWith(mission.Fired);
            foreach (var tag in mission.Tags) sim.Mission.Tags[tag.Key] = tag.Value.ToList();
        }
        if (s.BridgeAttacks != null)
            foreach (var attack in s.BridgeAttacks) sim.bridgeAttacks[attack.UnitId] = attack.BridgeId;
        sim.knownOre.Clear();
        foreach (var m in s.Memory)
            sim.knownOre[(m.Team, m.Id)] = m.Amount;
        // Missing planning state keeps archived save behavior; new snapshots preserve queue order and budget.
        sim.ResetPathPlanning();
        if (s.PathRequests != null)
        {
            sim.repathBudget = s.PathBudget;
            foreach (var request in s.PathRequests)
            {
                sim.pendingRepathOrder.Enqueue(request.Id);
                // The wait clock restarts at the restored time: the save stores the queue, not how long the
                // original session had already waited, so a loaded game cannot report a wait it never had.
                if (request.X is int x && request.Y is int y)
                    sim.pendingRepathGoals[request.Id] = (x, y, sim.Time);
                if (request.Retained)
                    sim.retainedRouteRefresh.Add(request.Id);
            }
        }

        if (sim.Participants != null)
        {
            Array.Copy(s.ParticipantDirectorTimes!, sim.directorTimes, sim.Teams.Length);
            sim.ResolveParticipantEliminations();
            foreach (var plan in s.ModelStrategies)
                sim.ModelStrategies[plan.Owner] = plan;
            foreach (var usage in s.ModelUsage)
                sim.ModelUsage[usage.Owner] = usage;
        }

        if(sim.OfficeMemoryEnabled)sim.RestoreOfficeVision(s.OfficeVision!);
        else sim.RefreshVision();
        sim.Notice = "Save restored. Press Pause to resume.";
        return sim;
    }
}
