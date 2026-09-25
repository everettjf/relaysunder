// PrismTank.cs — 执行棱镜坦克开火与关联伤害规则。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：FirePrismTank。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：执行棱镜坦克开火与关联伤害规则；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public bool PrismTechnology=true;
    private void FirePrismTank(Unit source,Unit primary)
    {
        source.PhotonCharge=0;
        QueueDirectDamage(primary,Combat.Damage(source,primary),source.Team,directFire:false);
        Shots.Add(new(source.Position,primary.Position,false,Time,SourceKind:Kind.PrismTank,SourceFaction:source.Faction));
        foreach(var target in Units.Where(u=>u!=primary&&u.Ready&&AreHostile(source.Team,u.Team)&&
            Combat.CanTarget(source,u)&&CanSee(source.Team,u)&&u.Position.DistanceSquaredTo(primary.Position)<=6.25f&&
            ClearShot(primary.Position,u.Position)).OrderBy(u=>u.Position.DistanceSquaredTo(primary.Position)).ThenBy(u=>u.Id).Take(2))
        {
            QueueDirectDamage(target,Combat.Damage(source,target)*.5f,source.Team,directFire:false);
            Shots.Add(new(primary.Position,target.Position,false,Time,SourceKind:Kind.PrismTank,SourceFaction:source.Faction,PhotonLink:true));
        }
    }
}
