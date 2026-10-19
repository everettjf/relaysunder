// ComputerNavy.cs — 判断海军经济条件并规划船厂与舰队生产。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：PlannedShipyard、RecruitComputerNavy。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：判断海军经济条件并规划船厂与舰队生产；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    private float NavalPlanningAt=>AdaptiveParticipantLayout&&Rules.EarlyNavalPatrol?90:AdaptiveParticipantLayout&&Rules.EarlierNavalPlanning?120:180;
    internal bool NavalCapacityPlan(int team)=>Water.Count>0&&Has(team,Kind.Factory)&&Has(team,Kind.Refinery)&&CountWithQueues(team,Kind.Harvester)>=2;
    internal bool NavalEconomyReady(int team)=>Time>=NavalPlanningAt&&NavalCapacityPlan(team);
    internal Kind? PlannedShipyard(int team)
    {
        if(!NavalEconomyReady(team)||Teams[team].Credits<Content.Get(Kind.Shipyard).Cost+350||
            Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Shipyard))return null;
        // Technology/funds are site-independent. Only current construction regions can
        // contain a legal yard; probing every atlas cell repeated these checks per owner.
        if(BuildRequirement(team,Kind.Shipyard)!="")return null;
        // The same placement index the construction scan uses: nothing moves, spawns or dies while the
        // candidates are probed, and this probe ran every director turn at 14 ms per owner on a coastal map.
        bool site;
        BeginPlacementScan();
        try
        {
            site=ComputerBuildCandidates(team,Base(team).Position)
                .Any(position=>BuildSiteRequirement(team,Kind.Shipyard,position)=="");
        }
        finally{EndPlacementScan();}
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
