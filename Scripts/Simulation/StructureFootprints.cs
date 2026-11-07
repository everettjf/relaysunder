// StructureFootprints.cs — 规则 revision 31 的建筑占地：建筑按 Content.Footprint 阻挡整片格子，出口、交货与工程师到达距离从占地边缘起算。
// 学习顺序：Scripts/Core/Content.cs（Footprint、FootprintReach）→ Scripts/Simulation/RuleCapabilities.cs → 当前文件 → Scripts/Simulation/SimulationPathfinding.cs。
// 使用方式：Walkable、FindPath、路线拉直、人群分离与放置检查都经这里询问某格是否被建筑占用；旧规则世界只阻挡中心格，保持历史回放。
// 阅读入口：Occupies、StructureCells、CollectStructureCells、CurrentStructureCells、StructureReach。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

// Before revision 31 a structure blocked exactly one cell, its centre, while its art covered up to a 3×3 block, so
// units drove through walls that were plainly drawn and bases could be packed closer than they looked. Under
// StructureFootprints the drawn footprint is the blocked footprint. Everything that used to measure "at the
// structure" from its centre (production exits, refinery delivery, engineer reach) adds FootprintReach so the
// same interaction still happens at the structure's edge.
public sealed partial class Simulation
{
    /// <summary>新对局的成形占地与建筑通道（0.11 起）：工厂、兵营、矿厂、电厂与雷达使用 Content.ShapedFootprint，
    /// 建筑之间按占地边缘留出通道。旧存档缺省 false，恢复时不能自动启用；游戏线程持有，随快照和哈希保存。</summary>
    public bool ShapedFootprints { get; set; }
    /// <summary>The footprint offsets this world uses for <paramref name="kind"/>.</summary>
    internal System.Collections.Immutable.ImmutableArray<Vector2I> FootprintOf(Kind kind)=>
        Rules.ShapedFootprints?Content.ShapedFootprint(kind):Content.Footprint(kind);
    /// <summary>The cells a structure of <paramref name="kind"/> centred at <paramref name="centre"/> blocks, centre
    /// first. One cell under archived rules.</summary>
    internal IEnumerable<Vector2I> StructureCells(Kind kind,Vector2 centre)
    {
        var c=Cell(centre);
        if(!Rules.StructureFootprints){yield return c;yield break;}
        foreach(var offset in FootprintOf(kind))yield return c+offset;
    }
    /// <summary>Whether <paramref name="building"/> blocks <paramref name="cell"/>. The centre cell is always blocked;
    /// the rest of the footprint only under revision 31.</summary>
    internal bool Occupies(Unit building,Vector2I cell)
    {
        var centre=Cell(building.Position);
        if(centre==cell)return true;
        if(!Rules.StructureFootprints)return false;
        var delta=cell-centre;
        foreach(var offset in FootprintOf(building.Kind))if(offset==delta)return true;
        return false;
    }
    /// <summary>Adds every blocked cell of every live structure to <paramref name="cells"/> in one pass over the
    /// units. Shared by the planner's scratch sets and the crowding snapshot.</summary>
    internal void CollectStructureCells(HashSet<Vector2I> cells)
    {
        foreach(var unit in Units)
            if(unit.Alive&&unit.Building)
                foreach(var cell in StructureCells(unit.Kind,unit.Position))cells.Add(cell);
    }
    // One structure-cell snapshot per tick, shared by movement (Walkable/CanMoveTo), route straightening and
    // crowd separation. Before this each moving unit's CanMoveTo scanned every unit for a blocking structure
    // several times a tick, and the planner and the crowding pass each rebuilt their own set; at a six-way
    // match's 384 units that scan was the second-largest cost of the unit phase.
    //
    // Validity is exact, not approximate. The snapshot exists only while Tick runs (outside a tick every query
    // scans live units, so tests and commands that write Hp or the roster directly between ticks see the
    // truth), and inside a tick it is dropped whenever the roster changes (Spawn, restore, transport, office
    // and engineer transfers all go through UnitRoster.Version) or a structure dies (ApplyDamage, salvage,
    // cancelled construction, elimination call InvalidateStructureCells). Structures never move or change
    // kind, and nothing revives one, so those are the only events that change the set. Diagnostics builds
    // rebuild the set from live units at phase boundaries and throw on any difference (VerifyStructureCells).
    private readonly HashSet<Vector2I> structureCells=new();
    private bool tickStructureCells,structureCellsValid;
    private int structureCellsVersion;
    private void BeginTickStructureCells(){tickStructureCells=true;structureCellsValid=false;}
    private void EndTickStructureCells(){tickStructureCells=false;structureCellsValid=false;}
    internal void InvalidateStructureCells()=>structureCellsValid=false;
    /// <summary>The blocked cells of every live structure, shared for the rest of the tick; null outside a tick, when
    /// callers must scan live units. Rebuilt lazily after an invalidation.</summary>
    internal IReadOnlySet<Vector2I>? CurrentStructureCells()
    {
        if(!tickStructureCells)return null;
        if(!structureCellsValid||structureCellsVersion!=units.Version)
        {
            structureCells.Clear();
            CollectStructureCells(structureCells);
            structureCellsValid=true;structureCellsVersion=units.Version;
        }
        return structureCells;
    }
    /// <summary>The snapshot when a tick is running, otherwise a fresh collection into <paramref name="scratch"/>.</summary>
    internal IReadOnlySet<Vector2I> StructureCellsOrCollect(HashSet<Vector2I> scratch)
    {
        if(CurrentStructureCells() is { } shared)return shared;
        scratch.Clear();
        CollectStructureCells(scratch);
        return scratch;
    }
#if DIAGNOSTICS
    // Every self-test and audit tick checks that the shared snapshot equals what live units say, so a new way
    // for a structure to appear or die that forgets to invalidate fails loudly instead of desynchronising replays.
    private readonly HashSet<Vector2I> verifyStructureCells=new();
    private void VerifyStructureCells(string phase)
    {
        if(CurrentStructureCells() is not { } shared)return;
        verifyStructureCells.Clear();
        CollectStructureCells(verifyStructureCells);
        if(verifyStructureCells.SetEquals(shared))return;
        throw new InvalidOperationException($"Structure-cell snapshot is stale after the {phase} phase at tick {TickIndex}: {shared.Count} cached, {verifyStructureCells.Count} live.");
    }
#endif
    /// <summary>How far the structure's edge lies from its centre along an axis: 0 under archived rules.</summary>
    internal float StructureReach(Kind kind)=>!Rules.StructureFootprints?0:Rules.ShapedFootprints?Content.ShapedMaxReach(kind):Content.FootprintReach(kind);
    /// <summary>How far the edge lies from the anchor along one axis direction; equal to <see cref="StructureReach(Kind)"/>
    /// except under shaped footprints, whose halls reach further on one side than the other.</summary>
    internal float StructureReach(Kind kind,Vector2 direction)=>
        Rules.ShapedFootprints?Content.ShapedReach(kind,new Vector2I((int)MathF.Round(direction.X),(int)MathF.Round(direction.Y))):StructureReach(kind);
    internal float StructureReach(Unit building)=>StructureReach(building.Kind);
    /// <summary>Whether a mobile unit stands inside a structure's footprint, which only happens to a unit that was
    /// there before the structure or that was restored from an older world: it may then step out.</summary>
    internal bool InsideStructure(Unit unit)=>Rules.StructureFootprints&&!unit.Airborne&&!unit.Seaborne&&!Walkable(Cell(unit.Position));
}
