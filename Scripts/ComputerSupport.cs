using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    internal Unit? ComputerSupportTarget(int team)
    {
        if(Finished||Time<Difficulties.Get(DifficultyFor(team)).SupportAt||Time<Teams[team].SupportReadyAt||
            Efficiency(team)<1||!Has(team,Kind.Refinery)||CountWithQueues(team,Kind.Harvester)<2||
            !Units.Any(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Factory&&u.DisabledUntil<=Time))return null;
        bool blackout=Teams[team].Faction==Faction.Veil;
        // Only current vision informs targeting; do not spend a field on already disabled buildings.
        return Units.Where(u=>AreHostile(u.Team,team)&&u.Ready&&u.Building&&CanSee(team,u)&&(!blackout||u.DisabledUntil<=Time))
            .OrderByDescending(u=>blackout?u.Kind==Kind.PowerPlant:u.Kind==Kind.Base)
            .ThenByDescending(u=>u.Kind==Kind.Factory).ThenBy(u=>u.Id).FirstOrDefault();
    }
    internal int ComputerSupportReserve(int team,Unit? target)
    {
        if(target==null||ComputerTechnologyReserve(team)>0||
            Units.Count(u=>u.Team==team&&u.Ready&&!u.Building&&u.Armed)<4)return 0;
        if(Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&!u.Building&&u.Armed&&CanSee(team,u)&&
            u.Position.DistanceSquaredTo(Base(team).Position)<49))return 0;
        // $400 for the cast and $250 left for operations. Lost vision or an emergency releases savings.
        return 650;
    }
}
