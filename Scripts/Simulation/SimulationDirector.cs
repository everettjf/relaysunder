// SimulationDirector.cs — 按节奏协调电脑经济、生产、防御与阵营规划。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ComputerTick。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// 本分文件负责：按节奏协调电脑经济、生产、防御与阵营规划；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    // Exposed for the rule suite: the director normally runs on its own cadence inside Tick.
    internal void RunComputerDirectorForTest()=>ComputerTick();
    // Capture construction reach once on the game thread. A planning pass stops at its
    // first successful build, so no area changes while these candidates are consumed.
    // Preserve the former distance/X/Y traversal, including ties, for every legal site.
    internal IEnumerable<Vector2> ComputerBuildCandidates(int team,Vector2 anchor)
    {
        var areas=BuildAreas(team).ToArray();
        int minX=Math.Clamp((int)MathF.Floor(areas.Min(a=>a.Center.X-a.Radius)),0,Width-1);
        int maxX=Math.Clamp((int)MathF.Ceiling(areas.Max(a=>a.Center.X+a.Radius)),0,Width-1);
        int minY=Math.Clamp((int)MathF.Floor(areas.Min(a=>a.Center.Y-a.Radius)),0,Height-1);
        int maxY=Math.Clamp((int)MathF.Ceiling(areas.Max(a=>a.Center.Y+a.Radius)),0,Height-1);
        // Bound the traversal before creating candidate objects. Merely filtering the
        // full atlas still visited tens of thousands of cells for each owner's turn.
        bool InCapturedArea(Vector2 point)
        {
            foreach(var area in areas)
                if(point.DistanceSquaredTo(area.Center)<=area.Radius*area.Radius)return true;
            return false;
        }
        // Equally near sites used to be taken in scan order, lowest x first. A base in the west therefore built to
        // its rear and a base in the east built towards the map centre, onto its own ore lane and factory exits:
        // in mirrored matches the eastern start fielded ten to twenty fewer units (FactionMatrixAudit with
        // --matrix-swap-spawns: the deficit follows the start, not the owner). From revision 35 a tie goes to the
        // site further from the map centre, so every start builds to its rear and the two sides mirror each other.
        var outward=anchor-new Vector2(Width*.5f,Height*.5f);
        outward=Rules.MirroredBuildSites&&outward.LengthSquared()>.01f?outward.Normalized():Vector2.Zero;
        return from x in Enumerable.Range(minX,maxX-minX+1)
               from y in Enumerable.Range(minY,maxY-minY+1)
               let position=new Vector2(x,y)
               where InCapturedArea(position)
               orderby position.DistanceSquaredTo(anchor),-(position-anchor).Dot(outward)
               select position;
    }
    private void ComputerTick()
    {
        if(!ComputerEnabled)return;
        if(Participants==null){if(Time<directorAt)return;directorAt=Time+Difficulties.Get(Difficulty).DirectorInterval;ComputerTick(1);return;}
        foreach(var player in Participants.Players)
        {
            int team=player.Id;
            if(!IsComputer(team)||Time<directorTimes[team])continue;
            directorTimes[team]=Time+Difficulties.Get(DifficultyFor(team)).DirectorInterval;
            ComputerTick(team);
        }
    }
    private void ComputerTick(int team)
    {
#if DIAGNOSTICS
        long directorPhaseStarted=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        TickComputerOffices(team);
#if DIAGNOSTICS
        MeasureStepPhase("directorOffices",ref directorPhaseStarted);
#endif
        var pressure=PressureFor(DifficultyFor(team));
        pressure=pressure with {RecruitAt=Math.Max(10,pressure.RecruitAt+RulesFor(team).RecruitShift)};
        TryRuleExpansion(team);
#if DIAGNOSTICS
        MeasureStepPhase("directorRuleExpansion",ref directorPhaseStarted);
#endif
        if(FundRelayRecovery(team)){
#if DIAGNOSTICS
            MeasureStepPhase("directorRelayRecovery",ref directorPhaseStarted);
#endif
            return;}
        if(TryRecoverMiningExpansion(team)){
#if DIAGNOSTICS
            MeasureStepPhase("directorMiningRecovery",ref directorPhaseStarted);
#endif
            return;}
        bool recovering=ReserveRecoveryFunds(team);
        if(!recovering&&RecruitRecoveryMedic(team,pressure.ArmyTarget,pressure.QueueDepth)){
#if DIAGNOSTICS
            MeasureStepPhase("directorRecoveryMedic",ref directorPhaseStarted);
#endif
            return;}
#if DIAGNOSTICS
        MeasureStepPhase("directorRecovery",ref directorPhaseStarted);
#endif
        var plan=recovering?new[]{Kind.Refinery,Kind.PowerPlant}:new[]{Kind.PowerPlant,Kind.Refinery,Kind.Barracks,Kind.Factory};
        Kind? need=plan.Where(k=>k!=Kind.Refinery||PotentialMiningIncome(team)||NeedsOreDelivery(team)).Where(k=>!Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==k)).Select(k=>(Kind?)k).FirstOrDefault();
        if(need==null&&Supply(team)<Demand(team)+20&&!Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.PowerPlant&&!u.Ready))need=Kind.PowerPlant;
        if(need==null&&!recovering&&Has(team,Kind.Barracks)&&!Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Sentinel)&&Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Airborne&&CanSee(team,u)))need=Kind.Sentinel;
#if DIAGNOSTICS
        MeasureStepPhase("needsBase",ref directorPhaseStarted);
#endif
        if(need==null&&!recovering)need=PlannedMissileDefense(team);
#if DIAGNOSTICS
        MeasureStepPhase("needsMissile",ref directorPhaseStarted);
#endif
        bool airEconomy=!recovering&&Has(team,Kind.Factory)&&CountWithQueues(team,Kind.Harvester)>=2;
        int scoutTarget=DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2;
        if(need==null&&airEconomy&&Time>pressure.RecruitAt+45&&Teams[team].Credits>=Content.Get(Kind.DroneBay).Cost+350&&!Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.DroneBay))need=Kind.DroneBay;
        // One drone bay builds about ten aircraft in eight minutes whatever the budget; an Air personality adds a second.
        if(need==null&&airEconomy&&RulesFor(team).AirWing>0&&Time>pressure.RecruitAt+150&&Teams[team].Credits>=Content.Get(Kind.DroneBay).Cost+350&&
            Units.Count(u=>u.Alive&&u.Team==team&&u.Kind==Kind.DroneBay)==1)need=Kind.DroneBay;
        if(need==null&&!recovering)need=PlannedShipyard(team);
#if DIAGNOSTICS
        MeasureStepPhase("needsShipyard",ref directorPhaseStarted);
#endif
        // Ground defense follows the strategic investment: a coastal economy still answers its
        // shipyard first, while a land map has no shipyard plan and reaches the turret at once.
        if(need==null&&!recovering)need=PlannedGroundDefense(team);
#if DIAGNOSTICS
        MeasureStepPhase("needsGround",ref directorPhaseStarted);
#endif
        if(need==null&&!recovering)need=PlannedPhotonDefense(team);
#if DIAGNOSTICS
        MeasureStepPhase("needsPhoton",ref directorPhaseStarted);
#endif
        // A faction-specific priority list avoids reserving construction for foreign technology.
        if(need==null&&!recovering)need=PlannedFactionSuperweapon(team);
        int airDefenseReserve=0;
#if DIAGNOSTICS
        MeasureStepPhase("directorNeeds",ref directorPhaseStarted);
#endif
        // Site-independent failures cannot become valid by scanning another tile.
        // Sentinel still scans legal sites to retain its existing defense budget reservation.
        if(need!=null&&(need==Kind.Sentinel||BuildRequirement(team,need.Value)==""))
        {
            var offsets=new[]{new Vector2(-1,3),new Vector2(-3,3),new Vector2(-3,0),new Vector2(0,-3),new Vector2(-3,-3),new Vector2(-5,1),new Vector2(-5,-2),new Vector2(-1,-5)};
            var home=Base(team).Position;
            if(Participants!=null&&RadialBuildSites)
            {
                var inward=(RelayPosition-home).Normalized();var tangent=new Vector2(-inward.Y,inward.X);
                // The offsets were rotated about the core, so two starts facing each other laid their bases out as
                // half-turns of one another. Structure footprints (long factories, L-shaped refineries) and the order
                // production exits are tried do not turn with them, so one layout suited them and its half-turn did not:
                // in mirrored matches on the two-player atlas maps the western start peaked at 57 to 67 units and the
                // eastern at 43, and turning both layouts over swapped the two (44 against 63 to 86). From revision 35
                // the layout is reflected instead: the tangent always takes the side with the greater y.
                if(Rules.MirroredBuildSites&&(tangent.Y<-.001f||MathF.Abs(tangent.Y)<=.001f&&tangent.X<0))tangent=-tangent;
                offsets=offsets.Select(off=>inward*off.X+tangent*off.Y).ToArray();
            }
            var anchor=need is Kind.PhotonArray or Kind.Turret?home+(EnemyBase(team).Position-home).Normalized()*3:home;
            var fallback=ComputerBuildCandidates(team,anchor);
            var sites=need==Kind.Sentinel&&!LegacyAirDefensePlacement?AirDefenseSites(team,fallback):need is Kind.PhotonArray or Kind.Aegis or Kind.Turret?fallback:offsets.Select(off=>home+off).Concat(fallback);
            if(Participants!=null&&RadialBuildSites&&need==Kind.Refinery)
            {
                // Use only known nonempty deposits; construction legality still protects
                // mineral clearance, visibility, building spacing and the core radius.
                var deposit=Ores.Where(o=>IsExplored(team,o.Position)&&KnownOreAmount(team,o)>0)
                    .OrderBy(o=>o.Position.DistanceSquaredTo(home)).ThenBy(o=>o.Id).FirstOrDefault();
                if(deposit!=null)sites=fallback.OrderBy(p=>p.DistanceSquaredTo(deposit.Position)).ThenBy(p=>p.DistanceSquaredTo(home));
            }
#if DIAGNOSTICS
            long sitePhaseStarted=StepMeasured==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            // The owner-level requirement is fixed for the whole scan (nothing in it changes until a build
            // succeeds, which ends the scan). When it is unmet - only a Sentinel reaches here that way - no site can
            // be built and the scan's only effect is the air-defence reservation at the first legal site, so it
            // stops there; otherwise each site is tested for the site requirement alone. Same sites, same order,
            // same first build as calling Build on every site.
            bool ownerReady=BuildRequirement(team,need.Value)=="";
            BeginPlacementScan();
            try
            {
            foreach(var site in sites)
            {
#if DIAGNOSTICS
                MeasureStepPhase("directorSiteEnumeration",ref sitePhaseStarted);
#endif
                if(need==Kind.Sentinel&&BuildSiteRequirement(team,need.Value,site)=="")airDefenseReserve=Content.Get(Kind.Sentinel).Cost;
                bool built=ownerReady&&BuildAtCheckedSite(team,need.Value,site);
#if DIAGNOSTICS
                MeasureStepPhase("directorBuildCall",ref sitePhaseStarted);
#endif
                if(built){airDefenseReserve=0;break;}
                if(!ownerReady&&airDefenseReserve>0)break;
            }
            }
            finally{EndPlacementScan();}
#if DIAGNOSTICS
            // Empty enumerations still do their filtering/ranking work before returning false.
            MeasureStepPhase("directorSiteEnumeration",ref sitePhaseStarted);
#endif
        }
#if DIAGNOSTICS
        MeasureStepPhase("directorConstruction",ref directorPhaseStarted);
#endif
        var supportTarget=recovering?null:ComputerSupportTarget(team);
        int supportReserve=ComputerSupportReserve(team,supportTarget);
        if(supportTarget!=null&&Teams[team].Credits>=SupportCastBudget(team,supportTarget)&&
            CastSupport(team,supportTarget.Position,out _))supportReserve=0;
#if DIAGNOSTICS
        MeasureStepPhase("directorSupport",ref directorPhaseStarted);
#endif
        TickComputerStorm(team);
        TickComputerSignalStorm(team);
        TickComputerWarhead(team);
        TickComputerChronoField(team);
        TickComputerTransport(team);
#if DIAGNOSTICS
        MeasureStepPhase("directorPowers",ref directorPhaseStarted);
#endif
        if(!recovering&&ComputerTechnologyReserve(team)==0&&supportReserve==0)ExpandComputer(team);
        if(!recovering)RecruitComputerNavy(team,pressure.ArmyTarget,pressure.QueueDepth);
#if DIAGNOSTICS
        MeasureStepPhase("directorExpansion",ref directorPhaseStarted);
#endif
        int nonNavalLimit=pressure.ArmyTarget-(!recovering&&NavalCapacityPlan(team)?Math.Max(0,(DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2)-CountWithQueues(team,Kind.Tidebreaker)):0);
        bool missilePlan=airEconomy&&Time>=240&&Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Building&&u.Kind!=Kind.Wall&&CanSee(team,u));
        if(missilePlan&&CountWithQueues(team,Kind.Atlas)<1&&Teams[team].Credits>=Content.Get(Kind.Atlas).Cost+350&&ReservedMobileCount(team)<nonNavalLimit)
        {
            var factory=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.Factory&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(factory!=null)Enqueue(team,Kind.Atlas,factory.Id,out _);
        }
        // An Air personality keeps a strike wing: more of every aircraft, with the ground army leaving room for it.
        int airWing=airEconomy?RulesFor(team).AirWing:0;
        bool airThreat=Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Airborne&&CanSee(team,u));
        int technologyReserve=recovering?0:Math.Max(airDefenseReserve,Math.Max(ComputerTechnologyReserve(team),supportReserve));
        if(!recovering&&!HomeThreatened(team))technologyReserve=Math.Max(technologyReserve,RulesFor(team).Reserve);
        int groundReserve=technologyReserve;
        // Ground production spends every credit as it arrives, so a strike wing never got its turn in a real match
        // (three aircraft at eight minutes). While the wing is short, an Air personality's
        // ground production (only) leaves the price of an aircraft in the bank.
        if(airWing>0&&!recovering&&!HomeThreatened(team)&&Has(team,Kind.DroneBay)&&Time>150&&
            (CountWithQueues(team,Kind.Hornet)<2+airWing*2||CountWithQueues(team,Kind.Skyhammer)<1+airWing||CountWithQueues(team,Kind.Marauder)<1+airWing))
            groundReserve=Math.Max(technologyReserve,750);
        if(airEconomy&&airThreat&&Time>=180&&Teams[team].Credits>=Content.Get(Kind.Kestrel).Cost+350&&CountWithQueues(team,Kind.Kestrel)<1+airWing&&ReservedMobileCount(team)<nonNavalLimit)
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Kestrel,bay.Id,out _);
        }
        if(airEconomy&&Time>pressure.RecruitAt+45&&Teams[team].Credits>=Content.Get(Kind.Wisp).Cost+Math.Max(350,technologyReserve)&&CountWithQueues(team,Kind.Wisp)<scoutTarget&&ReservedMobileCount(team)<nonNavalLimit)
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Wisp,bay.Id,out _);
        }
        if(airEconomy&&Time>200&&Teams[team].Credits>=Content.Get(Kind.Skyhammer).Cost+Math.Max(400,technologyReserve)&&
            CountWithQueues(team,Kind.Skyhammer)<1+airWing&&Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&u.Building&&u.Kind!=Kind.Wall&&CanSee(team,u))&&
            ReservedMobileCount(team)<nonNavalLimit&&Has(team,Kind.Factory))
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Skyhammer,bay.Id,out _);
        }
        if(airEconomy&&Time>240&&Teams[team].Credits>=Content.Get(Kind.Marauder).Cost+Math.Max(400,technologyReserve)&&
            CountWithQueues(team,Kind.Marauder)<1+airWing&&Units.Any(u=>u.Ready&&AreHostile(u.Team,team)&&!u.Building&&!u.Airborne&&CanSee(team,u))&&
            ReservedMobileCount(team)<nonNavalLimit&&Has(team,Kind.Barracks))
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Marauder,bay.Id,out _);
        }
        int plannedRaiders=(DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2)+airWing*2;
        int raiderTarget=Time>150?plannedRaiders:0;
        if(airEconomy&&Teams[team].Credits>=Content.Get(Kind.Hornet).Cost+Math.Max(350,technologyReserve)&&CountWithQueues(team,Kind.Hornet)<raiderTarget&&ReservedMobileCount(team)<nonNavalLimit)
        {
            var bay=Units.FirstOrDefault(u=>u.Team==team&&u.Kind==Kind.DroneBay&&u.Ready&&u.Queue.Count<pressure.QueueDepth);
            if(bay!=null)Enqueue(team,Kind.Hornet,bay.Id,out _);
        }
        int groundLimit=pressure.ArmyTarget-(!recovering&&NavalCapacityPlan(team)?Math.Max(0,(DifficultyFor(team)==OpponentDifficulty.Relaxed?1:2)-CountWithQueues(team,Kind.Tidebreaker)):0)-(missilePlan?Math.Max(0,1-CountWithQueues(team,Kind.Atlas)):0)-(airEconomy&&airThreat&&Time>=180?Math.Max(0,1-CountWithQueues(team,Kind.Kestrel)):0)-(airEconomy?Math.Max(0,scoutTarget-CountWithQueues(team,Kind.Wisp))+Math.Max(0,plannedRaiders-CountWithQueues(team,Kind.Hornet)):0)
            -(airWing>0&&Time>200?Math.Max(0,airWing-CountWithQueues(team,Kind.Skyhammer)+1)+Math.Max(0,airWing-CountWithQueues(team,Kind.Marauder)+1):0);
        int harvesterTarget=ComputerHarvesterTarget(team);
        foreach(var b in Units.Where(u=>u.Team==team&&u.Ready&&u.Queue.Count<pressure.QueueDepth).ToArray())
        {
            if(b.Kind==Kind.Refinery&&PotentialMiningIncome(team)&&CountWithQueues(team,Kind.Harvester)<harvesterTarget&&ReservedMobileCount(team)<pressure.ArmyTarget)Enqueue(team,Kind.Harvester,b.Id,out _);
            var infantry=Teams[team].Produced%(RuleSetFor(team)==RuleSet.Counterattack?2:3)==(RuleSetFor(team)==RuleSet.Counterattack?1:2)?Kind.Rocket:Kind.Infantry;
            if(StrategyFor(team)?.Production=="armor")infantry=Kind.Rocket;
            if(!recovering&&Time>pressure.RecruitAt&&ReservedMobileCount(team)<groundLimit&&b.Kind==Kind.Barracks&&Teams[team].Credits>180&&Teams[team].Credits>=Content.Get(infantry).Cost+groundReserve)Enqueue(team,infantry,b.Id,out _);
            var vehicle=Teams[team].Produced%5==4?Kind.Medic:Teams[team].Produced%5==3?Kind.Artillery:Kind.Tank;
            if(StrategyFor(team)?.Production=="siege"&&Teams[team].Produced%3==0)vehicle=Kind.Artillery;
            if(Rules.CounterVehicleProduction)vehicle=ComputerVehicleChoice(team);
            if(b.Kind==Kind.Factory)vehicle=GroundStrikeVehicleRecruit(team,vehicle);
            if(!recovering&&(DifficultyFor(team)==OpponentDifficulty.Standard||Time>pressure.RecruitAt)&&ReservedMobileCount(team)<groundLimit&&b.Kind==Kind.Factory&&Teams[team].Credits>=Content.Get(vehicle).Cost+groundReserve)Enqueue(team,vehicle,b.Id,out _);
        }
#if DIAGNOSTICS
        MeasureStepPhase("directorRecruit",ref directorPhaseStarted);
#endif
    }
}
