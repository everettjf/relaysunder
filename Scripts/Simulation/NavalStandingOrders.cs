// NavalStandingOrders.cs — 推进舰艇常驻作战与移动任务。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickNavalStandingOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;
// 本分文件负责：推进舰艇常驻作战与移动任务；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private void TickNavalStandingOrder(Unit ship,bool critical)
    {
        if(!ship.Seaborne||critical)return;
        bool firing=ship.Source=="Rules"&&ship.Action=="attack";
        bool idle=ship.Action=="hold"&&ship.Source is "Pending" or "Rules";
        bool rallied=ship.Source=="Rally"&&ship.Action=="move"&&ship.Path.Count==0;
        bool recovered=ship.Source=="Rules"&&ship.Action=="retreat"&&ship.Path.Count==0;
        bool patrol=ship.Source=="Rules"&&ship.Action=="move";
        if(!firing&&!idle&&!rallied&&!recovered&&!patrol)return;
        GuardCoast(ship,firing,rallied,recovered,patrol);
    }
    // Split from the per-tick checks above so they allocate nothing: Valid and the query capture the ship, and
    // C# allocates that capture on entry to the method that declares it.
    private void GuardCoast(Unit ship,bool firing,bool rallied,bool recovered,bool patrol)
    {
        bool Valid(Unit? enemy)=>enemy!=null&&enemy.Ready&&AreHostile(enemy.Team,ship.Team)&&Combat.CanTarget(ship,enemy)&&
            CanSee(ship.Team,enemy)&&ClearWeaponLine(ship,enemy)&&ship.Position.DistanceTo(enemy.Position)<=ship.Range;
        if(firing&&Valid(Get(ship.Target)))return;
        var target=Units.Where(u=>Valid(u)&&u.Kind!=Kind.Wall).OrderBy(u=>u.Seaborne?0:u.Armed?1:2)
            .ThenBy(u=>ship.Position.DistanceSquaredTo(u.Position)).ThenBy(u=>u.Id).FirstOrDefault();
        if(target!=null)
        {
            Order(ship,"attack",target.Id,target.Position,"Coastal guard: engage visible surface threat");ship.Source="Rules";
        }
        else
        {
            if(patrol&&ship.Path.Count>0)return;
            if(firing||rallied||recovered||patrol)RuleOrder(ship,"hold",ship.Position,"Coastal guard: hold current sector");
            TryPatrolComputerNavy(ship);
        }
    }
}
