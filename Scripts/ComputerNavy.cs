using Godot;
using System;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    private float NavalPlanningAt=>AdaptiveParticipantLayout&&ParticipantRulesRevision>=5?90:AdaptiveParticipantLayout&&ParticipantRulesRevision>=4?120:180;
    internal bool NavalCapacityPlan(int team)=>Water.Count>0&&Has(team,Kind.Factory)&&Has(team,Kind.Refinery)&&CountWithQueues(team,Kind.Harvester)>=2;
    internal bool NavalEconomyReady(int team)=>Time>=NavalPlanningAt&&NavalCapacityPlan(team);
    internal Kind? PlannedShipyard(int team)
    {
        if(!NavalEconomyReady(team)||Teams[team].Credits<Content.Get(Kind.Shipyard).Cost+350||
            Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Shipyard))return null;
        bool site=Enumerable.Range(0,Width).Any(x=>Enumerable.Range(0,Height).Any(y=>CanBuild(team,Kind.Shipyard,new(x,y))==""));
        if(!site)return null;
        int committed=Units.Where(u=>u.Alive&&u.Team==team).Sum(u=>Math.Max(0,-Content.Get(u.Kind).Power));
        if(Supply(team)<committed+25)return Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PowerPlant&&!u.Ready)?null:Kind.PowerPlant;
        return Kind.Shipyard;
    }
    private void RecruitComputerNavy(int team,int armyLimit,int queueDepth)
    {
        int target=DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2;
        if(!NavalEconomyReady(team)||CountWithQueues(team,Kind.Tidebreaker)>=target||ReservedMobileCount(team)>=armyLimit||
            Teams[team].Credits<Content.Get(Kind.Tidebreaker).Cost+350)return;
        var yard=Units.FirstOrDefault(u=>u.Ready&&u.Team==team&&u.Kind==Kind.Shipyard&&u.Queue.Count<queueDepth);
        if(yard!=null)Enqueue(team,Kind.Tidebreaker,yard.Id,out _);
    }
}
