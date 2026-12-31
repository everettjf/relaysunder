// RedAlert2MapImport.cs — 把红警 2／尤里的复仇的散装对战地图转换为可编辑的本地 CustomMap。
// 学习顺序：Core/Maps/CustomMap.cs → WestwoodMapCompression.cs → Read/ConvertMap。
// 使用方式：只读取用户选中的源文件；格坐标保留原始邻接，输出独立草稿，不写源文件或运行任务脚本。
using Godot;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SignalFront;

internal static partial class RedAlert2MapImport
{
    private const int GridSize = 512;
    private const int RecordSize = 11;
    private const int MaximumFileBytes = 8 * 1024 * 1024;
    private static readonly Vector2I[] Neighbors = { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down };
    private static readonly string[] ScenarioSections = { "Terrain", "Units", "Infantry", "Aircraft", "Structures", "Triggers", "Tubes" };

    internal sealed record Notice(string Message, Vector2I? Cell = null);
    internal sealed record Result(CustomMap Map, IReadOnlyList<Notice> Warnings, Vector2I SourceOrigin);
    private readonly record struct Tile(int Id, int SubTile, int Level);

    /// <summary>读取一张地图及可选的剧场清单。语法或尺寸错误留给文件选择者显示，原草稿仍由调用者持有。</summary>
    internal static Result Read(string path, string? theaterPath, IReadOnlyList<string>? tilePaths = null)
        => ConvertMap(ReadIni(path), Path.GetFileNameWithoutExtension(path), theaterPath == null ? null : ReadIni(theaterPath),
            tilePaths ?? Array.Empty<string>());

    private static Result ConvertMap(Ini map, string fallbackName, Ini? theaterIni, IReadOnlyList<string> tilePaths)
    {
        Rect2I size = Rectangle(map.Find("Map", "Size"));
        var local = map.Find("Map", "LocalSize") is {} bounds ? Rectangle(bounds) : size;
        if (size.Position != Vector2I.Zero || (long)size.Size.X + size.Size.Y > GridSize ||
            local.Position.X < 0 || local.Position.Y < 0 ||
            local.Size.X > size.Size.X - local.Position.X || local.Size.Y > size.Size.Y - local.Position.Y)
            throw BadMap("Unsupported Red Alert 2 map bounds.");

        var tiles = ReadTiles(Pack(map, "IsoMapPack5", GridSize * GridSize * RecordSize + 4, lzo: true, required: true));
        int sourceWidth = size.Size.X;
        // LocalSize is expressed in the source's projected diamond. Keep cells in
        // their original square adjacency and put the diamond inside a blocked border.
        bool Included(Vector2I cell)
        {
            int across = cell.X - cell.Y + sourceWidth;
            int down = cell.X + cell.Y - sourceWidth;
            return across > local.Position.X * 2 && across < local.End.X * 2 &&
                   down > local.Position.Y * 2 && down <= local.End.Y * 2 + 2 &&
                   across > 0 && across < sourceWidth * 2 && down > 0 && down <= size.Size.Y * 2;
        }

        var cells = new List<Vector2I>();
        int searchSize = sourceWidth + size.Size.Y;
        for (int y = 0; y < searchSize; y++)
        for (int x = 0; x < searchSize; x++)
        {
            var cell = new Vector2I(x, y);
            if (Included(cell)) cells.Add(cell);
        }
        if (cells.Count == 0 || !cells.Any(tiles.ContainsKey))
            throw BadMap("No Red Alert 2 terrain is inside the playable area.");
        var origin = new Vector2I(cells.Min(c => c.X), cells.Min(c => c.Y));
        int width = Math.Max(24, cells.Max(c => c.X) - origin.X + 1);
        int height = Math.Max(20, cells.Max(c => c.Y) - origin.Y + 1);
        if (width > 320 || height > 320)
            throw BadMap("The converted Red Alert 2 map exceeds 320 × 320 cells.");

        var warnings = new List<Notice>();
        var playable = cells.ToHashSet();
        var spawns = new List<Vector2>();
        for (int slot = 0; slot < 8; slot++)
        {
            if (map.Find("Waypoints", slot.ToString(CultureInfo.InvariantCulture)) is not {} value) continue;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int packed))
                throw BadMap("Invalid Red Alert 2 starting waypoint.");
            if (packed < 0) continue;
            var spawn = new Vector2I(packed % 1000, packed / 1000);
            if (!playable.Contains(spawn)) throw BadMap("A Red Alert 2 starting waypoint is outside the playable area.");
            spawns.Add(spawn - origin);
        }
        if (spawns.Count is < 2 or > 6 || spawns.Distinct().Count() != spawns.Count)
            throw BadMap("The map must have 2–6 distinct starting waypoints.");

        string theaterName = map.Find("Map", "Theater")?.ToUpperInvariant() ?? "TEMPERATE";
        var theater = ReadTheater(theaterName, theaterIni, tilePaths);
        if (theaterIni == null) warnings.Add(new("No theater INI selected. Review water, shorelines and ramps in the editor."));
        if (ScenarioSections.Any(map.HasValues))
            warnings.Add(new("Terrain objects, preplaced units, structures and scenario scripts were skipped."));

        int defaultHeight = map.Find("Map", "Level") is { } level ? Integer(level, 0, 255) : 0;
        Tile ReadTile(Vector2I cell) => tiles.GetValueOrDefault(cell, new Tile(0, 0, defaultHeight));
        var water = new HashSet<Vector2I>();
        var land = new HashSet<Vector2I>();
        var ramps = new List<Vector2I>();
        var rocks = new HashSet<Vector2I>();
        var reportedTiles = new HashSet<int>();
        foreach (var source in cells)
        {
            var cell = source - origin;
            var tile = ReadTile(source);
            var (kind, review) = theater.Classify(tile);
            if (review != null && reportedTiles.Count < 64 && reportedTiles.Add(tile.Id))
                warnings.Add(new(review, cell));
            if (kind == ImportedTerrain.Water) water.Add(cell);
            else if (kind == ImportedTerrain.Rock) rocks.Add(cell);
            else
            {
                land.Add(cell);
                if (kind == ImportedTerrain.Ramp) ramps.Add(cell);
            }
        }
        if (land.Count == 0) throw BadMap("No dry land remains after converting the Red Alert 2 map.");

        int baseHeight = cells.Min(c => ReadTile(c).Level);
        foreach (var source in cells.Where(c => ReadTile(c).Level - baseHeight > 3).Take(1))
            warnings.Add(new("Elevation above three levels was reduced.", source - origin));
        var heights = cells.ToDictionary(c => c - origin, c => Math.Min(3, ReadTile(c).Level - baseHeight));

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var cell = new Vector2I(x, y);
            if (!playable.Contains(cell + origin)) rocks.Add(cell);
        }
        var overlay = Pack(map, "OverlayPack", GridSize * GridSize, lzo: false, required: false);
        var overlayData = Pack(map, "OverlayDataPack", GridSize * GridSize, lzo: false, required: false);
        var bridges = ReadBridges(cells, origin, water, land, heights, overlay, overlayData, warnings);
        var ore = ExtractOre(cells, origin, land, overlay, warnings);
        var center = spawns.Aggregate(Vector2.Zero, (sum, spawn) => sum + spawn) / spawns.Count;
        var relay = land.OrderBy(c => spawns.Any(p => p.DistanceSquaredTo(c) < 25))
            .ThenBy(c => center.DistanceSquaredTo(c)).ThenBy(c => c.Y).ThenBy(c => c.X).First();
        warnings.Add(new("A RelaySunder relay was placed near the center. Review the map before playtesting.", relay));

        var (style, groundA, groundB) = theaterName switch
        {
            "SNOW" => (TerrainStyle.Snow, "bacbd2", "98adb8"),
            "DESERT" => (TerrainStyle.Desert, "ad8c59", "85643e"),
            "URBAN" or "NEWURBAN" => (TerrainStyle.Ashen, "5f6263", "474a4c"),
            "LUNAR" => (TerrainStyle.Highland, "848280", "656465"),
            _ => (TerrainStyle.Basin, "70846a", "566347")
        };
        string name = map.Find("Basic", "Name") ?? fallbackName;
        if (string.IsNullOrWhiteSpace(name)) name = "Red Alert 2 map";
        var definition = new MapDefinition(name[..Math.Min(name.Length, 100)], "", rocks.OrderBy(c => c.Y).ThenBy(c => c.X).ToArray(), ore, groundA, groundB,
            Water: water.OrderBy(c => c.Y).ThenBy(c => c.X).ToArray(), Width: width, Height: height,
            PlayerStart: spawns[0], EnemyStart: spawns[1], Relay: relay, Style: style, Plateaus: Plateaus(heights, width, height),
            Ramps: ramps.ToArray(), Spawns: spawns.ToArray(), Roads: Array.Empty<Vector2[]>(), LayoutRevision: 1,
            Players: spawns.Count, AuthoredBridges: bridges);
        var result = new CustomMap(1, Guid.NewGuid().ToString("N"), definition);
        result.ValidateStructure();
        return new(result, warnings, origin);
    }

    private static Plateau[] Plateaus(Dictionary<Vector2I, int> heights, int width, int height)
    {
        var strips = new List<Plateau>();
        for (int y = 0; y < height; y++)
        {
            int start = 0;
            while (start < width)
            {
                int level = heights.GetValueOrDefault(new(start, y));
                int end = start + 1;
                while (end < width && heights.GetValueOrDefault(new(end, y)) == level) end++;
                if (level != 0) strips.Add(new Plateau(start, y, end - start, 1, level));
                start = end;
            }
        }
        return strips.ToArray();
    }

    private static int OverlayAt(byte[] pack, Vector2I source)
    {
        int index = source.Y * GridSize + source.X;
        return source.X is >= 0 and < GridSize && source.Y is >= 0 and < GridSize && index < pack.Length ? pack[index] : 255;
    }

    private static bool IsOre(int id) => id is >= 27 and <= 38 or >= 102 and <= 121 or >= 127 and <= 186;

    private static Vector2[] ExtractOre(List<Vector2I> cells, Vector2I origin, HashSet<Vector2I> land, byte[] overlay, List<Notice> warnings)
    {
        bool HasOre(Vector2I c) => IsOre(OverlayAt(overlay, c));
        var pending = cells.Where(c => land.Contains(c - origin) && HasOre(c)).ToHashSet();
        var fields = new List<(Vector2 Cell, int Count)>();
        foreach (var cell in cells)
        {
            if (!pending.Remove(cell)) continue;
            var field = new List<Vector2I> { cell };
            for (int i = 0; i < field.Count; i++)
                foreach (var direction in Neighbors)
                {
                    var next = field[i] + direction;
                    if (pending.Remove(next)) field.Add(next);
                }
            var center = field.Aggregate(Vector2.Zero, (sum, item) => sum + item) / field.Count;
            var closest = field.OrderBy(p => center.DistanceSquaredTo(p)).ThenBy(p => p.Y).ThenBy(p => p.X).First();
            fields.Add((closest - origin, field.Count));
        }
        if (fields.Count > 64) warnings.Add(new("Only the 64 largest ore fields were imported."));
        if (fields.Count == 0) warnings.Add(new("No supported ore overlay was found. Add an ore point before playtesting."));
        foreach (var cell in cells.Where(c => HasOre(c) && !land.Contains(c - origin)).Take(1))
            warnings.Add(new("Ore on blocked terrain was skipped.", cell - origin));
        return fields.OrderByDescending(f => f.Count).Take(64).Select(f => f.Cell).ToArray();
    }

    private static MapBridgeSpan[] ReadBridges(List<Vector2I> cells, Vector2I origin, HashSet<Vector2I> water,
        HashSet<Vector2I> land, Dictionary<Vector2I, int> heights, byte[] overlay, byte[] data, List<Notice> warnings)
    {
        var bridges = new List<MapBridgeSpan>();
        var covered = new HashSet<Vector2I>();
        var reported = new HashSet<Vector2I>();
        var occupiedDeck = new HashSet<Vector2I>();
        var banks = new HashSet<Vector2I>();
        var classifiedWater = water.Select(c => c + origin).ToHashSet();
        bool At(Vector2I source, Vector2I direction) => classifiedWater.Contains(source) &&
            BridgeDirection(OverlayAt(overlay, source), OverlayAt(data, source)) == direction;
        foreach (var source in cells)
        {
            var direction = BridgeDirection(OverlayAt(overlay, source), OverlayAt(data, source));
            if (direction == Vector2I.Zero || !At(source, direction) || At(source - direction, direction)) continue;
            var current = source;
            while (At(current, direction)) current += direction;
            var span = new MapBridgeSpan(source - direction - origin, current - origin);
            if (bridges.Count == MapBridgeSpan.MaximumCount || !span.IsStraightSpan() ||
                !land.Contains(span.EndA) || !land.Contains(span.EndB) || heights[span.EndA] != heights[span.EndB] ||
                occupiedDeck.Contains(span.EndA) || occupiedDeck.Contains(span.EndB) ||
                span.Deck().Any(c => occupiedDeck.Contains(c) || banks.Contains(c)))
            {
                if (reported.Count < 64) warnings.Add(new("Bridge could not be converted. Check its banks, water and length.", source - origin));
                for (var cell = source; cell != current; cell += direction) reported.Add(cell);
                continue;
            }
            bridges.Add(span);
            banks.Add(span.EndA);
            banks.Add(span.EndB);
            foreach (var cell in span.Deck())
            {
                occupiedDeck.Add(cell);
                covered.Add(cell + origin);
                heights[cell] = heights[span.EndA];
            }
            if (IsLowBridge(OverlayAt(overlay, source)))
            {
                var side = new Vector2I(direction.Y, direction.X);
                foreach (var center in span.Deck().Prepend(span.EndA).Append(span.EndB))
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        var cell = center + origin + side * lane;
                        if (IsLowBridge(OverlayAt(overlay, cell)) && OverlayAt(data, cell) == lane + 1)
                            covered.Add(cell);
                    }
                warnings.Add(new("The low bridge uses one deck lane in RelaySunder.", span.EndA));
            }
        }
        // FinalAlert's low decks are three overlays wide. The native bridge
        // draws and routes through the centre lane; the flanking water remains.
        foreach (var cell in cells.Where(c => IsBridgeOverlay(OverlayAt(overlay, c)) && !covered.Contains(c) && !reported.Contains(c)).Take(1))
            warnings.Add(new("Other bridge overlays were left as terrain. Review this crossing.", cell - origin));
        foreach (var cell in cells.Where(c => OverlayAt(overlay, c) is int id && id != 255 && !IsBridgeOverlay(id) && !IsOre(id)).Take(1))
            warnings.Add(new("Non-resource overlays were skipped. Review walls and other obstacles.", cell - origin));
        return bridges.ToArray();
    }

    private static bool IsLowBridge(int id) => id is >= 74 and <= 101 or >= 205 and <= 232;
    private static bool IsBridgeOverlay(int id) => IsLowBridge(id) || id is 24 or 25 or 237 or 238;

    private static Vector2I BridgeDirection(int id, int data)
    {
        if (id is 24 or 237 && data == 0) return Vector2I.Down;
        if (id is 25 or 238 && data == 9) return Vector2I.Right;
        if (!IsLowBridge(id) || data != 1) return Vector2I.Zero;
        int piece = id - (id >= 205 ? 205 : 74);
        if (piece is >= 0 and <= 4) return Vector2I.Down;
        if (piece is >= 9 and <= 13) return Vector2I.Right;
        return Vector2I.Zero;
    }

    private static Dictionary<Vector2I, Tile> ReadTiles(byte[] raw)
    {
        var tiles = new Dictionary<Vector2I, Tile>();
        int offset = 0;
        while (raw.Length - offset >= RecordSize)
        {
            var record = raw.AsSpan(offset, RecordSize);
            int x = BinaryPrimitives.ReadInt16LittleEndian(record);
            int y = BinaryPrimitives.ReadInt16LittleEndian(record[2..]);
            if (x == 0 && y == 0) break;
            if (x < 0 || x >= GridSize || y < 0 || y >= GridSize)
                throw BadMap("Red Alert 2 tile coordinates are out of bounds.");
            int id = BinaryPrimitives.ReadUInt16LittleEndian(record[4..]);
            tiles[new(x, y)] = new Tile(id == ushort.MaxValue ? 0 : id, record[8], record[9]);
            offset += RecordSize;
        }
        if (raw.AsSpan(offset).IndexOfAnyExcept((byte)0) >= 0)
            throw BadMap("Incomplete Red Alert 2 tile record.");
        return tiles;
    }

    private static byte[] Pack(Ini ini, string section, int limit, bool lzo, bool required)
    {
        if (!ini.Sections.TryGetValue(section, out var values) || values.Count == 0)
        {
            if (required) throw BadMap("This file has no Red Alert 2 IsoMapPack5 terrain.");
            return Array.Empty<byte>();
        }
        var text = string.Concat(values.OrderBy(v => Integer(v.Key, 1, int.MaxValue)).Select(v => v.Value));
        try { return WestwoodMapCompression.Read(System.Convert.FromBase64String(text), limit, lzo); }
        catch (FormatException e) { throw new InvalidDataException("Invalid Red Alert 2 packed section.", e); }
    }

    private static Rect2I Rectangle(string? text)
    {
        var parts = text?.Split(',');
        if (parts?.Length != 4) throw BadMap("Missing or invalid Red Alert 2 map bounds.");
        return new Rect2I(Integer(parts[0], 0, GridSize), Integer(parts[1], 0, GridSize),
            Integer(parts[2], 1, GridSize), Integer(parts[3], 1, GridSize));
    }

    private static int Integer(string text, int min, int max)
    {
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= min && n <= max) return n;
        throw BadMap("Invalid Red Alert 2 map number.");
    }

    private static InvalidDataException BadMap(string message) => new(message);

    private static Ini ReadIni(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > MaximumFileBytes) throw BadMap("The Red Alert 2 input file is too large.");
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        string text;
        try { text = new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { text = Encoding.Latin1.GetString(bytes); }
        if (text.Contains('\0')) throw BadMap("Choose a loose Red Alert 2 map or theater INI file.");
        return new Ini(text);
    }

    private sealed class Ini
    {
        public Dictionary<string, Dictionary<string, string>> Sections { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Ini(string text)
        {
            Dictionary<string, string>? entries = null;
            using var reader = new StringReader(text.TrimStart('\uFEFF'));
            while (reader.ReadLine() is {} raw)
            {
                var line = raw.Split(';', 2)[0].Trim();
                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    var name = line[1..^1].Trim();
                    if (!Sections.TryGetValue(name, out entries))
                        Sections.Add(name, entries = new(StringComparer.OrdinalIgnoreCase));
                    continue;
                }
                int equals = line.IndexOf('=');
                if (entries != null && equals > 0)
                    entries[line[..equals].Trim()] = line[(equals + 1)..].Trim();
            }
        }

        public string? Find(string section, string key) => Sections.GetValueOrDefault(section)?.GetValueOrDefault(key);
        public bool HasValues(string section) => Sections.TryGetValue(section, out var values) && values.Count != 0;
    }
}
