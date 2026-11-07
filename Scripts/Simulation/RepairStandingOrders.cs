// RepairStandingOrders.cs — 为维修单位补充本地支援任务，保留显式移动与维修命令。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：TickRepairStandingOrder。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System.Linq;
namespace SignalFront;
// 本分文件负责：为维修单位补充本地支援任务，保留显式移动与维修命令；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private void TickRepairStandingOrder(Unit rover)
    {
        if(rover.Kind!=Kind.Medic)return;
        bool localRepair=rover.Source=="Rules"&&rover.Action=="repair";
        // Model standby permits the same local support as initial standby. Explicit
        // movement, selected repair targets and player orders retain their priority.
        bool available=(rover.Source is "Pending" or "Rules" or "Ollama")&&rover.Action=="hold"||
            rover.Source=="Rally"&&rover.Action=="move"&&rover.Position.DistanceTo(rover.Goal)<=1.5f;
        // A wounded rover can still support allies after reaching safety. Requiring
        // its own health to recover first deadlocks a lone rover that cannot self-repair.
        bool safeRetreat=rover.Source=="Rules"&&rover.Action=="retreat"&&rover.Path.Count==0&&
            !BattleObservation.HasIncomingThreat(this,rover)&&
            !HostileShellWithin(rover,2.5f);
        if(!available&&!localRepair&&!safeRetreat)return;
        RepairNearbyAlly(rover,localRepair,safeRetreat);
    }
    // Split from the checks above, which run for every unit every tick: the lambdas here capture the rover, and
    // C# allocates that capture on entry to the method that declares it, whether or not a lambda runs.
    private void RepairNearbyAlly(Unit rover,bool localRepair,bool safeRetreat)
    {
        bool Valid(Unit? u)=>u!=null&&u.Ready&&u.Team==rover.Team&&u.Id!=rover.Id&&!u.Airborne&&u.Kind!=Kind.Wall&&((u.Hp<u.MaxHp&&!OvertimeBlocksRepair(u))||NeedsEngineeringReset(rover,u))&&rover.Position.DistanceTo(u.Position)<=6;
        bool Reachable(Unit u)=>u.Position.DistanceTo(rover.Position)<=rover.Range&&ClearShot(rover.Position,u.Position)||FindPath(rover.Position,Approach(u.Position,rover.Position)).Count>0;
        var current=Get(rover.Target);
        if(localRepair&&Valid(current)&&(Time<rover.RepathAt||Reachable(current!)))return;
        var target=Teams[rover.Team].Credits<3?null:Units.Where(u=>Valid(u))
            .OrderBy(u=>u.Hp/u.MaxHp).ThenBy(u=>u.Position.DistanceSquaredTo(rover.Position)).ThenBy(u=>u.Id)
            .FirstOrDefault(u=>(!safeRetreat||u.Position.DistanceTo(rover.Position)<=rover.Range)&&Reachable(u));
        if(target!=null){Order(rover,"repair",target.Id,target.Position,"Local support: repair nearby damaged ally");rover.Source="Rules";}
        else if(localRepair)RuleOrder(rover,"hold",rover.Position,"Local support: waiting for a damaged ally");
    }
}
