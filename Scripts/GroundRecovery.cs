using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    private void FinishGroundRecovery(Unit unit)
    {
        bool expiredModel=unit.Source=="Ollama"&&unit.LastDecisionAt>=0&&Time-unit.LastDecisionAt>=20;
        if(unit.Building||unit.Airborne||unit.Seaborne||unit.Kind==Kind.Harvester||unit.Source!="Rules"&&!expiredModel||
            unit.Action!="retreat"||unit.ResumeGroundAdvance||unit.Path.Count>0||PathPending(unit)&&unit.Position.DistanceTo(unit.Goal)>.6f||
            unit.Hp<unit.MaxHp*Math.Max(.6f,unit.RetreatThreshold)||OllamaBrain.IncomingThreats(this,unit)>0||
            Shells.Any(s=>AreHostile(s.Team,unit.Team)&&s.Impact>Time&&IsVisible(unit.Team,s.To)&&unit.Position.DistanceTo(s.To)<2.5f))return;
        // A completed retreat must not permanently consume an army slot after repair.
        // Player troops await orders; the computer regroups through its ordinary squad rule.
        RuleOrder(unit,"hold",unit.Position,"Recovery complete: ready for orders");
        if(IsComputer(unit.Team)&&unit.Armed)unit.Source="Pending";
    }
}
