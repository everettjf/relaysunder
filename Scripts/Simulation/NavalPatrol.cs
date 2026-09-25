// NavalPatrol.cs — 根据公共岸线和探索状态给电脑舰队安排巡逻。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TryPatrolComputerNavy。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：根据公共岸线和探索状态给电脑舰队安排巡逻；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private void TryPatrolComputerNavy(Unit ship)
    {
        if(!IsComputer(ship.Team)||Time<(AdaptiveParticipantLayout&&Rules.EarlyNavalPatrol?NavalPlanningAt:180)||Time<ship.RepathAt)return;
        ship.RepathAt=Time+3;
        // Scout public coast geometry, never an unseen opponent's unit position.
        var reserved=Units.Where(u=>u.Ready&&u.Team==ship.Team&&u.Seaborne&&u.Id!=ship.Id&&u.Source=="Rules"&&u.Action=="move"&&u.Path.Count>0)
            .Select(u=>Cell(u.Goal)).ToHashSet();
        var candidates=Water.Where(SeaWalkable)
            .Where(p=>new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right}.Any(d=>Terrain(p+d)))
            .Where(p=>!IsExplored(ship.Team,p)&&!reserved.Contains(p))
            .OrderBy(p=>ship.Position.DistanceSquaredTo(p)).ThenBy(p=>p.X).ThenBy(p=>p.Y);
        foreach(var point in candidates)
        {
            var route=FindPath(ship.Position,point,true);if(route.Count==0)continue;
            RuleOrder(ship,"move",point,"Naval reconnaissance: chart the coastline");return;
        }
        // Aircraft may have explored the whole coast before a frigate launches.
        // Continue toward the public enemy core sector instead of idling at home.
        // This uses map geometry, not the position of any unseen mobile target.
        var enemyCoast=Water.Where(SeaWalkable)
            .Where(p=>new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right}.Any(d=>Terrain(p+d)))
            .OrderBy(p=>((Vector2)p).DistanceSquaredTo(EnemyBase(ship.Team).Position)).ThenBy(p=>p.X).ThenBy(p=>p.Y);
        foreach(var point in enemyCoast)
        {
            if(ship.Position.DistanceTo(point)<.5f)return;
            if(FindPath(ship.Position,point,true).Count==0)continue;
            RuleOrder(ship,"move",point,"Naval patrol: approach opposing shoreline");return;
        }
    }
}
