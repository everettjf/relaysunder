// MissilePositioning.cs — 为导弹单位寻找适合交战的阵位。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TryPositionMissile。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：为导弹单位寻找适合交战的阵位；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private void TryPositionMissile(Unit carrier)
    {
        if(Time<carrier.RepathAt)return;
        if((Participants==null?carrier.Team==1:Participants.Players[carrier.Team].Controller==ParticipantController.Computer)?(!ComputerEnabled||Time<240):carrier.AiLevel<1)return;
        carrier.RepathAt=Time+3;
        var target=Units.Where(u=>u.Ready&&AreHostile(u.Team,carrier.Team)&&u.Building&&u.Kind!=Kind.Wall&&CanSee(carrier.Team,u))
            .OrderBy(u=>u.Kind==Kind.Base?0:1).ThenBy(u=>carrier.Position.DistanceSquaredTo(u.Position)).FirstOrDefault();
        if(target==null)return;
        float distance=carrier.Position.DistanceTo(target.Position);
        var threats=Units.Where(u=>u.Ready&&AreHostile(u.Team,carrier.Team)&&Combat.CanTarget(u,carrier)&&CanSee(carrier.Team,u)&&u.DisabledUntil<=Time).ToArray();
        bool Covered(Vector2 point)=>threats.Any(u=>u.Position.DistanceTo(point)<=u.Range+1&&u.Position.DistanceTo(point)>=u.MinRange&&
            (u.Kind==Kind.Atlas||ClearShot(u.Position,point)));
        var positions=from x in Enumerable.Range(0,Width)
                      from y in Enumerable.Range(0,Height)
                      let point=new Vector2(x,y)
                      let range=point.DistanceTo(target.Position)
                      where Walkable(new(x,y))&&IsExplored(carrier.Team,point)&&point.DistanceTo(carrier.Position)<=4&&
                            range>=6.5f&&range<distance-1&&!Covered(point)
                      orderby point.DistanceSquaredTo(carrier.Position),range
                      select point;
        foreach(var position in positions)
        {
            var route=FindPath(carrier.Position,position);
            if(route.Count==0||route.Count>18||route.Any(p=>!IsExplored(carrier.Team,p)||Covered(p)))continue;
            RuleOrder(carrier,"move",position,"Relocate missile battery along scouted route");return;
        }
    }
}
