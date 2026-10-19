// NavalMovement.cs — 定义海面可通行性、岸线与海军接近目标位置。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：CanMoveTo。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：定义海面可通行性、岸线与海军接近目标位置；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.HashSet<Vector2I> Water=new();
    public bool SeaWalkable(Vector2I point)=>Water.Contains(point)&&!Rocks.Contains(point);
    private static readonly Vector2I[] ShorelineDirections={Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right};
    public bool Shoreline(Vector2I point)
    {
        if(!Terrain(point))return false;
        foreach(var d in ShorelineDirections)if(SeaWalkable(point+d))return true;
        return false;
    }
    public bool CanMoveTo(Unit unit,Vector2 point)
        =>CanMoveTo(unit,point,null);
    // ResolveCrowding supplies its game-thread phase snapshot; layer/height rules
    // stay shared with live movement and command validation.
    private bool CanMoveTo(Unit unit,Vector2 point,System.Collections.Generic.IReadOnlySet<Vector2I>? buildingCells)
        =>unit.Airborne?InAirBounds(point)
        :unit.Seaborne?SeaWalkable(Cell(point))
        // Revision 31: a unit caught inside a footprint (it stood there before the structure, or came from an
        // older world) may move within its own cell on the way out; it can never enter another blocked cell.
        :(Walkable(Cell(point),buildingCells)||Rules.StructureFootprints&&Cell(point)==Cell(unit.Position)&&Terrain(Cell(point)))&&HeightStep(Cell(unit.Position),Cell(point));
    public Vector2 SeaApproach(Vector2 goal,Vector2 from)
    {
        var cell=Cell(goal);
        // Construction refreshes existing movement goals for the whole fleet. An exact,
        // traversable water cell is the unique zero-distance winner; do not rescan the sea.
        // Fractional, blocked and land goals retain the distance/from/X/Y tie breakers.
        if(goal==(Vector2)cell&&SeaWalkable(cell))return goal;
        return Water.Where(SeaWalkable).OrderBy(p=>((Vector2)p).DistanceSquaredTo(goal))
            .ThenBy(p=>((Vector2)p).DistanceSquaredTo(from)).ThenBy(p=>p.X).ThenBy(p=>p.Y)
            .Select(p=>(Vector2)p).FirstOrDefault(from);
    }
}
