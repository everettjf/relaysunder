using System.Linq;
namespace SignalFront;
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
            BattleObservation.IncomingThreats(this,rover)==0&&
            !Shells.Any(s=>AreHostile(s.Team,rover.Team)&&s.Impact>Time&&IsVisible(rover.Team,s.To)&&rover.Position.DistanceTo(s.To)<2.5f);
        if(!available&&!localRepair&&!safeRetreat)return;
        bool Valid(Unit? u)=>u!=null&&u.Ready&&u.Team==rover.Team&&u.Id!=rover.Id&&!u.Airborne&&(u.Hp<u.MaxHp||NeedsEngineeringReset(rover,u))&&rover.Position.DistanceTo(u.Position)<=6;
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
