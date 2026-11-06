// ComputerTechnologyBudget.cs — 按存活及排队兵种决定车辆补充与科技储备。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ComputerVehicleChoice、ComputerTechnologyReserve。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// 本分文件负责：按存活及排队兵种决定车辆补充与科技储备；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal Kind ComputerVehicleChoice(int team)
    {
        int tanks=CountWithQueues(team,Kind.Tank),repairs=CountWithQueues(team,Kind.Medic),siege=CountWithQueues(team,Kind.Artillery);
        // Count surviving and queued roles: losses must be replenished, and other producers
        // must not advance the factory's composition sequence.
        if(tanks<2)return Kind.Tank;
        if(PrismTechnology&&Teams[team].Faction==Faction.Bastion&&tanks>=3&&Has(team,Kind.PhotonArray)&&
            Teams[team].Credits>=Content.Get(Kind.PrismTank).Cost&&CountWithQueues(team,Kind.PrismTank)<Math.Max(1,tanks/4))return Kind.PrismTank;
        if(repairs==0)return Kind.Medic;
        if(Rules.SiegeBudget&&tanks>=4&&siege==0)return Kind.Artillery;
        bool exposedStructures=Units.Any(u=>u.Ready&&u.Building&&u.Kind!=Kind.Wall&&AreHostile(team,u.Team)&&CanSee(team,u));
        int tankScreen=Teams[team].Faction==Faction.Resonance?2:3;
        if((exposedStructures||StrategyFor(team)?.Production=="siege")&&siege<Math.Max(1,tanks/tankScreen))return Kind.Artillery;
        if(repairs<Math.Max(1,tanks/4))return Kind.Medic;
        return Kind.Tank;
    }
    internal int ComputerTechnologyReserve(int team)
    {
        if(Time<NavalPlanningAt||!Has(team,Kind.Factory)||!Has(team,Kind.Refinery)||CountWithQueues(team,Kind.Harvester)<2||
            ReservedMobileCount(team)>=Difficulties.Get(DifficultyFor(team)).ArmyTarget)return 0;
        // Survival and economic recovery outrank a new technology purchase.
        if(Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&!u.Building&&u.Armed&&CanSee(team,u)&&
            u.Position.DistanceSquaredTo(Base(team).Position)<49))return 0;
        int fleetTarget=DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2;
        if(NavalEconomyReady(team)&&CountWithQueues(team,Kind.Tidebreaker)<fleetTarget)
        {
            var yard=Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.Shipyard);
            if(yard!=null)return Content.Get(Kind.Tidebreaker).Cost+350;
            if(ShipyardSiteAvailable(team))return Content.Get(Kind.Shipyard).Cost+350;
        }
        if(Time>=240&&CountWithQueues(team,Kind.Atlas)==0&&Units.Any(u=>AreHostile(u.Team,team)&&u.Ready&&u.Building&&u.Kind!=Kind.Wall&&CanSee(team,u)))
            return Content.Get(Kind.Atlas).Cost+350;
        return 0;
    }
    // Whether any cell can take a shipyard right now (site rules only; funds and technology are not part of it).
    // This used to test every cell of the map for each computer owner on every director turn: 76,800 probes on a
    // 320 x 240 atlas, never stopping early while no shore lay inside the owner's construction reach, which is
    // most of the opening on river and island maps. In the 2026-11 preview matches it made the director cost
    // 47-78 ms a step on Five Rivers Republic and Crown of Islands (over 200 ms in minutes three and four).
    // A site must pass InBuildArea, the same predicate ComputerBuildCandidates uses to bound its cells, so the
    // candidates hold every cell the whole-map scan could accept and the answer is unchanged; the placement
    // index (as in PlannedShipyard) only accelerates the occupancy tests.
    internal bool ShipyardSiteAvailable(int team)
    {
        if(!BuildAreas(team).Any())return false;
        bool nested=placementIndexValid;
        if(!nested)BeginPlacementScan();
        try{return ComputerBuildCandidates(team,Base(team).Position).Any(position=>BuildSiteRequirement(team,Kind.Shipyard,position)=="");}
        finally{if(!nested)EndPlacementScan();}
    }
}
