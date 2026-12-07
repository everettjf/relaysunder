// MapEditorSession.cs — 编辑草稿、笔画事务、对称绘制和有界撤销历史。
// 学习顺序：Core/Maps/CustomMap.cs → 本文件 → Presentation/MapEditor。
// 使用方式：游戏线程独占；Begin/Commit 包围一次手势，Export 深复制用于存储或试玩。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public enum MapBrush { Select, Rock, Water, Wetland, Height, Ramp, Erase, Ore, Spawn, Relay }
public enum MapSymmetry { None, Horizontal, Vertical, Rotate180 }

public sealed class MapEditorSession
{
    private readonly List<CustomMap> undo = new(), redo = new();
    private CustomMap? before;
    public CustomMap Document { get; private set; }
    public int Revision { get; private set; }
    public bool Dirty { get; private set; }
    public bool CanUndo => undo.Count > 0;
    public bool CanRedo => redo.Count > 0;
    public event Action? Changed;
    public MapEditorSession(CustomMap document, bool dirty = false)
    {
        document.ValidateStructure();
        Document = document.DeepCopy();
        Dirty = dirty;
    }
    public CustomMap Export() => Document.DeepCopy();
    public void MarkSaved() { Dirty = false; }
    public void Begin() { before ??= Export(); }
    public void Commit()
    {
        if (before == null) return;
        undo.Add(before); if (undo.Count > 40) undo.RemoveAt(0);
        before = null; redo.Clear(); Dirty = true; Revision++; Changed?.Invoke();
    }
    public void Undo()
    {
        Commit(); if (!CanUndo) return;
        redo.Add(Export()); Document = undo[^1]; undo.RemoveAt(undo.Count-1); Notify();
    }
    public void Redo()
    {
        if (!CanRedo) return;
        undo.Add(Export()); Document = redo[^1]; redo.RemoveAt(redo.Count-1); Notify();
    }
    private void Notify() { Dirty = true; Revision++; Changed?.Invoke(); }
    public void UpdateProperties(string name, string description, TerrainStyle style)
    {
        Begin(); Document = Document with { Definition = Document.Definition with { Name = name, Description = description, Style = style } }; Commit();
    }
    /// <summary>游戏线程应用已预览提案；版本变化拒绝覆盖，整份地图作为一个可撤销事务。</summary>
    public bool ApplyProposal(CustomMap proposal, int expectedRevision)
    {
        if (Revision != expectedRevision || proposal.Id != Document.Id) return false;
        proposal.ValidateStructure();
        var copy=proposal.DeepCopy();
        Begin();Document=copy;Commit();return true;
    }

    public void SetPlayers(int count)
    {
        if (count < 2 || count > 6 || count == Document.Definition.Players) return;
        Begin(); var m = Document.Definition;
        var center = new Vector2(m.Width/2f,m.Height/2f);
        var defaults = Enumerable.Range(0,count).Select(i=>center+Vector2.FromAngle(Mathf.Pi+Mathf.Tau*i/count)*Math.Min(m.Width,m.Height)*.32f).ToArray();
        var spawns = Enumerable.Range(0,count).Select(i => i < m.Spawns!.Length ? m.Spawns[i] : defaults[i]).ToArray();
        Document = Document with { Definition = m with { Players = count, Spawns = spawns, PlayerStart = spawns[0], EnemyStart = spawns[1] } }; Commit();
    }
    public IEnumerable<Vector2I> Reflections(Vector2I p, MapSymmetry symmetry)
    {
        yield return p; var m = Document.Definition;
        var other = symmetry switch
        {
            MapSymmetry.Horizontal => new Vector2I(m.Width-1-p.X,p.Y),
            MapSymmetry.Vertical => new Vector2I(p.X,m.Height-1-p.Y),
            MapSymmetry.Rotate180 => new Vector2I(m.Width-1-p.X,m.Height-1-p.Y), _ => p
        };
        if (other != p) yield return other;
    }
    /// <summary>整数格地形操作；高度转换成不重叠的行段，降低后续保存和撤销开销。</summary>
    public void Paint(Vector2I from, Vector2I to, MapBrush brush, int size, int level, MapSymmetry symmetry, bool rectangle, int spawnSlot = 0)
    {
        if (brush == MapBrush.Select) return;
        Begin(); var m = Document.Definition;
        bool Inside(Vector2I p) => p.X >= 0 && p.Y >= 0 && p.X < m.Width && p.Y < m.Height;
        if (!Inside(to)) return;
        if (brush is MapBrush.Spawn or MapBrush.Relay or MapBrush.Ore)
        {
            if (brush == MapBrush.Spawn)
            {
                var starts = m.Spawns!.ToArray(); starts[Math.Clamp(spawnSlot,0,starts.Length-1)] = to;
                m = m with { Spawns = starts, PlayerStart = starts[0], EnemyStart = starts[1] };
            }
            else if (brush == MapBrush.Relay) m = m with { Relay = to };
            else m = m with { Ore = m.Ore.Concat(Reflections(to,symmetry).Select(p => (Vector2)p)).Distinct().Take(64).ToArray() };
            Document = Document with { Definition = m }; Revision++; return;
        }
        var cells = new HashSet<Vector2I>();
        int left = rectangle ? Math.Min(from.X,to.X) : to.X-size/2;
        int top = rectangle ? Math.Min(from.Y,to.Y) : to.Y-size/2;
        int right = rectangle ? Math.Max(from.X,to.X) : left+size-1;
        int bottom = rectangle ? Math.Max(from.Y,to.Y) : top+size-1;
        for (int y = top; y <= bottom; y++) for (int x = left; x <= right; x++)
            foreach (var p in Reflections(new(x,y),symmetry)) if (Inside(p)) cells.Add(p);
        var rocks = m.Rocks.ToHashSet(); var water = (m.Water ?? Array.Empty<Vector2I>()).ToHashSet();
        var wet = (m.Wetlands ?? Array.Empty<Vector2I>()).ToHashSet(); var ramps = (m.Ramps ?? Array.Empty<Vector2I>()).ToHashSet();
        foreach (var p in cells)
        {
            if (brush is MapBrush.Erase or MapBrush.Water or MapBrush.Rock) { rocks.Remove(p); water.Remove(p); wet.Remove(p); ramps.Remove(p); }
            if (brush == MapBrush.Rock) rocks.Add(p);
            if (brush == MapBrush.Water) water.Add(p);
            if (brush == MapBrush.Wetland) { water.Remove(p); rocks.Remove(p); wet.Add(p); }
            if (brush == MapBrush.Ramp) { rocks.Remove(p); water.Remove(p); ramps.Add(p); }
        }
        var plateaus = m.Plateaus;
        if (brush is MapBrush.Height or MapBrush.Erase)
        {
            var heights = new byte[m.Width*m.Height];
            foreach (var p in m.Plateaus ?? Array.Empty<Plateau>())
                for (int y = p.Y; y < p.Y+p.Height; y++) for (int x = p.X; x < p.X+p.Width; x++) heights[y*m.Width+x] = (byte)Math.Max(heights[y*m.Width+x],p.Level);
            foreach (var p in cells) heights[p.Y*m.Width+p.X] = (byte)(brush == MapBrush.Erase ? 0 : Math.Clamp(level,0,3));
            var spans = new List<Plateau>();
            for (int y = 0; y < m.Height; y++) for (int x = 0; x < m.Width;)
            {
                int start = x, h = heights[y*m.Width+x++];
                while (x < m.Width && heights[y*m.Width+x] == h) x++;
                if (h > 0) spans.Add(new(start,y,x-start,1,h));
            }
            plateaus = spans.ToArray();
        }
        Vector2I[] Sorted(HashSet<Vector2I> set) => set.OrderBy(p=>p.Y).ThenBy(p=>p.X).ToArray();
        m = m with { Rocks = Sorted(rocks), Water = Sorted(water), Wetlands = Sorted(wet), Ramps = Sorted(ramps), Plateaus = plateaus };
        if (brush == MapBrush.Erase) m = m with { Ore = m.Ore.Where(p => !cells.Contains(new((int)MathF.Round(p.X),(int)MathF.Round(p.Y)))).ToArray(), Relay = m.Relay is {} r && cells.Contains(new((int)MathF.Round(r.X),(int)MathF.Round(r.Y))) ? null : m.Relay };
        if (brush == MapBrush.Erase && m.AuthoredBridges is {} bridges)
            m = m with { AuthoredBridges = bridges.Where(bridge =>
                !cells.Contains(bridge.EndA) && !cells.Contains(bridge.EndB) && !bridge.Deck().Any(cells.Contains)).ToArray() };
        Document = Document with { Definition = m }; Revision++;
    }
    public void MoveOre(int index, Vector2I cell)
    {
        var m = Document.Definition;
        if (index < 0 || index >= m.Ore.Length || cell.X < 0 || cell.Y < 0 || cell.X >= m.Width || cell.Y >= m.Height) return;
        Begin(); var ore = m.Ore.ToArray(); ore[index] = cell;
        Document = Document with { Definition = m with { Ore = ore } }; Revision++;
    }
}
