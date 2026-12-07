// MapPlayability.cs — 在独立世界中校验草稿，复用模拟地形与高差规则。
// 学习顺序：MapEditorSession.cs → Simulation.HeightStep → 本文件。
// 使用方式：游戏线程按需运行；不推进对局，问题坐标为地图格，警告不阻止海岛图试玩。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public sealed record MapIssue(bool Error, string Message, Vector2I? Cell = null);

public static class MapPlayability
{
    private static readonly Vector2I[] Directions = { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right };
    public static Simulation CreateWorld(CustomMap map, MatchParticipants? participants = null, int credits = 1200)
        => new(participants: participants ?? MatchParticipants.FreeForAll(map.Definition.Players),
            adaptiveParticipantLayout:true, startingCredits:credits, customMap:map, officeGarrisons:true);

    public static List<MapIssue> Check(CustomMap map)
    {
        var issues = new List<MapIssue>();
        try { map.ValidateStructure(); }
        catch (System.IO.InvalidDataException e) { issues.Add(new(true,e.Message)); return issues; }
        var m = map.Definition;
        if (m.Ore.Length == 0) { issues.Add(new(true,GameText.T("Add at least one ore deposit."))); return issues; }
        if (m.Relay == null) { issues.Add(new(true,GameText.T("Place the relay before testing this map."))); return issues; }
        var world = CreateWorld(map);
        foreach (var bridge in m.AuthoredBridges ?? Array.Empty<MapBridgeSpan>())
            if (!world.CanPlaceAuthoredBridge(bridge))
                issues.Add(new(true, GameText.T("Authored bridge needs dry banks and a level deck over water."), bridge.EndA));
        world.PreviewAuthoredBridges();
        var starts = m.Spawns!;
        foreach (var pair in starts.Select((p,i)=>(p,i)))
        {
            var cell = Simulation.Cell(pair.p);
            bool blocked = !world.Terrain(cell);
            // Initial core, two guards and harvester need a clear deployment area.
            for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++)
                blocked |= !world.Terrain(cell+new Vector2I(x,y)) || world.ElevationAt(cell+new Vector2I(x,y)) != world.ElevationAt(cell);
            if (blocked) issues.Add(new(true,GameText.T("Spawn needs a clear, level 5 × 5 area."),cell));
            if (starts.Where((_,i)=>i!=pair.i).Any(p=>p.DistanceTo(pair.p)<8)) issues.Add(new(true,GameText.T("Spawn slots are too close."),cell));
            int space = 0;
            for (int y = -6; y <= 6; y++) for (int x = -6; x <= 6; x++) if (world.Terrain(cell+new Vector2I(x,y))) space++;
            if (space < 100) issues.Add(new(false,GameText.T("Limited room to develop this base."),cell));
        }
        // Flood each region once using the same Terrain/HeightStep predicates as ground movement.
        var regions = new int[m.Width*m.Height]; int region = 0;
        for (int y = 0; y < m.Height; y++) for (int x = 0; x < m.Width; x++)
        {
            var p = new Vector2I(x,y); if (regions[y*m.Width+x]!=0 || !world.Terrain(p)) continue;
            region++; var queue = new Queue<Vector2I>(); queue.Enqueue(p); regions[y*m.Width+x]=region;
            while (queue.TryDequeue(out var c)) foreach (var d in Directions)
            {
                var n = c+d;
                if (!world.Terrain(n) || !world.HeightStep(c,n) || regions[n.Y*m.Width+n.X]!=0) continue;
                regions[n.Y*m.Width+n.X]=region; queue.Enqueue(n);
            }
        }
        int Region(Vector2 p) { var c=Simulation.Cell(p); return c.X<0||c.Y<0||c.X>=m.Width||c.Y>=m.Height?0:regions[c.Y*m.Width+c.X]; }
        foreach (var start in starts)
        {
            int r=Region(start);
            if (!m.Ore.Any(o=>r!=0 && Region(o)==r)) issues.Add(new(false,GameText.T("No ore is reachable on land from this spawn."),Simulation.Cell(start)));
        }
        if (starts.Select(Region).Distinct().Count()>1) issues.Add(new(false,GameText.T("Spawns are separated by water or cliffs; check transport access."),Simulation.Cell(starts[0])));
        foreach (var ore in m.Ore) if (Region(ore)==0 || !starts.Any(s=>Region(s)==Region(ore))) issues.Add(new(false,GameText.T("Ore is blocked or isolated from every spawn."),Simulation.Cell(ore)));
        foreach (var ramp in m.Ramps ?? Array.Empty<Vector2I>())
            if (!world.Terrain(ramp) || !Directions.Any(d=>world.Terrain(ramp+d) && Math.Abs(world.ElevationAt(ramp+d)-world.ElevationAt(ramp))==1))
                issues.Add(new(false,GameText.T("Ramp does not connect adjacent height levels."),ramp));
        if (m.Relay is {} relay && !world.Terrain(Simulation.Cell(relay)))
            issues.Add(new(false,GameText.T("Relay stands on blocked terrain; check capture access."),Simulation.Cell(relay)));
        var unvisitedWater = world.Water.Where(world.SeaWalkable).ToHashSet();
        int seas = 0; Vector2I firstSea = default;
        while (unvisitedWater.Count > 0)
        {
            var seed = unvisitedWater.First(); if (seas == 0) firstSea = seed; seas++;
            var queue = new Queue<Vector2I>(); queue.Enqueue(seed); unvisitedWater.Remove(seed);
            while (queue.TryDequeue(out var p)) foreach (var d in Directions) if (unvisitedWater.Remove(p+d)) queue.Enqueue(p+d);
        }
        if (seas > 1) issues.Add(new(false,GameText.T("Water is split into separate regions; test shipyard and naval access."),firstSea));
        var distances=starts.Select(s=>m.Ore.Min(o=>o.DistanceTo(s))).ToArray();
        if (distances.Max()-distances.Min()>5) issues.Add(new(false,GameText.T("Nearest ore distances differ by more than five tiles.")));
        // Vehicles have a .85 tile body radius. Narrow passages are legal in the current cell-based
        // movement rules, but can cause traffic; this is a clearance advisory, not a different path rule.
        var narrow = (m.Ramps ?? Array.Empty<Vector2I>()).FirstOrDefault(p=>world.Terrain(p) &&
            ((!world.Terrain(p+Vector2I.Left)&&!world.Terrain(p+Vector2I.Right)) || (!world.Terrain(p+Vector2I.Up)&&!world.Terrain(p+Vector2I.Down))));
        if (narrow != default) issues.Add(new(false,GameText.T("Narrow ramp: test vehicle traffic with .85 tile body radius."),narrow));
        return issues;
    }
}
