// GroundTrafficAudit.cs — 固定开局下记录陆地车流、完工车辆和寻路延迟。
// 学习顺序：Crowding.cs → SimulationPathfinding.cs → 当前审计。
// 使用：仓库内 --ground-traffic-audit；固定 30 Hz，含两种寻路模式的往返窄道与存档恢复，不初始化渲染或模型。
using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace SignalFront;

internal static class GroundTrafficAudit
{
    private const int FlowTicks = 1200, BurstTicks = 7200, BurstCheckpoint = 1350;
    private sealed record Trip(Unit Unit, Vector2 End);
    private sealed record Result(int Passed, int Arrived, int Total, int ClearTick, int Stall, bool Legal,
        double StepP99, double WaitP99, double WaitMax, long Repaths, ulong Hash);

    internal static void Run(SceneTree tree)
    {
        try
        {
            string folder = ProjectSettings.GlobalizePath("res://tests/fixtures/ra2-import/yr-river-high");
            var bridge = RedAlert2MapImport.Read(Path.Combine(folder, "battlefield.yrm"), Path.Combine(folder, "theater.ini"),
                Directory.GetFiles(folder).Where(RedAlert2MapImport.IsTerrainTileFile).ToArray()).Map;
            bool burstOnly = OS.GetEnvironment("RA7_TRAFFIC_BURST_ONLY") == "1";
            int.TryParse(OS.GetEnvironment("RA7_TRAFFIC_PATH_EXPANSION_LIMIT"), out var expansionLimit);
            void VerifyTrips(string scene, bool diagonal = false, bool reverse = false)
            {
                bool burst = scene == "burst";
                string label = scene + (diagonal ? "-diagonal" : "") + (reverse ? "-reverse" : "");
                var first = RunTrips(scene, bridge, expansionLimit, diagonal, reverse, restoreMidrun: false);
                var second = RunTrips(scene, bridge, expansionLimit, diagonal, reverse, restoreMidrun: burst);
                if (first.Hash != second.Hash || !first.Legal || !second.Legal || first.Passed != second.Passed ||
                    first.Arrived != second.Arrived || first.ClearTick != second.ClearTick)
                    throw new InvalidDataException($"{label} hash={first.Hash:x16}/{second.Hash:x16} legal={first.Legal}/{second.Legal} " +
                        $"passed={first.Passed}/{second.Passed} arrived={first.Arrived}/{second.Arrived} clearTick={first.ClearTick}/{second.ClearTick}");
                GD.Print(FormattableString.Invariant(
                    $"GROUND_TRAFFIC case={label} expansionLimit={expansionLimit} passed={first.Passed}/{first.Total} arrived={first.Arrived}/{first.Total} clearTick={first.ClearTick} stallTicks={first.Stall} waitP99Ticks={first.WaitP99*30:F2} waitMaxTicks={first.WaitMax*30:F2} repaths={first.Repaths} stepP99Ms={first.StepP99:F4}/{second.StepP99:F4} hash={first.Hash:x16}"));
                if ((!burst || expansionLimit == 0) && first.Passed != first.Total)
                    throw new InvalidDataException($"{label} crossed {first.Passed}/{first.Total}.");
            }

            if (!burstOnly)
                foreach (string scene in new[] { "following", "parked", "passing", "bridge", "mixed" })
                    VerifyTrips(scene);
            VerifyTrips("burst");
            VerifyTrips("burst", diagonal: true);
            VerifyTrips("burst", reverse: true);
            VerifyTrips("burst", diagonal: true, reverse: true);
            if (!burstOnly)
            {
                VerifyFactoryClearance();
                VerifyMiningDelivery();
                VerifyBridgeReplay(bridge);
            }
            GD.Print("GROUND_TRAFFIC_AUDIT_OK");
            tree.Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr("GROUND_TRAFFIC_AUDIT_FAILED " + error);
            tree.Quit(1);
        }
    }

    private static void VerifyFactoryClearance()
    {
        var world = new Simulation(participants: MatchParticipants.FreeForAll(2, localHuman: true), adaptiveParticipantLayout: true)
            { ComputerEnabled = false };
        world.MutableUnits.RemoveAll(unit => !unit.Building);
        world.Rocks.Clear();
        world.Water.Clear();
        var factory = world.Spawn(0, Kind.Factory, new(28, 21));
        world.Spawn(0, Kind.PowerPlant, new(23, 19));
        var exit = factory.Position + Vector2.Right * (1.2f + world.StructureReach(Kind.Factory, Vector2.Right));
        foreach (var direction in new[] { Vector2.Left, Vector2.Up, Vector2.Down })
            world.Rocks.Add(Simulation.Cell(factory.Position + direction * (1.2f + world.StructureReach(Kind.Factory, direction))));
        var parked = world.Spawn(0, Kind.Artillery, exit);
        factory.Rally = exit + Vector2.Right * 10;
        if (!new BattleCommands(world).Execute(new RecruitCommand(0, factory.Id, Kind.Tank), out var message))
            throw new InvalidDataException(message);
        for (int tick = 0; tick < 900; tick++) world.Tick(1f / 30);
        var released = world.Units.SingleOrDefault(unit => unit.Kind == Kind.Tank && unit.Team == 0);
        if (factory.Queue.Count != 0 || released == null || released.Position.X <= exit.X + 2 ||
            !world.CanMoveTo(parked, parked.Position) || parked.Position.DistanceTo(exit) < 1.6f)
            throw new InvalidDataException($"Factory exit stayed blocked. queue={factory.Queue.Count} parked={parked.Position} released={released?.Position}");
        GD.Print($"GROUND_TRAFFIC_FACTORY_OK exit={exit} parked={parked.Position} released={released.Position}");
    }

    private static void VerifyMiningDelivery()
    {
        var map = CustomMap.Blank(96,72) with { Id = "7e08c699e3cc490c8fabcc8bee2661ff" };
        var world = new Simulation(customMap: map, adaptiveParticipantLayout: true,
            participants: MatchParticipants.FreeForAll(2, localHuman: true)) { ComputerEnabled = false };
        world.MutableUnits.RemoveAll(unit => !unit.Building);
        world.Rocks.Clear();
        world.Ores.Clear();
        var home = world.Units.First(unit => unit.Team == 0 && unit.Kind == Kind.Base).Position;
        Vector2 start = home + new Vector2(4, -7);
        var ore = new Ore(800, start + new Vector2(10, 0));
        world.Ores.Add(ore);
        world.Spawn(0, Kind.Refinery, start + new Vector2(-3, -5));
        world.Spawn(0, Kind.Tank, start + new Vector2(5, .5f));
        var miner = world.Spawn(0, Kind.Harvester, start);
        miner.HarvestRadius = 20;
        var escort = world.Spawn(0, Kind.Tank, start + new Vector2(8, -1));
        for(int x=3;x<=7;x++)
        {
            world.Rocks.Add(Simulation.Cell(start + new Vector2(x, -2)));
            world.Rocks.Add(Simulation.Cell(start + new Vector2(x, 2)));
        }
        world.Explored[0,Simulation.Cell(ore.Position).X,Simulation.Cell(ore.Position).Y] = true;
        world.RefreshVision();
        var commands = new BattleCommands(world);
        if (!commands.Execute(new PlayerUnitOrder(0, miner.Id, UnitAction.Harvest, ore.Id, ore.Position, "Narrow mining lane"), out var error) ||
            !commands.Execute(new PlayerUnitOrder(0, escort.Id, UnitAction.Move, -1, start + new Vector2(1, 0), "Opposing traffic"), out error))
            throw new InvalidDataException(error);
        for(int tick=0;tick<1800;tick++)world.Tick(1f/30);
        if (world.Teams[0].Earned < 320 || miner.Target != ore.Id || miner.Source != "Player")
            throw new InvalidDataException($"Mining lane stalled. earned={world.Teams[0].Earned} miner={miner.Position} cargo={miner.Cargo} goal={miner.Goal} next={string.Join(' ',miner.Path.Take(3))} reason={miner.Reason}");
        GD.Print($"GROUND_TRAFFIC_MINING_OK earned={world.Teams[0].Earned} repaths={world.RepathComputations}");
    }

    private static void VerifyBridgeReplay(CustomMap map)
    {
        Simulation Create()
        {
            var world = MapPlayability.CreateWorld(map);
            world.ComputerEnabled = false;
            world.MutableUnits.RemoveAll(unit => !unit.Building);
            var bank = map.Definition.AuthoredBridges!.Single().EndA;
            for (int i = 0; i < 3; i++) world.Spawn(0, i == 0 ? Kind.Harvester : Kind.Tank, bank - new Vector2(5+i*3, 0));
            return world;
        }
        void Issue(Simulation world,int tick)
        {
            if (tick != 0) return;
            var bank = map.Definition.AuthoredBridges!.Single().EndB;
            var commands = new BattleCommands(world);
            var column = world.Units.Where(unit => unit.Team == 0 && !unit.Building).ToArray();
            for (int i = 0; i < column.Length; i++)
                if (!commands.Execute(new PlayerUnitOrder(0, column[i].Id, UnitAction.Move, -1, bank + new Vector2(6+i*3, i), "Bridge convoy"), out var error))
                    throw new InvalidDataException(error);
        }
        var (log, report) = ReplayRunner.RecordAndVerify("traffic-bridge", Create, 600, Issue, _ => {}, hybridRuleLayer:false);
        var (again, repeat) = ReplayRunner.RecordAndVerify("traffic-bridge-repeat", Create, 600, Issue, _ => {}, hybridRuleLayer:false);
        if (!report.Contains("REPLAY_MATCH_OK") || !repeat.Contains("REPLAY_MATCH_OK") || !log.Hashes.SequenceEqual(again.Hashes) ||
            log.Entries.Count != 3)
            throw new InvalidDataException(report + "\n" + repeat);
        string output = ProjectSettings.GlobalizePath("res://.build-cache/0.15");
        Directory.CreateDirectory(output);
        ReplayIO.Save(log, Path.Combine(output, "traffic-bridge.replay.json"));
        GD.Print("GROUND_TRAFFIC_REPLAY_OK " + report);
    }

    private static Result RunTrips(string scene, CustomMap bridge, int expansionLimit, bool diagonal, bool reverse, bool restoreMidrun)
    {
        bool burst = scene == "burst";
        var map = (scene == "bridge" ? bridge : CustomMap.Blank(96, 72)) with { Id = "7e08c699e3cc490c8fabcc8bee2661ff" };
        if (burst)
        {
            // Keep command cores out of the staging area; the default blank map puts one on a spawn cell.
            var leftBase = new Vector2(8, 8);
            var rightBase = new Vector2(88, 8);
            map = map with
            {
                Definition = map.Definition with { PlayerStart = leftBase, EnemyStart = rightBase, Spawns = new[] { leftBase, rightBase } }
            };
        }
        var world = new Simulation(customMap: map, adaptiveParticipantLayout: true,
            participants: MatchParticipants.FreeForAll(2, localHuman: true))
            { ComputerEnabled = false, RepathExpansionLimit = expansionLimit, EightWayRoutes = diagonal };
        world.MutableUnits.RemoveAll(unit => !unit.Building);
        if (scene != "bridge")
        {
            world.Rocks.Clear();
            world.Water.Clear();
            // An approach on each side feeds into a straight, three-cell-wide throat.
            for (int x = 40; x <= 49; x++)
            for (int y = 0; y < world.Height; y++)
                if (y < 34 || y > 36) world.Rocks.Add(new(x, y));
        }
        world.Tick(1f / 30);
        var trips = new List<Trip>();
        void Drive(Kind kind, Vector2 start, Vector2 end)
        {
            if (reverse)
            {
                const float mirror = 40 + 49; // Opposite sides of the barrier.
                start.X = mirror - start.X;
                end.X = mirror - end.X;
            }
            if (burst && (!world.Walkable(Simulation.Cell(start)) || !world.Walkable(Simulation.Cell(end))))
                throw new InvalidDataException($"Blocked convoy fixture: {start} to {end}.");
            trips.Add(new(world.Spawn(0, kind, start), end));
        }
        float left = 39.5f, right = 49.5f;
        if (scene == "bridge")
        {
            var span = world.Bridges.Single();
            left = span.EndA.X - 1;
            right = span.EndB.X + 1;
            Drive(Kind.Harvester, span.EndA - new Vector2(5, 0), span.EndB + new Vector2(5, 0));
            Drive(Kind.Tank, span.EndA - new Vector2(8, 0), span.EndB + new Vector2(8, 0));
            Drive(Kind.Artillery, span.EndA - new Vector2(11, 0), span.EndB + new Vector2(11, 0));
            Drive(Kind.Tank, span.EndA - new Vector2(14, 0), span.EndB + new Vector2(14, 0));
        }
        else if (scene == "passing")
        {
            Drive(Kind.Tank, new(36, 35), new(55, 35));
            Drive(Kind.Artillery, new(54, 35), new(33, 35));
        }
        else if (burst)
        {
            for (int i = 0; i < 64; i++)
                Drive(i % 4 == 0 ? Kind.Artillery : Kind.Tank, new(37 - i / 8 * 2, 24 + i % 8 * 3),
                    new(53 + i / 8 * 2, 24 + i % 8 * 3));
        }
        else
        {
            if (scene == "parked")
            {
                world.Spawn(0, Kind.Tank, new(42, 35));
                world.Spawn(0, Kind.Artillery, new(45, 35));
            }
            Drive(scene == "mixed" ? Kind.Harvester : Kind.Artillery, new(39, 35), new(54, 35));
            Drive(Kind.Tank, new(36, 35), new(57, 35));
            Drive(scene == "mixed" ? Kind.Infantry : Kind.Tank, new(33, 35), new(60, 35));
            if (scene == "mixed") Drive(Kind.Artillery, new(30, 35), new(63, 35));
        }
        var commands = new BattleCommands(world);
        foreach (var trip in trips)
            if (!commands.Execute(new PlayerUnitOrder(0, trip.Unit.Id, UnitAction.Move, -1, trip.End, "Ground traffic audit"), out var error))
                throw new InvalidDataException(error);

        // Watch directional progress as well as displacement. Steering in circles must count as a stall.
        int steps = burst ? BurstTicks : FlowTicks;
        var timings = new double[steps];
        var best = trips.Select(trip => trip.Unit.Position.DistanceTo(trip.End)).ToArray();
        var lastProgress = new int[trips.Count];
        var passed = new bool[trips.Count];
        var arrived = new bool[trips.Count];
        bool legal = true;
        int stall = 0, crossed = 0, clearTick = 0;
        for (int step = 0; step < steps; step++)
        {
            long began = Stopwatch.GetTimestamp();
            world.Tick(1f / 30);
            timings[step] = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
            for (int i = 0; i < trips.Count; i++)
            {
                var trip = trips[i];
                legal &= trip.Unit.Alive && world.CanMoveTo(trip.Unit, trip.Unit.Position);
                var remaining = trip.Unit.Position.DistanceTo(trip.End);
                if (!passed[i])
                {
                    stall = Math.Max(stall, step - lastProgress[i]);
                    if (remaining < best[i] - .12f) { best[i] = remaining; lastProgress[i] = step; }
                    passed[i] = trip.End.X > right ? trip.Unit.Position.X > right : trip.Unit.Position.X < left;
                    if (passed[i] && ++crossed == trips.Count) clearTick = step + 1;
                }
                arrived[i] |= remaining < .45f && trip.Unit.Path.Count == 0 && !world.PathPending(trip.Unit);
            }
            if (restoreMidrun && step + 1 == BurstCheckpoint)
            {
                ulong hash = world.WorldHash();
                world = Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
                if (world.WorldHash() != hash) throw new InvalidDataException("The convoy changed while restoring its checkpoint.");
                world.RepathExpansionLimit = expansionLimit;
                for (int i = 0; i < trips.Count; i++)
                {
                    var trip = trips[i];
                    var restored = world.Get(trip.Unit.Id) ?? throw new InvalidDataException($"Restored convoy lost unit {trip.Unit.Id}.");
                    trips[i] = trip with { Unit = restored };
                }
            }
        }
        Array.Sort(timings);
        if (crossed != trips.Count)
            foreach (var trip in trips.Where((_, i) => !passed[i]))
                GD.Print($"GROUND_TRAFFIC_REMAINING {scene} unit={trip.Unit.Kind} position={trip.Unit.Position} destination={trip.End} goal={trip.Unit.Goal} next={string.Join(' ',trip.Unit.Path.Take(2))}");
        return new(crossed, arrived.Count(done => done), trips.Count, clearTick, stall, legal, timings[(int)Math.Ceiling(steps * .99) - 1],
            world.PathWaitQuantile(.99), world.PathWaitMaxSeconds, world.RepathComputations, world.WorldHash());
    }
}
