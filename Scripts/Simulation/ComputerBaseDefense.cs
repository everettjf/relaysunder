// ComputerBaseDefense.cs — 在可见威胁下安排电脑部队守卫基地，丢失接触后结束任务。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickComputerBaseDefense。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：在可见威胁下安排电脑部队守卫基地，丢失接触后结束任务；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private const string BaseDefenseReason="Base defense: intercept visible ground raider";
    private float nextBaseDefenseAt;
    private void TickComputerBaseDefense()
    {
        if(Participants!=null){foreach(var player in Participants.Players)if(IsComputer(player.Id))TickComputerBaseDefense(player.Id);return;}
        TickComputerBaseDefense(1);
    }
    private void TickComputerBaseDefense(int team)
    {
        if(!ComputerEnabled||Participants==null&&Time<nextBaseDefenseAt)return;
        nextBaseDefenseAt=Time+.5f;
        var home=Base(team).Position;
        var threats=Units.Where(u=>AreHostile(team,u.Team)&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&
            u.Position.DistanceSquaredTo(home)<=49&&CanSee(team,u)).OrderBy(u=>u.Position.DistanceSquaredTo(home)).ToArray();
        bool Owned(Unit u)=>u.Source=="Rules"&&u.Reason==BaseDefenseReason&&u.Action=="attack";
        foreach(var guard in Units.Where(u=>u.Team==team&&u.Ready&&Owned(u)&&Time>=u.LockUntil&&Time>=u.DisabledUntil).ToArray())
        {
            if(threats.Any(t=>t.Id==guard.Target))continue;
            // End the defense mission when contact is lost; never chase hidden raiders.
            if(Time>=150)RuleOrder(guard,"advance",EnemyBase(team).Position,"Base secure: resume ground strike");
            else {RuleOrder(guard,"hold",guard.Position,"Base secure: await strike group");guard.Source="Pending";}
        }
        if(threats.Length==0)return;
        var defenders=Units.Where(u=>u.Team==team&&u.Ready&&u.Kind is Kind.Infantry or Kind.Rocket or Kind.Tank&&
            Time>=u.LockUntil&&Time>=u.DisabledUntil&&u.Hp>=u.MaxHp*u.RetreatThreshold&&u.Position.DistanceSquaredTo(home)<=64&&
            (u.Source is "Pending" or "Rally"||u.Source=="Rules"&&(u.Action=="advance"||Owned(u)||u.Action=="move"&&u.Reason==GroundRegroupReason)))
            .OrderBy(u=>u.Position.DistanceSquaredTo(home)).ThenBy(u=>u.Id).Take(6);
        foreach(var guard in defenders)
        {
            if(Owned(guard)&&threats.Any(t=>t.Id==guard.Target))continue;
            var target=threats.FirstOrDefault(t=>Combat.CanTarget(guard,t)&&
                (guard.Position.DistanceTo(t.Position)<=guard.Range&&ClearWeaponLine(guard,t)||FindPath(guard.Position,t.Position).Count>0));
            if(target==null)continue;
            Order(guard,"attack",target.Id,target.Position,BaseDefenseReason);guard.Source="Rules";
        }
    }
}
