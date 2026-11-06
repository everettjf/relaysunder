// NavalPatrol.cs — 根据公共岸线和探索状态给电脑舰队安排巡逻。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TryPatrolComputerNavy、MarkShipWaters。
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
        MarkShipWaters(ship);
        foreach(var point in candidates)
        {
            if(!ShipCanReach(point))continue;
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
            if(!ShipCanReach(point)||FindPath(ship.Position,point,true).Count==0)continue;
            RuleOrder(ship,"move",point,"Naval patrol: approach opposing shoreline");return;
        }
    }
    // Coast cells in another lake or sea can never be reached, and each failed sea search used to flood the
    // ship's whole water body before giving up: every three seconds per ship, for every unexplored coast cell
    // nearer than the first reachable one. On the river and island atlases that was a large share of the
    // computer's turn. A sea route (FindPath with sea=true, no traffic, nothing excluded) moves between
    // SeaWalkable cells, and a diagonal is offered only when both orthogonal neighbours can be entered, so
    // the cells it can end on are exactly the four-connected water bodies touching the start's neighbours,
    // never the start cell itself. Skipping every other cell drops only searches that must fail; the searches
    // that still run, and therefore the target picked, are the same.
    //
    // The water bodies are labelled once and reused until Rocks change (a destroyed office can remove rock) or
    // Water's size changes (only the constructor and test fixtures add water; nothing removes it during a match):
    // flooding the body on every patrol decision cost more than it saved on a map with one large sea.
    private int[] seaLabels=System.Array.Empty<int>();
    private int seaLabelWaterVersion=-1,seaLabelRockVersion=-1;
    private readonly System.Collections.Generic.Stack<Vector2I> seaLabelFrontier=new();
    private readonly int[] shipWaterLabels=new int[4];
    private int shipWaterLabelCount;
    private Vector2I shipWaterStart;
    private void EnsureSeaLabels()
    {
        if(seaLabels.Length==Width*Height&&seaLabelWaterVersion==Water.Count&&seaLabelRockVersion==Rocks.Version)return;
        if(seaLabels.Length!=Width*Height)seaLabels=new int[Width*Height];else System.Array.Clear(seaLabels);
        seaLabelWaterVersion=Water.Count;seaLabelRockVersion=Rocks.Version;
        int next=0;
        foreach(var seed in Water)
        {
            if(seed.X<0||seed.Y<0||seed.X>=Width||seed.Y>=Height||!SeaWalkable(seed)||seaLabels[seed.Y*Width+seed.X]!=0)continue;
            int label=++next;seaLabels[seed.Y*Width+seed.X]=label;seaLabelFrontier.Push(seed);
            while(seaLabelFrontier.TryPop(out var cell))
                foreach(var direction in PathDirections)
                {
                    var n=cell+direction;
                    if(n.X<0||n.Y<0||n.X>=Width||n.Y>=Height||seaLabels[n.Y*Width+n.X]!=0||!SeaWalkable(n))continue;
                    seaLabels[n.Y*Width+n.X]=label;seaLabelFrontier.Push(n);
                }
        }
    }
    internal void MarkShipWaters(Unit ship)
    {
        EnsureSeaLabels();
        shipWaterStart=Cell(ship.Position);shipWaterLabelCount=0;
        if(shipWaterStart.X<0||shipWaterStart.Y<0||shipWaterStart.X>=Width||shipWaterStart.Y>=Height)return;
        foreach(var direction in PathDirections)
        {
            var n=shipWaterStart+direction;
            if(n.X<0||n.Y<0||n.X>=Width||n.Y>=Height)continue;
            int label=seaLabels[n.Y*Width+n.X];
            if(label!=0&&System.Array.IndexOf(shipWaterLabels,label,0,shipWaterLabelCount)<0)shipWaterLabels[shipWaterLabelCount++]=label;
        }
    }
    internal bool ShipCanReach(Vector2I cell)
    {
        if(cell==shipWaterStart||cell.X<0||cell.Y<0||cell.X>=Width||cell.Y>=Height)return false;
        int label=seaLabels[cell.Y*Width+cell.X];
        return label!=0&&System.Array.IndexOf(shipWaterLabels,label,0,shipWaterLabelCount)>=0;
    }
}
