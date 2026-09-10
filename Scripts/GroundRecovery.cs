using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    private void FinishGroundRecovery(Unit unit)
    {
        if(unit.Building||unit.Airborne||unit.Seaborne||unit.Kind==Kind.Harvester||unit.Source!="Rules"||
            unit.Action!="retreat"||unit.ResumeGroundAdvance||unit.Path.Count>0||
            unit.Hp<unit.MaxHp*Math.Max(.6f,unit.RetreatThreshold)||OllamaBrain.IncomingThreats(this,unit)>0||
            Shells.Any(s=>s.Team!=unit.Team&&s.Impact>Time&&IsVisible(unit.Team,s.To)&&unit.Position.DistanceTo(s.To)<2.5f))return;
        // A completed retreat must not permanently consume an army slot after repair.
        // Player troops await orders; the computer regroups through its ordinary squad rule.
        RuleOrder(unit,"hold",unit.Position,"Recovery complete: ready for orders");
        if(ComputerEnabled&&unit.Team==1&&unit.Armed)unit.Source="Pending";
    }
}
