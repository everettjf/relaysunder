using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    // How long a unit rests at its fall-back point before it rejoins the fight whether or not it
    // healed. This matches the twenty-second bound already used for an expired model standby: a local
    // suggestion must not become a permanent commander lock, and neither must a repair the team can
    // no longer pay for.
    internal const float RecoveryWaitSeconds=20f;
    private void FinishGroundRecovery(Unit unit)
    {
        bool expiredModel=unit.Source=="Ollama"&&unit.LastDecisionAt>=0&&Time-unit.LastDecisionAt>=20;
        if(unit.Building||unit.Airborne||unit.Seaborne||unit.Kind==Kind.Harvester||unit.Source!="Rules"&&!expiredModel||
            unit.Action!="retreat"||unit.ResumeGroundAdvance||unit.Path.Count>0||PathPending(unit)&&unit.Position.DistanceTo(unit.Goal)>.6f||
            BattleObservation.IncomingThreats(this,unit)>0||
            Shells.Any(s=>AreHostile(s.Team,unit.Team)&&s.Impact>Time&&IsVisible(unit.Team,s.To)&&unit.Position.DistanceTo(s.To)<2.5f))return;
        // The recovery clock starts when the unit is actually resting, so travel to the fall-back point
        // does not eat the wait. Without a bounded wait a unit whose team cannot afford repairs stays at
        // 25-60% health forever, because release needed 60% and healing costs three credits a pulse.
        bool resting=unit.Path.Count==0&&!PathPending(unit)&&unit.Position.DistanceTo(unit.Goal)<=.6f;
        if(resting&&unit.RetreatUntil<=0)unit.RetreatUntil=Time+RecoveryWaitSeconds;
        bool healed=unit.Hp>=unit.MaxHp*Math.Max(.6f,unit.RetreatThreshold);
        bool waited=resting&&Time>=unit.RetreatUntil;
        if(!healed&&!waited)return;
        // A completed retreat must not permanently consume an army slot after repair.
        // Player troops await orders; the computer regroups through its ordinary squad rule.
        RuleOrder(unit,"hold",unit.Position,"Recovery complete: ready for orders");
        if(IsComputer(unit.Team)&&unit.Armed)unit.Source="Pending";
        unit.RetreatUntil=0;
    }
}
