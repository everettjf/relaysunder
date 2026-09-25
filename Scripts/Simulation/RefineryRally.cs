// RefineryRally.cs — 校验炼矿厂集结点并关联可达矿藏。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：RefineryCanReach、RefineryRallyOre、SetRefineryRally。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：校验炼矿厂集结点并关联可达矿藏；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private bool RefineryCanReach(Unit refinery,Ore ore)=>new[]{Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up}
        .Select(d=>refinery.Position+d*1.2f).Where(p=>Walkable(Cell(p)))
        .Any(p=>Cell(p)==Cell(ore.Position)||FindPath(p,ore.Position).Count>0);
    public Ore? RefineryRallyOre(Unit refinery)=>Ores.FirstOrDefault(o=>o.Id==refinery.MiningRally&&
        IsExplored(refinery.Team,o.Position)&&KnownOreAmount(refinery.Team,o)>0&&
        refinery.Position.DistanceTo(o.Position)<5&&RefineryCanReach(refinery,o));
    public bool SetRefineryRally(Unit refinery,Vector2 point,out string message)
    {
        message="Choose a known, reachable ore field within 5 tiles of this refinery.";
        if(Finished||refinery.Kind!=Kind.Refinery||!refinery.Ready||!InAirBounds(point))return false;
        if(point.DistanceTo(refinery.Position)<1)
        {refinery.MiningRally=-1;refinery.Rally=refinery.Position;message="New harvesters: automatic ore selection.";return true;}
        var ore=Ores.Where(o=>IsExplored(refinery.Team,o.Position)&&KnownOreAmount(refinery.Team,o)>0&&
            o.Position.DistanceTo(point)<Mathf.Max(1.2f,o.FieldRadius)&&refinery.Position.DistanceTo(o.Position)<5)
            .OrderBy(o=>o.Position.DistanceSquaredTo(point)).FirstOrDefault(o=>RefineryCanReach(refinery,o));
        if(ore==null)return false;
        refinery.MiningRally=ore.Id;refinery.Rally=ore.Position;
        message="New harvesters will mine this field. Right-click the refinery to restore automatic selection.";return true;
    }
}
