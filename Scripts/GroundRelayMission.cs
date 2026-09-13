using Godot;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    // General opening pressure remains experimental. A depleted economy may
    // explicitly recover its construction rights instead of waiting for new troops
    // that it has no income to produce.
    // Existing saved mission orders can finish without enabling new assignments.
    internal bool DiagnosticRelayAssault;
    private const string RelayAssaultReason="Ground objective: secure the relay";
    private const string RelayGuardReason="Ground objective: hold the relay";
    private bool RelayAssaultUnit(Unit unit)=>unit.Team==1&&unit.Ready&&unit.Source=="Rules"&&unit.Reason is RelayAssaultReason or RelayGuardReason;
    private void ContinueRelayAssault()
    {
        var mission=Units.Where(RelayAssaultUnit).ToArray();
        bool canCapture=mission.Any(u=>u.Kind is Kind.Infantry or Kind.Rocket);
        var guards=mission.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket).OrderBy(u=>u.Position.DistanceSquaredTo(RelayPosition)).Take(2).ToArray();
        foreach(var unit in mission.Where(u=>Time>=u.LockUntil&&Time>=u.DisabledUntil))
        {
            if(RelayOwner==1)
            {
                if(guards.Contains(unit))
                {
                    if(unit.Position.DistanceTo(RelayPosition)<=1.5f&&unit.Reason!=RelayGuardReason)
                        RuleOrder(unit,"hold",unit.Position,RelayGuardReason);
                }
                else RuleOrder(unit,"advance",Base(0).Position,"Relay secured: advance from forward position");
            }
            else if(unit.Reason==RelayGuardReason)
            {
                Order(unit,"capture",20000,RelayPosition,RelayAssaultReason);unit.Source="Rules";
            }
            else if(!canCapture)
            {
                RuleOrder(unit,"hold",unit.Position,"Relay team lost: regroup for next mission");unit.Source="Pending";
            }
        }
    }
    private bool NeedsRelayMiningRecovery()
    {
        if(RelayOwner==1)return false;
        var miners=Units.Where(u=>u.Team==1&&u.Ready&&u.Kind==Kind.Harvester).ToArray();
        if(miners.Length==0||miners.Any(u=>u.Cargo>0))return false;
        var known=Ores.Where(o=>IsExplored(1,o.Position)&&KnownOreAmount(1,o)>0).ToArray();
        return known.Any(o=>o.Position.DistanceTo(RelayPosition)<11)&&
            !known.Any(o=>miners.Any(m=>InHarvestArea(m,o.Position)));
    }
    private bool AssignRelayAssault(Unit[] squad,bool miningRecovery=false)
    {
        if((!DiagnosticRelayAssault&&!miningRecovery)||RelayOwner==1)return false;
        var capturers=squad.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket)
            .Where(u=>u.Position.DistanceTo(RelayPosition)<=1.5f||FindPath(u.Position,RelayPosition).Count>0).Take(2).ToArray();
        if(capturers.Length==0)return false;
        var towardHome=(Base(1).Position-RelayPosition).Normalized();
        var side=new Vector2(-towardHome.Y,towardHome.X);
        int escort=0;
        foreach(var unit in squad)
        {
            bool capture=capturers.Contains(unit);
            var goal=capture?RelayPosition:RelayPosition+towardHome*1.8f+side*((escort++%3)-1)*1.2f;
            if(!Walkable(Cell(goal))||unit.Position.DistanceTo(goal)>.5f&&FindPath(unit.Position,goal).Count==0)continue;
            Order(unit,capture?"capture":"advance",capture?20000:-1,goal,RelayAssaultReason);unit.Source="Rules";
        }
        return true;
    }
}
