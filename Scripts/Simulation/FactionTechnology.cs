using System;
using System.Linq;
namespace SignalFront;
public readonly record struct SuperweaponPlan(Kind Kind,float EarliestTime);
public static class FactionTechnology
{
    private static readonly SuperweaponPlan[] bastion={new(Kind.StormConduit,420),new(Kind.FieldEmitter,480)};
    private static readonly SuperweaponPlan[] veil={new(Kind.MissileSilo,420),new(Kind.ChronoChamber,480)};
    private static readonly SuperweaponPlan[] resonance={new(Kind.SignalSpire,420)};
    public static ReadOnlySpan<SuperweaponPlan> ComputerPlan(Faction faction)=>faction switch
    {
        Faction.Bastion=>bastion,
        Faction.Resonance=>resonance,
        Faction.Veil or Faction.Legacy=>veil,
        _=>ReadOnlySpan<SuperweaponPlan>.Empty
    };
}
public sealed partial class Simulation
{
    internal Kind? PlannedFactionSuperweapon(int team)
    {
        if(CountWithQueues(team,Kind.Harvester)<2)return null;
        foreach(var plan in FactionTechnology.ComputerPlan(Teams[team].Faction))
        {
            var variant=FactionRoster.Get(Teams[team].Faction,plan.Kind);
            if(Time<=plan.EarliestTime||!variant.Available||Teams[team].Credits<variant.Economy.Cost+400||
                Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==plan.Kind))continue;
            return plan.Kind;
        }
        return null;
    }
}
