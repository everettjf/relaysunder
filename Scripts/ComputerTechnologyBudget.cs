using System;
using System.Linq;
using Godot;
namespace SignalFront;
public sealed partial class Simulation
{
    internal int ComputerTechnologyReserve(int team)
    {
        if(Time<180||!Has(team,Kind.Factory)||!Has(team,Kind.Refinery)||CountWithQueues(team,Kind.Harvester)<2||
            ReservedMobileCount(team)>=Difficulties.Get(DifficultyFor(team)).ArmyTarget)return 0;
        // Survival and economic recovery outrank a new technology purchase.
        if(Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&!u.Building&&u.Armed&&CanSee(team,u)&&
            u.Position.DistanceSquaredTo(Base(team).Position)<49))return 0;
        int fleetTarget=DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2;
        if(NavalEconomyReady(team)&&CountWithQueues(team,Kind.Tidebreaker)<fleetTarget)
        {
            var yard=Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.Shipyard);
            if(yard!=null)return Content.Get(Kind.Tidebreaker).Cost+350;
            bool site=Enumerable.Range(0,Width).Any(x=>Enumerable.Range(0,Height).Any(y=>BuildSiteRequirement(team,Kind.Shipyard,new Vector2(x,y))==""));
            if(site)return Content.Get(Kind.Shipyard).Cost+350;
        }
        if(Time>=240&&CountWithQueues(team,Kind.Atlas)==0&&Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&u.Building&&CanSee(team,u)))
            return Content.Get(Kind.Atlas).Cost+350;
        return 0;
    }
}
