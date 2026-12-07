// RedAlert2CompatibilityAudit.cs — 核对独立编码地图的坐标、地形和通路，并记录跨河规则对局。
// 学习顺序：tests/fixtures/ra2-import/README.md → RedAlert2MapImport.cs → ReplayRunner.cs。
// 使用方式：仓库开发构建的 --ra2-compatibility-audit。只写 .build-cache，不读取玩家地图。
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

internal static class RedAlert2CompatibilityAudit
{
    private sealed record Case(string Edition, string Layout, string Theater, string Map, int[][] Spawns, int[][] Ore,
        int[] ProbeStart, int[] ProbeEnd, int[][]? Bridge, int[] ShoreWater, int[] ShoreGround, int[]? Ramp, int[]? NonRamp, int[]? Rock);

    public static void Run(SceneTree tree)
    {
        try
        {
            string root = ProjectSettings.GlobalizePath("res://tests/fixtures/ra2-import");
            string output = ProjectSettings.GlobalizePath("res://.build-cache/ra2-compatibility");
            Directory.CreateDirectory(output);
            var cases = JsonSerializer.Deserialize<Dictionary<string, Case>>(File.ReadAllText(Path.Combine(root, "expected.json")),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidDataException("Missing fixture matrix.");
            Check(cases.Count == 6, "expected six original fixture maps");
            foreach (var (id, entry) in cases)
                VerifyMap(id, entry, Path.Combine(root, id), output);
            VerifyCompleteMatch(output);
            GD.Print("RA2_COMPATIBILITY_OK cases=6");
            tree.Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr("RA2_COMPATIBILITY_FAILED " + error);
            tree.Quit(1);
        }
    }

    private static void VerifyMap(string id, Case entry, string folder, string output)
    {
        var tiles = Directory.GetFiles(folder).Where(RedAlert2MapImport.IsTerrainTileFile).ToArray();
        string source = Path.Combine(folder, entry.Map);
        string theater = Path.Combine(folder, "theater.ini");
        var imported = RedAlert2MapImport.Read(source, theater, tiles);
        var map = imported.Map.Definition;
        Vector2I Raw(int[] p) => new(p[0], p[1]);
        Vector2I At(int[] p) => Raw(p) - imported.SourceOrigin;
        void Assert(bool condition, string message) => Check(condition, id + " " + message);

        Assert(map.Spawns!.SequenceEqual(entry.Spawns.Select(p => (Vector2)At(p))), "starting waypoints preserve exact source cells");
        Assert(map.Ore.ToHashSet().SetEquals(entry.Ore.Select(p => (Vector2)At(p))), "ore fields preserve exact source cells");
        var water = map.Water ?? Array.Empty<Vector2I>();
        Assert(water.Contains(At(entry.ShoreWater)) && !water.Contains(At(entry.ShoreGround)),
            "opposite shore subtiles have the expected water and ground");
        var withoutTiles = RedAlert2MapImport.Read(source, theater);
        Assert(withoutTiles.Warnings.Any(w => w.Cell == At(entry.ShoreWater) ||
            w.Cell == At(entry.ShoreGround) || w.Message.StartsWith("Select the matching shoreline", StringComparison.Ordinal) && w.Cell.HasValue),
            "unknown shoreline is reported at a source tile location");
        if (entry.Ramp is {} ramp)
        {
            var ramps = map.Ramps ?? Array.Empty<Vector2I>();
            Assert(ramps.Contains(At(ramp)) && !ramps.Contains(At(entry.NonRamp!)), "tile headers distinguish ramps from flat subtiles");
        }
        if (entry.Rock is {} rock)
            Assert(map.Rocks.Contains(At(rock)), "rock subtype stays blocked");
        Assert(MapPlayability.Check(imported.Map).All(issue => !issue.Error), "editor accepts fixture for playtest");

        string target = Path.Combine(output, id + ".orbmap");
        CustomMapStore.Write(target, imported.Map);
        var reopened = CustomMapStore.Read(target);
        Assert(reopened.ContentHash() == imported.Map.ContentHash(), "reopening preserves imported content");
        var world = MapPlayability.CreateWorld(reopened);
        world.ComputerEnabled = false;
        world.Tick(1f / 30);
        if (entry.Bridge is {} bank)
        {
            var span = new MapBridgeSpan(At(bank[0]), At(bank[1]));
            Assert(map.AuthoredBridges!.SequenceEqual(new[] { span }), "authored bridge preserves both endpoints");
            Assert(world.Bridges.Count == 1 && world.Bridges[0].Deck.SequenceEqual(span.Deck()), "runtime uses the authored deck");
            Assert(FindCrossing(world, entry, imported.SourceOrigin).Count > 0, "ground route crosses the authored bridge");
            var restored = Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
            Assert(restored.WorldHash() == world.WorldHash() && restored.Bridges.Count == 1, "bridge and map survive match save/load");
            var blocked = reopened with { Definition = reopened.Definition with { AuthoredBridges = Array.Empty<MapBridgeSpan>() } };
            var closed = MapPlayability.CreateWorld(blocked);
            closed.ComputerEnabled = false;
            closed.Tick(1f / 30);
            Assert(closed.Bridges.Count == 0 && FindCrossing(closed, entry, imported.SourceOrigin).Count == 0,
                "removing the authored bridge closes the passage without inventing another crossing");
        }
        else Assert(world.Bridges.Count == 0, "layout with no authored bridge leaves the crossing closed");

        if (entry.Ramp is {} slope)
        {
            var down = At(slope);
            var up = down + (At(entry.ProbeEnd) - At(entry.ProbeStart)).Sign();
            Assert(world.HeightStep(down, up) && world.ElevationAt(up) == world.ElevationAt(down) + 1,
                "ramp connects adjacent elevation levels");
            Assert(FindCrossing(world, entry, imported.SourceOrigin).Count > 0, "ground route uses the ramp");
        }
        GD.Print($"RA2_CASE_OK {id} edition={entry.Edition} layout={entry.Layout} theater={entry.Theater} " +
            $"size={map.Width}x{map.Height} sourceOrigin={imported.SourceOrigin} " +
            $"spawns={string.Join(" ", entry.Spawns.Select(p => $"{Raw(p)}->{At(p)}"))} " +
            $"ore={string.Join(" ", entry.Ore.Select(p => $"{Raw(p)}->{At(p)}"))} " +
            $"bridgeBanks={string.Join(" ", (entry.Bridge ?? Array.Empty<int[]>()).Select(p => $"{Raw(p)}->{At(p)}"))}");
        foreach (var warning in imported.Warnings)
            GD.Print($"RA2_SOURCE_NOTE {id} cell={warning.Cell?.ToString() ?? "-"} {warning.Message}");
    }

    private static List<Vector2> FindCrossing(Simulation world, Case entry, Vector2I origin)
    {
        var from = new Vector2I(entry.ProbeStart[0], entry.ProbeStart[1]) - origin;
        var to = new Vector2I(entry.ProbeEnd[0], entry.ProbeEnd[1]) - origin;
        return world.FindPath(from, to);
    }

    private static void VerifyCompleteMatch(string output)
    {
        var map = CustomMapStore.Read(Path.Combine(output, "yr-river-high.orbmap"));
        Simulation? live = null;
        var homeBank = new HashSet<int>();
        var crossed = new HashSet<int>();
        var span = map.Definition.AuthoredBridges!.Single();
        void Drive(Simulation world)
        {
            world.TickHybridAi();
            foreach (var unit in world.Units)
            {
                if (!unit.Alive || unit.Building || unit.Airborne || unit.Seaborne)
                    continue;
                if (unit.Team == 0 ? unit.Position.X <= span.EndA.X : unit.Position.X >= span.EndB.X)
                    homeBank.Add(unit.Id);
                else if (homeBank.Contains(unit.Id) &&
                    (unit.Team == 0 ? unit.Position.X >= span.EndB.X : unit.Position.X <= span.EndA.X))
                    crossed.Add(unit.Id);
            }
        }
        Simulation Create() => live = MapPlayability.CreateWorld(map, MatchParticipants.FreeForAll(2, localHuman: false));
        var (log, report) = ReplayRunner.RecordAndVerify("ra2-river-match", Create, 30 * 1800, (_, _) => { }, Drive);
        Check(log.MatchFinished && live!.Finished && log.FinalTicks > 30, "imported cross-river match completes through rules AI");
        Check(crossed.Count > 0, "ground units crossed the river during the recorded match");
        Check(report.Contains("REPLAY_MATCH_OK", StringComparison.Ordinal), report);
        string path = ReplayIO.Save(log, Path.Combine(output, "yr-river-high.replay.json"));
        int verified = ReplayFileVerifier.Run(path, GD.Print, GD.PrintErr);
        Check(verified == 0, "serialized cross-river replay verifies independently");
        GD.Print($"RA2_MATCH_OK winner={log.Winner} reason={log.EndReason} ticks={log.FinalTicks} crossed={crossed.Count} {report}");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
