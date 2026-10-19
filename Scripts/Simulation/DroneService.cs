// DroneService.cs — 寻找有电且可达的维护设施，处理无人机与舰艇付费维修。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickDroneService、ContinueDroneService。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：寻找有电且可达的维护设施，处理无人机与舰艇付费维修；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private readonly System.Collections.Generic.HashSet<int> servicedUnits=new();
    private bool ReachableDock(Unit ship,Unit yard)
    {var dock=SeaApproach(yard.Position,ship.Position);return dock.DistanceTo(yard.Position)<=1.5f&&(Cell(ship.Position)==Cell(dock)||FindPath(ship.Position,dock,true).Count>0);}
    private Unit? FindDroneService(Unit drone)=>Units.Where(b=>b.Team==drone.Team&&b.Kind==(drone.Seaborne?Kind.Shipyard:Kind.DroneBay)&&b.Ready&&(!drone.Seaborne||ReachableDock(drone,b)))
        .OrderBy(b=>BuildingEfficiency(b)<=0).ThenBy(b=>b.Position.DistanceSquaredTo(drone.Position)).ThenBy(b=>b.Id).FirstOrDefault();
    private void TickDroneService(float dt)
    {
        // One service slot per powered facility; air 8 HP/s, naval 12 HP/s, $1/HP.
        servicedUnits.Clear();
        foreach(var bay in Units)
        {
            if(!((bay.Kind is Kind.DroneBay or Kind.Shipyard)&&bay.Ready&&BuildingEfficiency(bay)>0))continue;
            // Most damaged first, then lowest id: one pass instead of a sorted copy per bay per tick.
            Unit? drone=null;float droneHealth=0;
            foreach(var u in Units)
            {
                if(!(u.Ready&&(bay.Kind==Kind.Shipyard?u.Seaborne:u.Airborne)&&u.Team==bay.Team&&u.Hp<u.MaxHp&&!servicedUnits.Contains(u.Id)&&u.Position.DistanceTo(bay.Position)<=1.5f))continue;
                float health=u.Hp/u.MaxHp;
                if(drone==null||health<droneHealth||health==droneHealth&&u.Id<drone.Id){drone=u;droneHealth=health;}
            }
            if(drone==null)continue;
            float amount=Math.Min(Math.Min((bay.Kind==Kind.Shipyard?12:8)*dt*BuildingEfficiency(bay),drone.MaxHp-drone.Hp),Teams[bay.Team].Credits);
            if(amount<=0)continue;
            drone.Hp+=amount;Teams[bay.Team].Credits-=amount;servicedUnits.Add(drone.Id);
        }
    }
    private bool ContinueDroneService(Unit drone)
    {
        if(drone.ServiceBay<0)return false;
        var bay=Get(drone.ServiceBay);
        if(bay==null||bay.Kind!=(drone.Seaborne?Kind.Shipyard:Kind.DroneBay)||bay.Team!=drone.Team||!bay.Ready)
        {drone.ServiceBay=-1;RuleOrder(drone,"hold",drone.Position,"Service bay unavailable; reassessing");return false;}
        if(drone.Hp>=drone.MaxHp)
        {drone.ServiceBay=-1;RuleOrder(drone,"hold",drone.Position,"Repairs complete; ready for mission");return false;}
        if(BuildingEfficiency(bay)<=0&&FindDroneService(drone) is { } alternate&&alternate.Id!=bay.Id&&BuildingEfficiency(alternate)>0)
        {
            drone.ServiceBay=alternate.Id;
            RuleOrder(drone,"retreat",alternate.Position,"Service interrupted: diverting to available bay");
            bay=alternate;
        }
        // Separation can push an arrived drone out of service range after its path ends.
        // Resume the same journey without changing ownership or invalidating another order.
        if(drone.Path.Count==0&&drone.Position.DistanceTo(bay.Position)>1.5f&&Time>=drone.RepathAt)
            Destination(drone,bay.Position);
        drone.Reason=BuildingEfficiency(bay)<=0?"Service paused: bay disabled":Teams[drone.Team].Credits<=0?"Service waiting for credits":drone.Position.DistanceTo(bay.Position)<=1.5f?"Facility repairs: 1 credit per HP":"Returning to repair facility";
        return true;
    }
}
