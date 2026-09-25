// ScatterOrders.cs — 根据可见敌人和来袭炮弹选择可通行的短距离散开位置。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ScatterOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：根据可见敌人和来袭炮弹选择可通行的短距离散开位置；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    // Player-issued scatter: move a short distance to the nearby tile that is furthest from visible
    // armed enemies and from incoming shells. Selection reuses the same walkability and path rules
    // as every other order, so a scattered unit can never be sent somewhere it could not walk.
    internal bool ScatterOrder(Unit unit)
    {
        if(unit.Building||!unit.Ready)return false;
        var threats=Units.Where(u=>u.Alive&&AreHostile(u.Team,unit.Team)&&u.Armed&&CanSee(unit.Team,u)).Select(u=>u.Position)
            .Concat(Shells.Where(s=>AreHostile(s.Team,unit.Team)&&s.Impact>Time).Select(s=>s.To)).ToArray();
        var origin=Cell(unit.Position);
        bool found=false;Vector2 best=unit.Position;float bestClearance=-1,bestDistance=float.MaxValue;
        for(int x=-2;x<=2;x++)
        for(int y=-2;y<=2;y++)
        {
            if(x==0&&y==0)continue;
            var cell=origin+new Vector2I(x,y);
            if(!CanMoveTo(unit,cell))continue;
            var point=(Vector2)cell;
            float clearance=threats.Length==0?99f:threats.Min(t=>point.DistanceTo(t));
            float distance=point.DistanceSquaredTo(unit.Position);
            if(clearance>bestClearance+.001f||(MathF.Abs(clearance-bestClearance)<=.001f&&distance<bestDistance))
            {best=point;bestClearance=clearance;bestDistance=distance;found=true;}
        }
        if(!found)return false;
        if(FindPath(unit.Position,best,unit.Seaborne).Count==0)return false;
        Order(unit,"move",-1,best,"Player scatter",true);
        return true;
    }
}
