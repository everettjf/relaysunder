// CustomMap.cs — 自定义地图的版本化设计数据及结构校验，不持有运行中的世界。
// 学习顺序：Core/Maps.cs → 本文件 → Application/MapEditing/MapEditorSession.cs。
// 使用方式：跨编辑、试玩和快照边界必须 DeepCopy；结构合法的草稿仍需试玩校验。
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SignalFront;

/// <summary>自定义地图身份与完整内容。数组归该实例所有；不得与实时模拟共享。</summary>
public sealed record CustomMap(int FormatVersion, string Id, MapDefinition Definition)
{
    public CustomMap DeepCopy() => this with { Definition = Copy(Definition) };

    public static MapDefinition Copy(MapDefinition m) => m with
    {
        Rocks = m.Rocks.ToArray(), Ore = m.Ore.ToArray(), Water = m.Water?.ToArray(),
        Plateaus = m.Plateaus?.ToArray(), Ramps = m.Ramps?.ToArray(), Wetlands = m.Wetlands?.ToArray(),
        Spawns = m.Spawns?.ToArray(), Landscape = m.Landscape?.ToArray(),
        Roads = m.Roads?.Select(r => r.ToArray()).ToArray(),
        AuthoredBridges = m.AuthoredBridges?.ToArray()
    };

    public static CustomMap FromTemplate(MapDefinition map)
    {
        var spawns = map.Spawns?.ToArray() ?? new[] { map.PlayerStart ?? new Vector2(2,10), map.EnemyStart ?? new Vector2(21,10) };
        return new(1, Guid.NewGuid().ToString("N"), Copy(map) with
        {
            Name = map.Name + " (custom)", Spawns = spawns, Players = spawns.Length,
            PlayerStart = spawns[0], EnemyStart = spawns[1], Relay = map.Relay ?? new Vector2(12,10)
        });
    }

    public static CustomMap Blank(int width = 96, int height = 72, int players = 2)
    {
        if (width < 32 || height < 32 || width > 320 || height > 320 || players < 2 || players > 6)
            throw new ArgumentOutOfRangeException(nameof(width));
        var center = new Vector2(width / 2f, height / 2f);
        var spawns = Enumerable.Range(0, players).Select(i => center + Vector2.FromAngle(Mathf.Pi + Mathf.Tau * i / players) * Math.Min(width,height) * .32f).ToArray();
        return new(1, Guid.NewGuid().ToString("N"), new MapDefinition("Untitled map", "", Array.Empty<Vector2I>(),
            spawns.Select(p => p + (center-p).Normalized()*7).ToArray(), "594b43", "615249",
            Width:width, Height:height, PlayerStart:spawns[0], EnemyStart:spawns[1], Relay:center,
            Spawns:spawns, Players:players));
    }

    /// <summary>固定字段顺序的地图内容哈希；只用于新自定义世界，不改变内置历史回放。</summary>
    public ulong ContentHash()
    {
        ulong hash = 14695981039346656037UL;
        void Mix(long value) { unchecked { hash ^= (ulong)value; hash *= 1099511628211UL; } }
        void Text(string text) { foreach (char c in text) Mix(c); Mix(0); }
        void Point(Vector2 p) { Mix(BitConverter.SingleToInt32Bits(p.X)); Mix(BitConverter.SingleToInt32Bits(p.Y)); }
        void Cells(Vector2I[]? cells) { Mix(cells?.Length ?? -1); foreach (var c in cells ?? Array.Empty<Vector2I>()) { Mix(c.X); Mix(c.Y); } }
        var m = Definition;
        Mix(FormatVersion); Text(Id); Text(m.Name); Text(m.Description); Mix(m.Width); Mix(m.Height); Mix(m.Players); Mix((int)m.Style); Mix(m.LayoutRevision);
        Text(m.GroundA); Text(m.GroundB); Cells(m.Rocks); Cells(m.Water); Cells(m.Wetlands); Cells(m.Ramps);
        foreach (var p in m.Ore) Point(p); Mix(-2);
        foreach (var p in m.Spawns!) Point(p); Mix(-3);
        Mix(m.Relay.HasValue ? 1 : 0); if (m.Relay is {} relay) Point(relay);
        foreach (var p in m.Plateaus ?? Array.Empty<Plateau>()) { Mix(p.X); Mix(p.Y); Mix(p.Width); Mix(p.Height); Mix(p.Level); } Mix(-4);
        foreach (var o in m.Landscape ?? Array.Empty<LandscapeObject>()) { Mix((int)o.Kind); Point(o.Position); Mix(o.Footprint.X); Mix(o.Footprint.Y); Mix(o.Height); Mix(o.Variant); } Mix(-5);
        foreach (var road in m.Roads ?? Array.Empty<Vector2[]>()) { Mix(road.Length); foreach (var p in road) Point(p); }
        if (m.AuthoredBridges is {} bridges)
        {
            Mix(-6);
            Mix(bridges.Length);
            foreach (var bridge in bridges)
            {
                Mix(bridge.EndA.X); Mix(bridge.EndA.Y);
                Mix(bridge.EndB.X); Mix(bridge.EndB.Y);
            }
        }
        return hash;
    }

    /// <summary>文件边界的有界结构检查；允许不可玩的草稿，但拒绝越界、非有限数和未知格式。</summary>
    public void ValidateStructure()
    {
        void Require(bool ok, string message) { if (!ok) throw new InvalidDataException(message); }
        Require(FormatVersion == 1 && Guid.TryParseExact(Id,"N",out _), "Unsupported custom map identity or version.");
        var m = Definition;
        Require(m != null, "Missing map definition.");
        // Up to 320 on either side: the six-seat Hexfall Continent is a 300 x 300 square, and it is a template too.
        Require(m!.Width is >= 24 and <= 320 && m.Height is >= 20 and <= 320 && m.Players is >= 2 and <= 6, "Invalid map dimensions or players.");
        Require(m.Name != null && m.Name.Length is > 0 and <= 100 && m.Description != null && m.Description.Length <= 2000, "Invalid map text.");
        Require(Enum.IsDefined(m.Style) && m.LayoutRevision is >= 0 and <= 3, "Invalid terrain style or layout revision.");
        bool Color(string s) => s != null && (s.Length == 6 || s.Length == 8) && s.All(Uri.IsHexDigit);
        Require(Color(m.GroundA) && Color(m.GroundB), "Invalid ground colors.");
        bool Point(Vector2 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && p.X >= 0 && p.Y >= 0 && p.X < m.Width-.5f && p.Y < m.Height-.5f;
        bool Cell(Vector2I p) => p.X >= 0 && p.Y >= 0 && p.X < m.Width-.5f && p.Y < m.Height-.5f;
        void Cells(Vector2I[]? a) => Require(a == null || a.Length <= m.Width*m.Height && a.All(Cell), "Invalid terrain cells.");
        Require(m.Rocks != null && m.Ore != null && m.Ore.Length <= 64 && m.Ore.All(Point), "Invalid resources.");
        Cells(m.Rocks); Cells(m.Water); Cells(m.Wetlands); Cells(m.Ramps);
        Require(m.Spawns != null && m.Spawns.Length == m.Players && m.Spawns.All(Point), "Invalid spawn slots.");
        Require((m.PlayerStart == null || Point(m.PlayerStart.Value)) && (m.EnemyStart == null || Point(m.EnemyStart.Value)) && (m.Relay == null || Point(m.Relay.Value)), "Invalid map marker.");
        Require(m.Plateaus == null || m.Plateaus.Length <= m.Width*m.Height && m.Plateaus.All(p => p != null && p.X >= 0 && p.Y >= 0 && p.Width > 0 && p.Height > 0 && (long)p.X+p.Width <= m.Width && (long)p.Y+p.Height <= m.Height && p.Level is >= 1 and <= 3), "Invalid plateaus.");
        Require(m.Landscape == null || m.Landscape.Length <= 20000 && m.Landscape.All(o => o != null && Enum.IsDefined(o.Kind) && Point(o.Position) && o.Footprint.X is >= 1 and <= 32 && o.Footprint.Y is >= 1 and <= 32 && o.Position.X+o.Footprint.X <= m.Width && o.Position.Y+o.Footprint.Y <= m.Height && o.Height is >= 0 and <= 64 && o.Variant is >= 0 and <= 100), "Invalid landscape.");
        Require(m.Roads == null || m.Roads.Length <= 2000 && m.Roads.All(r => r != null && r.Length <= 2000 && r.All(Point)), "Invalid roads.");
        if (m.AuthoredBridges is {} bridges)
        {
            Require(bridges.Length <= MapBridgeSpan.MaximumCount, "Too many authored bridges.");
            var deck = new HashSet<Vector2I>();
            foreach (var bridge in bridges)
            {
                Require(bridge != null && Cell(bridge.EndA) && Cell(bridge.EndB) && bridge.IsStraightSpan(), "Invalid authored bridge span.");
                Require(bridge!.Deck().All(deck.Add), "Authored bridges overlap.");
            }
            Require(bridges.All(bridge => !deck.Contains(bridge.EndA) && !deck.Contains(bridge.EndB)), "A bridge endpoint is on another bridge.");
        }
    }
}
