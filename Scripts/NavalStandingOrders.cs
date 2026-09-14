using System.Linq;
namespace SignalFront;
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
        bool Valid(Unit? enemy)=>enemy!=null&&enemy.Ready&&AreHostile(enemy.Team,ship.Team)&&Combat.CanTarget(ship,enemy)&&
            CanSee(ship.Team,enemy)&&ClearWeaponLine(ship,enemy)&&ship.Position.DistanceTo(enemy.Position)<=ship.Range;
        if(firing&&Valid(Get(ship.Target)))return;
        var target=Units.Where(u=>Valid(u)).OrderBy(u=>u.Seaborne?0:u.Armed?1:2)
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
