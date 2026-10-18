// StructureFootprints.cs — 规则 revision 31 的建筑占地：建筑按 Content.Footprint 阻挡整片格子，出口、交货与工程师到达距离从占地边缘起算。
// 学习顺序：Scripts/Core/Content.cs（Footprint、FootprintReach）→ Scripts/Simulation/RuleCapabilities.cs → 当前文件 → Scripts/Simulation/SimulationPathfinding.cs。
// 使用方式：Walkable、FindPath、路线拉直、人群分离与放置检查都经这里询问某格是否被建筑占用；旧规则世界只阻挡中心格，保持历史回放。
// 阅读入口：Occupies、StructureCells、CollectStructureCells、StructureReach。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;

namespace SignalFront;

// Before revision 31 a structure blocked exactly one cell, its centre, while its art covered up to a 3×3 block, so
// units drove through walls that were plainly drawn and bases could be packed closer than they looked. Under
// StructureFootprints the drawn footprint is the blocked footprint. Everything that used to measure "at the
// structure" from its centre (production exits, refinery delivery, engineer reach) adds FootprintReach so the
// same interaction still happens at the structure's edge.
public sealed partial class Simulation
{
    /// <summary>The cells a structure of <paramref name="kind"/> centred at <paramref name="centre"/> blocks, centre
    /// first. One cell under archived rules.</summary>
    internal IEnumerable<Vector2I> StructureCells(Kind kind,Vector2 centre)
    {
        var c=Cell(centre);
        if(!Rules.StructureFootprints){yield return c;yield break;}
        foreach(var offset in Content.Footprint(kind))yield return c+offset;
    }
    /// <summary>Whether <paramref name="building"/> blocks <paramref name="cell"/>. The centre cell is always blocked;
    /// the rest of the footprint only under revision 31.</summary>
    internal bool Occupies(Unit building,Vector2I cell)
    {
        var centre=Cell(building.Position);
        if(centre==cell)return true;
        if(!Rules.StructureFootprints)return false;
        var delta=cell-centre;
        foreach(var offset in Content.Footprint(building.Kind))if(offset==delta)return true;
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
    /// <summary>How far the structure's edge lies from its centre along an axis: 0 under archived rules.</summary>
    internal float StructureReach(Kind kind)=>Rules.StructureFootprints?Content.FootprintReach(kind):0;
    internal float StructureReach(Unit building)=>StructureReach(building.Kind);
    /// <summary>Whether a mobile unit stands inside a structure's footprint, which only happens to a unit that was
    /// there before the structure or that was restored from an older world: it may then step out.</summary>
    internal bool InsideStructure(Unit unit)=>Rules.StructureFootprints&&!unit.Airborne&&!unit.Seaborne&&!Walkable(Cell(unit.Position));
}
