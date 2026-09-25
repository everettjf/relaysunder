using Godot;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
public readonly record struct BattleEconomyStatus(float Credits, int Demand, int Supply, int MobileUnits, int UnitLimit, float Time, float CoreHealth, OpponentDifficulty Difficulty, Faction Faction);
public readonly record struct UnitStatus(int Id, int Owner, Kind Kind, Vector2 Position, float Hp, float MaxHp, bool Building, bool Ready, int Revision, int AiLevel, RetreatPolicy RetreatPolicy, float LockUntil, string Action, string Reason);
public readonly record struct BuildingCondition(float Construction, float BlackoutRemaining, bool LowPower, bool RepairEnabled, bool FullyRepaired, bool CreditsAvailable);
public interface IBattleQueries
{
    BattleEconomyStatus Economy(int owner);
    UnitStatus[] SelectedUnits(int owner, IReadOnlySet<int> ids, bool mobileOnly = false);
    BuildingCondition Building(int id);
}

// Query results contain values, never mutable simulation objects.
internal sealed class BattleQueries(Simulation world) : IBattleQueries
{
    public BuildingCondition Building(int id)
    {
        var unit = world.Get(id) ?? throw new System.ArgumentException("Building unavailable", nameof(id));
        return new(unit.Construction, System.MathF.Max(0, unit.DisabledUntil - world.Time), Content.Troops.Any(kind => Content.Get(kind).Producer == unit.Kind) && world.BuildingEfficiency(unit) < 1, unit.RepairEnabled, unit.Hp >= unit.MaxHp, world.Teams[unit.Team].Credits > 0);
    }

    public UnitStatus[] SelectedUnits(int owner, IReadOnlySet<int> ids, bool mobileOnly = false) => world.Units.Where(u => u.Alive && u.Team == owner && ids.Contains(u.Id) && (!mobileOnly || !u.Building)).Select(u => new UnitStatus(u.Id, u.Team, u.Kind, u.Position, u.Hp, u.MaxHp, u.Building, u.Ready, u.Revision, u.AiLevel, u.RetreatPolicy, u.LockUntil, u.Action, u.Reason)).ToArray();
    public BattleEconomyStatus Economy(int owner) => new(world.Teams[owner].Credits, world.Demand(owner), world.Supply(owner), world.MobileCount(owner), Simulation.UnitCap, world.Time, world.Base(owner).Hp, world.Difficulty, world.Teams[owner].Faction);
}
