// RedAlert2Terrain.cs — 将剧场 INI 和用户选择的 TMP 地形头转换成导入所需的通行信息。
// 学习顺序：RedAlert2MapImport.cs → ReadTheater → ReadTileHeader。
// 使用方式：按剧场编号配对文件。只读取图块头，位图与源文件路径不会进入地图草稿。
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace SignalFront;

internal static partial class RedAlert2MapImport
{
    private enum ImportedTerrain { Ground, Water, Rock, Ramp }

    private readonly record struct TileEntry(ImportedTerrain Fallback, bool Shore, ImportedTerrain?[]? SubTiles);

    private sealed class TheaterTiles(List<TileEntry> tiles, bool hasIni)
    {
        public (ImportedTerrain Terrain, string? Review) Classify(Tile tile)
        {
            if (tile.Id >= tiles.Count)
                return (ImportedTerrain.Ground, hasIni ? "Unknown tile in the selected theater INI. Check this cell." : null);
            var entry = tiles[tile.Id];
            if (entry.Fallback == ImportedTerrain.Water) return (ImportedTerrain.Water, null);
            if (entry.SubTiles != null)
            {
                if (tile.SubTile < entry.SubTiles.Length && entry.SubTiles[tile.SubTile] is {} terrain)
                    return (terrain, null);
                return (entry.Fallback, "The selected terrain file has no matching subtile. Check this cell.");
            }
            return (entry.Fallback, entry.Shore ? "Select the matching shoreline tile file to refine this cell." : null);
        }
    }

    internal static bool IsTerrainTileFile(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".tem" or ".sno" or ".urb" or ".ubn" or ".lun" or ".des";

    private static TheaterTiles ReadTheater(string theaterName, Ini? ini, IReadOnlyList<string> paths)
    {
        var tiles = new List<TileEntry>();
        if (ini == null)
        {
            if (paths.Count > 0) throw BadMap("Select a theater INI with the terrain tile files.");
            return new(tiles, false);
        }

        string suffix = theaterName switch
        {
            "SNOW" => ".sno", "URBAN" => ".urb", "NEWURBAN" => ".ubn",
            "LUNAR" => ".lun", "DESERT" => ".des", _ => ".tem"
        };
        var selected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in paths)
        {
            if (!Path.GetExtension(path).Equals(suffix, StringComparison.OrdinalIgnoreCase))
                throw BadMap("A selected terrain tile file belongs to a different theater.");
            if (!selected.TryAdd(Path.GetFileName(path), path))
                throw BadMap("Select only one copy of each terrain tile file.");
        }

        int Set(string name) => ini.Find("General", name) is {} value ? Integer(value, -1, 9999) : -1;
        int water = Set("WaterSet"), shore = Set("ShorePieces"), ramp = Set("RampBase"), smooth = Set("RampSmooth");
        for (int set = 0; set < 10000; set++)
        {
            string section = "TileSet" + set.ToString("D4", CultureInfo.InvariantCulture);
            var value = ini.Find(section, "TilesInSet");
            if (value == null) break;
            int count = Integer(value, 0, ushort.MaxValue - tiles.Count);
            string? name = ini.Find(section, "FileName");
            var fallback = set == water ? ImportedTerrain.Water : set == ramp || set == smooth ? ImportedTerrain.Ramp : ImportedTerrain.Ground;
            for (int ordinal = 1; ordinal <= count; ordinal++)
            {
                ImportedTerrain?[]? metadata = null;
                if (name != null && selected.Remove(name + ordinal.ToString("D2", CultureInfo.InvariantCulture) + suffix, out string? path))
                    metadata = ReadTileHeader(path);
                tiles.Add(new(fallback, set == shore, metadata));
            }
        }

        if (tiles.Count == 0) throw BadMap("Choose the matching Red Alert 2 theater INI with tile sets.");
        if (selected.Count > 0) throw BadMap("A selected terrain tile file does not match the theater INI.");
        return new(tiles, true);
    }

    private static ImportedTerrain?[] ReadTileHeader(string path)
    {
        using var stream = File.OpenRead(path);
        Span<byte> header = stackalloc byte[16];
        if (stream.Length < header.Length || stream.Length > MaximumFileBytes)
            throw BadMap("Invalid Red Alert 2 terrain tile header.");
        stream.ReadExactly(header);
        int width = BinaryPrimitives.ReadInt32LittleEndian(header);
        int height = BinaryPrimitives.ReadInt32LittleEndian(header[4..]);
        int pixels = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
        int half = BinaryPrimitives.ReadInt32LittleEndian(header[12..]);
        long count = (long)width * height;
        if (width <= 0 || height <= 0 || count > 256 || pixels != 60 || half != 30 ||
            stream.Length < header.Length + count * sizeof(int))
            throw BadMap("Invalid Red Alert 2 terrain tile header.");

        var offsets = new byte[(int)count * sizeof(int)];
        stream.ReadExactly(offsets);
        var result = new ImportedTerrain?[(int)count];
        // The indexed image header stores land type and ramp direction after
        // nine 32-bit geometry fields, flags and the image height byte.
        for (int index = 0; index < result.Length; index++)
        {
            int offset = BinaryPrimitives.ReadInt32LittleEndian(offsets.AsSpan(index * sizeof(int)));
            if (offset == 0) continue;
            if (offset < header.Length + offsets.Length || offset + 43L > stream.Length)
                throw BadMap("Invalid Red Alert 2 terrain subtile offset.");
            stream.Position = offset + 41L;
            int land = stream.ReadByte(), ramp = stream.ReadByte();
            result[index] = land switch
            {
                9 => ImportedTerrain.Water,
                7 or 8 or 15 => ImportedTerrain.Rock,
                _ when ramp > 0 => ImportedTerrain.Ramp,
                _ => ImportedTerrain.Ground
            };
        }
        return result;
    }
}
