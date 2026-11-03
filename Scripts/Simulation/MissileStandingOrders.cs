// MissileStandingOrders.cs — 推进导弹单位的本地常驻任务。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickMissileStandingOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;
// 本分文件负责：推进导弹单位的本地常驻任务；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private void TickMissileStandingOrder(Unit carrier,bool critical)
    {
        if(carrier.Kind!=Kind.Atlas||critical)return;
        bool firing=carrier.Source=="Rules"&&carrier.Action=="attack";
        bool idle=carrier.Action=="hold"&&carrier.Source is "Pending" or "Rules";
        bool rallied=carrier.Source=="Rally"&&carrier.Action=="move"&&carrier.Path.Count==0;
        bool positioning=carrier.Source=="Rules"&&carrier.Action=="move";
        if(positioning&&carrier.Path.Count>0)return;
        if(!firing&&!idle&&!rallied&&!positioning)return;
        AimMissileBattery(carrier,firing,rallied,positioning);
    }
    // Split from the per-tick checks above so they allocate nothing: Valid and the query capture the carrier,
    // and C# allocates that capture on entry to the method that declares it.
    private void AimMissileBattery(Unit carrier,bool firing,bool rallied,bool positioning)
    {
        bool Valid(Unit? target)=>target!=null&&target.Ready&&AreHostile(target.Team,carrier.Team)&&Combat.CanTarget(carrier,target)&&
            CanSee(carrier.Team,target)&&carrier.Position.DistanceTo(target.Position)>=carrier.MinRange&&carrier.Position.DistanceTo(target.Position)<=carrier.Range;
        var current=Get(carrier.Target);
        if(firing&&Valid(current))return;
        var target=Units.Where(u=>Valid(u)&&u.Kind!=Kind.Wall)
            .OrderBy(u=>u.Kind==Kind.Base?0:u.Kind==Kind.PowerPlant?1:u.Building?2:3)
            .ThenBy(u=>carrier.Position.DistanceSquaredTo(u.Position)).ThenBy(u=>u.Id).FirstOrDefault();
        if(target!=null)
        {
            Order(carrier,"attack",target.Id,target.Position,"Stand-off missile fire on visible target");carrier.Source="Rules";
        }
        else
        {
            if(firing||rallied||positioning)RuleOrder(carrier,"hold",carrier.Position,"Missile battery: awaiting targets in range");
            TryPositionMissile(carrier);
        }
    }
}
