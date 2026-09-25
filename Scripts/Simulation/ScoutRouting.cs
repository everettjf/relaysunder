// ScoutRouting.cs — 生成侦察路线并检查路段威胁。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ScoutRoute、ScoutSegmentSafe。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：生成侦察路线并检查路段威胁；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal List<Vector2> ScoutRoute(Unit scout,Vector2 destination)
    {
        if(!InAirBounds(destination))return new();
        var threats=ScoutThreats(scout);
        bool Safe(Vector2 a,Vector2 b)=>ScoutSegmentSafe(threats,a,b);
        if(Safe(scout.Position,destination))return new(){destination};
        var start=Cell(scout.Position);var goal=Cell(destination);
        var queue=new Queue<Vector2I>();var parent=new Dictionary<Vector2I,Vector2I>();
        queue.Enqueue(start);parent[start]=start;
        var directions=new[]{Vector2I.Right,Vector2I.Down,Vector2I.Left,Vector2I.Up};
        while(queue.Count>0)
        {
            var current=queue.Dequeue();var from=current==start?scout.Position:(Vector2)current;
            if(current==goal&&Safe(from,destination))
            {
                var path=new List<Vector2>{destination};
                for(var p=current;p!=start;p=parent[p])path.Add(p);
                path.Reverse();
                var smooth=new List<Vector2>();var anchor=scout.Position;
                for(int i=0;i<path.Count;)
                {
                    int last=path.Count-1;
                    while(last>i&&!Safe(anchor,path[last]))last--;
                    if(anchor.DistanceSquaredTo(path[last])>.0001f)smooth.Add(path[last]);
                    anchor=path[last];i=last+1;
                }
                return smooth;
            }
            foreach(var direction in directions)
            {
                var next=current+direction;
                if(!InAirBounds(next)||parent.ContainsKey(next)||!Safe(from,next))continue;
                parent[next]=current;queue.Enqueue(next);
            }
        }
        return new();
    }
    private Unit[] ScoutThreats(Unit scout)=>Units.Where(u=>u.Ready&&AreHostile(u.Team,scout.Team)&&CanSee(scout.Team,u)&&Combat.CanTarget(u,scout)&&u.DisabledUntil<=Time).ToArray();
    private static bool ScoutSegmentSafe(Unit[] threats,Vector2 a,Vector2 b)=>threats.All(t=>
    {
        float radius=t.Range+.6f,start=a.DistanceTo(t.Position);
        if(start<radius)return (b-a).Dot(a-t.Position)>0&&b.DistanceTo(t.Position)>start+.01f;
        return Geometry2D.GetClosestPointToSegment(t.Position,a,b).DistanceTo(t.Position)>=radius;
    });
}
