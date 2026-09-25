// PhotonArray.cs — 推进光子阵列的目标选择与武器行为。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickPhotonArray。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：推进光子阵列的目标选择与武器行为；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private void TickPhotonArray(Unit tower,float dt)
    {
        bool Valid(Unit? target)=>target!=null&&target.Alive&&AreHostile(target.Team,tower.Team)&&Combat.CanTarget(tower,target)&&CanSee(tower.Team,target)&&tower.Position.DistanceTo(target.Position)<=tower.Range&&ClearShot(tower.Position,target.Position);
        if(tower.DisabledUntil>Time||Supply(tower.Team)<Demand(tower.Team))
        {tower.PhotonCharge=0;tower.Target=-1;return;}
        var target=Get(tower.Target);
        if(!Valid(target))
        {
            tower.PhotonCharge=0;
            target=Units.Where(Valid).OrderBy(u=>u.Position.DistanceSquaredTo(tower.Position)).ThenBy(u=>u.Id).FirstOrDefault();
            tower.Target=target?.Id??-1;
        }
        if(target==null||tower.Cooldown>0)return;
        tower.Facing=(target.Position-tower.Position).Normalized();
        tower.PhotonCharge=Mathf.Min(1,tower.PhotonCharge+dt);
        if(tower.PhotonCharge<1)return;
        var contributors=Units.Where(u=>u.Id!=tower.Id&&u.Team==tower.Team&&u.Kind==Kind.PhotonArray&&u.Ready&&u.DisabledUntil<=Time&&u.Cooldown<=0&&u.Position.DistanceTo(tower.Position)<=4&&ClearShot(u.Position,tower.Position))
            .OrderBy(u=>u.Position.DistanceSquaredTo(tower.Position)).ThenBy(u=>u.Id).Take(2).ToArray();
        foreach(var contributor in contributors)
        {
            contributor.PhotonCharge=0;contributor.Cooldown=Combat.Reload(contributor.Kind);contributor.Target=-1;
            Shots.Add(new(contributor.Position,tower.Position,false,Time,Photon:true,PhotonLink:true));
        }
        QueueDirectDamage(target,Combat.Damage(tower,target)*(1+.5f*contributors.Length),tower.Team,directFire:false);
        Shots.Add(new(tower.Position,target.Position,false,Time,Photon:true));
        tower.PhotonCharge=0;tower.Cooldown=Combat.Reload(tower.Kind);
    }
}
