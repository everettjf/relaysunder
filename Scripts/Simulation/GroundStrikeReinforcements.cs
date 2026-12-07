// GroundStrikeReinforcements.cs — 维护均衡电脑的地面突击队、前排补员和后方炮兵集结。
// 学习顺序：GroundStandingOrders.cs → SimulationDirector.cs → 当前文件。
// 使用方式：游戏线程刷新。在单位现有的行动和来源中保存归属，显式命令不进入补员或重组。
using Godot;
using System.Linq;

namespace SignalFront;

public sealed partial class Simulation
{
    private const string GroundStrikeReason = "Standing mission: advance with ground strike group";
    private const string GroundEscortReason = "Standing mission: regroup artillery with a front line";
    private const float GroundEscortRadius = 8;

#if DIAGNOSTICS
    internal bool LegacyGroundStrike;
#endif
    private bool UsesGroundStrikeReinforcements(int team)
    {
#if DIAGNOSTICS
        if(LegacyGroundStrike)return false;
#endif
        return Rules.GroundTraffic && RuleSetFor(team) == RuleSet.Balanced &&
            (Participants == null || Participants.Players[team].Controller == ParticipantController.Computer);
    }

    private static bool GroundFrontLine(Kind kind) => kind is Kind.Infantry or Kind.Rocket or Kind.Tank or Kind.PrismTank;
    private bool CanReassignGroundStrike(Unit unit) => unit.Ready && Time >= unit.LockUntil && Time >= unit.DisabledUntil &&
        unit.Hp >= unit.MaxHp * unit.RetreatThreshold && !unit.Guarding;
    private static bool InGroundStrike(Unit unit) => unit.Source == "Rules" && unit.CurrentAction == UnitAction.Advance &&
        unit.Reason == GroundStrikeReason;

    private void MaintainGroundStrikeEscort(int team)
    {
        foreach (var battery in Units)
        {
            if (battery.Team != team || battery.Kind != Kind.Artillery || !InGroundStrike(battery) ||
                !CanReassignGroundStrike(battery)) continue;

            bool covered = Units.Any(front => front.Team == team && GroundFrontLine(front.Kind) &&
                InGroundStrike(front) && CanReassignGroundStrike(front) &&
                front.Position.DistanceSquaredTo(battery.Position) <= GroundEscortRadius * GroundEscortRadius &&
                PathStepClear(battery.Position,front.Position));
            if (covered) continue;

            // Return to a reachable point behind the firing line. Arrived batteries stay available to the next
            // group, whose recruit selection needs two fresh or surviving front-line units.
            var home = Base(team).Position;
            var staging = Approach(home + HomeForward(team) * 4, battery.Position);
            if (staging.DistanceTo(battery.Position) > .6f && FindPath(battery.Position, staging).Count > 0)
                RuleOrder(battery, "move", staging, GroundEscortReason);
            else
                RuleOrder(battery, "hold", battery.Position, GroundEscortReason);
        }
    }

    private Unit[] ReserveGroundHomeGuard(Unit[] candidates, Vector2 home, int guard)
    {
        var retained = candidates.Where(unit => unit.Reason is not (GroundEscortReason or GroundRegroupReason) &&
                unit.Position.DistanceSquaredTo(home) <= HomeGuardRadius * HomeGuardRadius)
            .OrderBy(unit => unit.Position.DistanceSquaredTo(home)).ThenBy(unit => unit.Id)
            .Take(guard).Select(unit => unit.Id).ToHashSet();
        return candidates.Where(unit => !retained.Contains(unit.Id)).ToArray();
    }

    private Kind GroundStrikeVehicleRecruit(int team, Kind usual)
    {
        if (!UsesGroundStrikeReinforcements(team) || Time < GroundStrikeAt(team) || StrategyFor(team) != null)
            return usual;
        int recoveringArtillery = Units.Count(unit => unit.Team == team && unit.Kind == Kind.Artillery &&
            unit.Source == "Rules" && unit.Reason == GroundEscortReason && unit.Ready);
        if (recoveringArtillery == 0)
        {
            int attackingArmor = Units.Count(unit => unit.Team == team && unit.Kind is Kind.Tank or Kind.PrismTank &&
                InGroundStrike(unit) && CanReassignGroundStrike(unit));
            return attackingArmor >= 2 && CountWithQueues(team, Kind.Artillery) == 0 ? Kind.Artillery : usual;
        }
        int availableArmor = Units.Count(unit => unit.Team == team && unit.Kind is Kind.Tank or Kind.PrismTank &&
            CanReassignGroundStrike(unit) && (InGroundStrike(unit) || unit.Source is "Pending" or "Rally"));
        int queuedArmor = Units.Where(unit => unit.Team == team && unit.Kind == Kind.Factory && unit.Alive)
            .Sum(unit => unit.Queue.Count(job => job.Kind is Kind.Tank or Kind.PrismTank));
        return availableArmor + queuedArmor < recoveringArtillery + 1 ? Kind.Tank : usual;
    }
}
