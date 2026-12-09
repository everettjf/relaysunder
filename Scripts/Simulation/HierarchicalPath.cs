// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// HierarchicalPath.cs — optional two-level routing for long land orders.
// Read SimulationPathfinding for normal A*, waypoint smoothing and movement budgets.
// Game-thread searches connect sampled cluster boundaries with walkable local routes.
using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

public sealed partial class Simulation
{
    public const int HpaClusterSize = 12, HpaEntranceSpacing = 4, HpaMinDistance = 18;
    public static bool HierarchicalPaths;
    public long HpaSearches { get; private set; }
    public long HpaAbstractExpansions { get; private set; }
    public long HpaLocalSearches { get; private set; }
    public long HpaFallbacks { get; private set; }
    public string HpaLastFallback = "";

    private readonly HashSet<Vector2I> routeBlockerScratch = new();
    private readonly HashSet<Vector2I> routeBlockers = new();
    private readonly HashSet<Vector2I> routeWater = new();
    private readonly Dictionary<Vector2I, List<Vector2I>> exitsByCluster = new();
    private readonly Dictionary<Vector2I, List<Vector2I>> crossBoundary = new();
    private readonly Dictionary<Vector2I, LocalReach> reachByEntrance = new();
    private int routeRocks = -1, routeBridges = -1;
    private byte[] routeElevation = Array.Empty<byte>();
    private bool[] routeRamps = Array.Empty<bool>();

    // A local predecessor tree can answer all portal-pair queries from one entry.
    // Store offsets within its cluster so the cache scales with explored clusters.
    private sealed class LocalReach
    {
        internal readonly int[] Parent = new int[HpaClusterSize * HpaClusterSize];
        internal readonly int[] Steps = new int[HpaClusterSize * HpaClusterSize];
        internal LocalReach() => Array.Fill(Parent, -1);
    }

    private static Vector2I ClusterOf(Vector2I cell) => cell / HpaClusterSize;
    private static int LocalOffset(Vector2I cell) => cell.Y % HpaClusterSize * HpaClusterSize + cell.X % HpaClusterSize;
    private static int GridDistance(Vector2I a, Vector2I b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private void PrepareRouteClusters()
    {
        var live = StructureCellsOrCollect(routeBlockerScratch);
        if (Rocks.Version == routeRocks && BridgeEpoch == routeBridges &&
            routeBlockers.SetEquals(live) && routeWater.SetEquals(Water) &&
            Elevation.AsSpan().SequenceEqual(routeElevation) && RampCell.AsSpan().SequenceEqual(routeRamps)) return;

        routeRocks = Rocks.Version;
        routeBridges = BridgeEpoch;
        routeBlockers.Clear();
        routeBlockers.UnionWith(live);
        routeWater.Clear();
        routeWater.UnionWith(Water);
        routeElevation = (byte[])Elevation.Clone();
        routeRamps = (bool[])RampCell.Clone();
        reachByEntrance.Clear();
        exitsByCluster.Clear();
        crossBoundary.Clear();

        for (int x = HpaClusterSize; x < Width; x += HpaClusterSize)
            for (int y = 0; y < Height; y++)
                ConsiderCrossing(new(x - 1, y), Vector2I.Right, Vector2I.Down, y);
        for (int y = HpaClusterSize; y < Height; y += HpaClusterSize)
            for (int x = 0; x < Width; x++)
                ConsiderCrossing(new(x, y - 1), Vector2I.Down, Vector2I.Right, x);
    }

    private bool CrossingOpen(Vector2I cell, Vector2I next) =>
        Walkable(cell, routeBlockers) && Walkable(next, routeBlockers) && HeightStep(cell, next);

    private void ConsiderCrossing(Vector2I cell, Vector2I across, Vector2I along, int offset)
    {
        var adjacent = cell + across;
        if (!CrossingOpen(cell, adjacent)) return;
        if (offset % HpaEntranceSpacing != 0 && offset % HpaClusterSize != HpaClusterSize - 1 &&
            CrossingOpen(cell - along, adjacent - along) && CrossingOpen(cell + along, adjacent + along)) return;
        Link(cell, adjacent);
        Link(adjacent, cell);

        void Link(Vector2I entry, Vector2I exit)
        {
            if (!crossBoundary.TryGetValue(entry, out var links))
            {
                crossBoundary.Add(entry, links = new());
                var cluster = ClusterOf(entry);
                if (!exitsByCluster.TryGetValue(cluster, out var exits)) exitsByCluster.Add(cluster, exits = new());
                exits.Add(entry);
            }
            links.Add(exit);
        }
    }

    private LocalReach ExploreCluster(Vector2I start)
    {
        if (reachByEntrance.TryGetValue(start, out var cached)) return cached;
        HpaLocalSearches++;
        var tree = new LocalReach();
        var cluster = ClusterOf(start);
        var pending = new Queue<Vector2I>();
        pending.Enqueue(start);
        tree.Parent[LocalOffset(start)] = LocalOffset(start);
        while (pending.TryDequeue(out var here))
        {
            int parent = LocalOffset(here);
            foreach (var dir in PathDirections)
            {
                var next = here + dir;
                if (!Walkable(next, routeBlockers) || ClusterOf(next) != cluster || !HeightStep(here, next)) continue;
                int index = LocalOffset(next);
                if (tree.Parent[index] >= 0) continue;
                tree.Parent[index] = parent;
                tree.Steps[index] = tree.Steps[parent] + 1;
                pending.Enqueue(next);
            }
        }
        if (crossBoundary.ContainsKey(start)) reachByEntrance.Add(start, tree);
        return tree;
    }

    public List<Vector2> FindPathSmart(Vector2 from, Vector2 to, bool sea = false, Vector2I? excluded = null) =>
        HierarchicalPaths && !sea && !excluded.HasValue && GridDistance(Cell(from), Cell(to)) >= HpaMinDistance
            ? FindPathHierarchical(from, to, out _) : FindPath(from, to, sea, excluded);

    private List<Vector2> PlanPath(Vector2 from, Vector2 goal) => FindPathSmart(from, goal);

    public List<Vector2> FindPathHierarchical(Vector2 from, Vector2 to, out bool hierarchical)
    {
        hierarchical = false;
        var start = Cell(from);
        var goal = Cell(to);
        if (!Terrain(start) || !Walkable(goal) || ClusterOf(start) == ClusterOf(goal))
        {
            HpaLastFallback = ClusterOf(start) == ClusterOf(goal) ? "same-cluster" : "blocked";
            return FindPath(from, to);
        }

        PrepareRouteClusters();
        HpaSearches++;
        HpaLastFallback = "";
        var cost = new Dictionary<Vector2I, int> { [start] = 0 };
        var previous = new Dictionary<Vector2I, Vector2I>();
        var frontier = new PriorityQueue<Vector2I, (int Score, int Tie)>();
        int sequence = 0;
        var closed = new HashSet<Vector2I>();
        frontier.Enqueue(start, (GridDistance(start, goal), sequence++));
        while (frontier.TryDequeue(out var entry, out _))
        {
            if (!closed.Add(entry)) continue;
            if (entry == goal)
            {
                var path = RebuildClusterPath(start, goal, previous);
                hierarchical = true;
                if (EightWayRoutes) SmoothPath(path, false);
                return path;
            }
            HpaAbstractExpansions++;
            if (crossBoundary.TryGetValue(entry, out var neighbors))
                foreach (var neighbor in neighbors) Relax(entry, neighbor, 1);
            var cluster = ClusterOf(entry);
            var local = ExploreCluster(entry);
            if (cluster == ClusterOf(goal) && local.Parent[LocalOffset(goal)] >= 0)
                Relax(entry, goal, local.Steps[LocalOffset(goal)]);
            if (!exitsByCluster.TryGetValue(cluster, out var portals)) continue;
            foreach (var portal in portals)
            {
                int index = LocalOffset(portal);
                if (portal != entry && local.Parent[index] >= 0) Relax(entry, portal, local.Steps[index]);
            }
        }

        HpaFallbacks++;
        HpaLastFallback = "no-route";
        return FindPath(from, to);

        void Relax(Vector2I entry, Vector2I next, int steps)
        {
            int proposal = cost[entry] + steps;
            if (cost.TryGetValue(next, out int known) && known <= proposal) return;
            cost[next] = proposal;
            previous[next] = entry;
            frontier.Enqueue(next, (proposal + GridDistance(next, goal), sequence++));
        }
    }

    private List<Vector2> RebuildClusterPath(Vector2I start, Vector2I goal, Dictionary<Vector2I, Vector2I> previous)
    {
        var reverse = new List<Vector2>();
        for (var end = goal; end != start; end = previous[end])
        {
            var begin = previous[end];
            if (ClusterOf(begin) != ClusterOf(end)) { reverse.Add(end); continue; }
            var origin = ClusterOf(begin) * HpaClusterSize;
            var local = ExploreCluster(begin);
            for (int index = LocalOffset(end); index != LocalOffset(begin); index = local.Parent[index])
                reverse.Add(origin + new Vector2I(index % HpaClusterSize, index / HpaClusterSize));
        }
        reverse.Reverse();
        return reverse;
    }
}
