// AgentSessionCandidates.cs — 为代理枚举建造、生产、采矿和战术候选，限制可选目标与资源操作。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：Decide、AddBuildingCandidates、AddProductionCandidates、AddMinerCandidates。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
namespace SignalFront;
/// <summary>外部代理会话的候选生成分区；与观察和提交逻辑共享同一会话状态。</summary>
public sealed partial class AgentSession
{
    public AgentDecision Decide()
    {
        var s=World;var choices=new List<AgentCandidate>();
        void Add(string id,string channel,string label,string action,Kind kind=Kind.Infantry,int producer=-1,int target=-1,Vector2? point=null,Unit[]? units=null)
        {
            units??=Array.Empty<Unit>();var p=point??Vector2.Zero;
            choices.Add(new(id,channel,label,action,kind,producer,target,p.X,p.Y,units.Select(u=>u.Id).ToArray(),units.Select(u=>u.Revision).ToArray()));
        }
        bool hasRefinery=s.Units.Any(u=>u.Team==Owner&&u.Kind==Kind.Refinery&&u.Ready);
        bool hasMiner=s.Units.Any(u=>u.Team==Owner&&u.Kind==Kind.Harvester&&u.Ready);
        bool hasBarracks=s.Units.Any(u=>u.Team==Owner&&u.Kind==Kind.Barracks&&u.Ready);
        bool hasFactory=s.Units.Any(u=>u.Team==Owner&&u.Kind==Kind.Factory&&u.Ready);
        var unfinishedCore=s.Units.FirstOrDefault(u=>u.Alive&&u.Team==Owner&&u.Construction>0&&u.Kind is Kind.Refinery or Kind.PowerPlant or Kind.Barracks or Kind.Factory);
        string waitEconomy=unfinishedCore!=null
            ?$"Wait for existing {unfinishedCore.Kind} {unfinishedCore.Id} to finish ({unfinishedCore.Construction:F0}s remaining); do not cancel and rebuild it"
            :!hasRefinery&&s.Teams[Owner].Credits>=Content.Get(Kind.Refinery).Cost
            ?$"Wait: leave {s.Teams[Owner].Credits:F0} credits unused without a working refinery; starting funds will run out"
            :!hasMiner&&hasRefinery&&s.Teams[Owner].Credits>=Content.Get(Kind.Harvester).Cost
                ?$"Wait: leave {s.Teams[Owner].Credits:F0} credits unused without a working harvester"
                :!hasBarracks&&s.Teams[Owner].Credits>=Content.Get(Kind.Barracks).Cost
                    ?$"Wait: leave {s.Teams[Owner].Credits:F0} credits unused with no barracks; factory and tanks remain locked"
                    :!hasFactory&&s.Teams[Owner].Credits>=Content.Get(Kind.Factory).Cost
                        ?$"Wait: leave {s.Teams[Owner].Credits:F0} credits unused with no vehicle factory or armor production"
                        :$"Save {s.Teams[Owner].Credits:F0} credits and keep existing production";
        Add("economy_wait","economy",waitEconomy,"wait");
        var idleRecruiters=s.Units.Count(u=>u.Team==Owner&&u.Ready&&u.Queue.Count==0&&u.Kind is Kind.Barracks or Kind.Factory or Kind.Refinery or Kind.DroneBay or Kind.Shipyard);
        Add("production_wait","production",idleRecruiters>0?$"Wait with {idleRecruiters} idle production buildings; no new units will enter their queues":"Keep current production queues","wait");
        foreach(var channel in new[]{"workers","tactics"})Add(channel+"_wait",channel,"Keep existing orders","wait");
        if(s.Participants?.Players[Owner].RuleBaseline==true)
        {
            Add("strategy_wait","strategy","Keep the current rule strategy","wait");
            if(openingPlan!=null&&(s.StrategyFor(Owner) is not { } currentPlan||currentPlan.Until-s.Time<=8))
            {
                int enemy=s.Participants.Players.Where(p=>s.Lifecycle!.IsActive(p.Id)&&s.AreHostile(Owner,p.Id))
                    .OrderBy(p=>p.Id).Select(p=>p.Id).FirstOrDefault(-1);
                if(enemy>=0)
                {
                    if(openingPlan.Production=="armor")Add("strategy_armor","strategy",openingPlan.Evidence+"; choose anti-vehicle rockets","strategy",target:enemy);
                    if(openingPlan.Production=="siege")Add("strategy_siege","strategy",openingPlan.Evidence+"; choose artillery","strategy",target:enemy);
                }
            }
        }
        if(Active)
        {
            var home=s.Base(Owner).Position;
            AddBuildingCandidates(s,home,hasRefinery,Add);
            AddProductionCandidates(s,Add);
            AddMinerCandidates(s,Add);
            AddTacticalCandidates(s,home,Add);
            AddOfficeCandidates(Add);
        }
        // The Laya seat delegates routine execution to the same rule AI as its opponent.
        // Its model selects a bounded production plan instead of interrupting every
        // harvester, factory and squad with overlapping direct orders.
        if(s.Participants?.Players[Owner].RuleBaseline==true)
            choices.RemoveAll(c=>c.Channel!="strategy");
        foreach(var key in snapshots.Where(p=>s.Time-p.Value.At>20).Select(p=>p.Key).ToArray())snapshots.Remove(key);
        if(snapshots.Count>=32)snapshots.Remove(snapshots.Keys.First());
        var packet=new AgentDecision(Guid.NewGuid().ToString("N"),s.TickIndex,Observe(),choices.ToArray());snapshots[packet.Snapshot]=(packet,s.Time);return packet;
    }
    private delegate void AddCandidate(string id,string channel,string label,string action,Kind kind=Kind.Infantry,int producer=-1,int target=-1,Vector2? point=null,Unit[]? units=null);
    private void AddBuildingCandidates(Simulation s,Vector2 home,bool hasRefinery,AddCandidate Add)
    {
        foreach(var kind in Content.Buildings)
        {
            // Walls are laid as lines from the sidebar; a single model-placed segment would only clutter the base.
            if(kind==Kind.Wall||s.BuildRequirement(Owner,kind)!="")continue;
            if(s.Units.Any(u=>u.Alive&&u.Team==Owner&&u.Kind==kind&&u.Construction>0))continue;
            if(!buildSites.TryGetValue(kind,out var site)||s.CanBuild(Owner,kind,site)!="")
            {
                var knownOre=s.Ores.Where(o=>s.IsExplored(Owner,o.Position)&&s.KnownOreAmount(Owner,o)>0).ToArray();
                var ordered=(from x in Enumerable.Range(0,s.Width) from y in Enumerable.Range(0,s.Height)
                    let p=new Vector2(x,y) where s.IsExplored(Owner,p)
                    orderby kind==Kind.Refinery?knownOre.Select(o=>o.Position.DistanceSquaredTo(p)).DefaultIfEmpty(100000).Min():p.DistanceSquaredTo(home)
                    select p);
                int siteLimit=kind is Kind.Refinery or Kind.Shipyard or Kind.Turret?3:2;
                var sites=new List<Vector2>();
                foreach(var point in ordered)
                {
                    if(sites.Any(existing=>existing.DistanceSquaredTo(point)<16)||s.CanBuild(Owner,kind,point)!="")continue;
                    sites.Add(point);if(sites.Count==siteLimit)break;
                }
                if(sites.Count==0)continue;
                site=sites[0];buildSites[kind]=site;alternateBuildSites[kind]=sites.Skip(1).ToArray();
            }
            var def=Content.Get(kind);int existing=s.Units.Count(u=>u.Alive&&u.Team==Owner&&u.Kind==kind);
            Add("build_"+kind,"economy",$"Build {kind} at ({site.X:0},{site.Y:0}): cost {def.Cost}, power {def.Power}, existing {existing}, prerequisite {def.Prereq}; {(kind==Kind.Refinery&&!hasRefinery?"required to convert mined ore to income":kind==Kind.PowerPlant&&s.Supply(Owner)<s.Demand(Owner)?"restores full-power production":"expands capability")}","build",kind,point:site);
            if(alternateBuildSites.TryGetValue(kind,out var alternatives))
                for(int i=0;i<alternatives.Length;i++)if(s.CanBuild(Owner,kind,alternatives[i])=="")
                    Add($"build_{kind}_{i+1}","economy",$"Alternate {kind} site ({alternatives[i].X:0},{alternatives[i].Y:0}): cost {def.Cost}, existing {existing}; choose position for defense, route or expansion","build",kind,point:alternatives[i]);
        }
    }

    private void AddProductionCandidates(Simulation s,AddCandidate Add)
    {
        foreach(var kind in Content.Troops)
        {
            var producer=s.Units.FirstOrDefault(u=>u.Team==Owner&&u.Ready&&u.Kind==Content.Get(kind).Producer&&u.Queue.Count<2&&s.RecruitmentRequirement(Owner,kind,u.Id)=="");
            if(producer!=null)Add("train_"+kind,"production",$"Produce {kind}: cost {Content.Get(kind).Cost}, producer {producer.Id}","train",kind,producer.Id);
        }
        foreach(var building in s.Units.Where(u=>u.Alive&&u.Team==Owner&&u.Building&&u.Kind is not (Kind.Base or Kind.Wall)).OrderBy(u=>u.Id))
        {
            if(EmergencyConstructionRefund(building))
                Add("cancel_build_"+building.Id,"economy",$"Emergency cash: cancel unfinished {building.Kind} {building.Id} for 75% refund to restore mining income","cancel-build",target:building.Id);
            if(building.Queue.Count>0)
                Add("cancel_queue_"+building.Id,"production",$"Cancel last queued {building.Queue[^1].Kind} at {building.Kind} {building.Id}; full unit refund","cancel-queue",kind:building.Queue[^1].Kind,target:building.Id);
            if(building.Ready)
            {
                if(building.RepairEnabled||building.Hp<building.MaxHp*.75f)
                    Add("repair_"+building.Id,"economy",$"Turn {(building.RepairEnabled?"off":"on")} paid repair for {building.Kind} {building.Id}, health {building.Hp:F0}/{building.MaxHp:F0}","repair-setting",producer:building.RepairEnabled?1:0,target:building.Id);
                if(CanOfferSale(building))Add("sell_"+building.Id,"economy",$"Sell {building.Kind} {building.Id}; removes this structure and its production","sell",target:building.Id);
                if(building.Kind==Kind.Refinery)
                {
                    var ore=s.Ores.Where(o=>s.IsExplored(Owner,o.Position)&&s.KnownOreAmount(Owner,o)>0&&o.Position.DistanceTo(building.Position)<5)
                        .OrderBy(o=>o.Position.DistanceSquaredTo(building.Position)).FirstOrDefault();
                    if(ore!=null&&building.MiningRally!=ore.Id)
                        Add("rally_ore_"+building.Id,"economy",$"Route new harvesters from refinery {building.Id} to known ore {ore.Id}","set-rally",target:building.Id,point:ore.Position);
                }
                else if(Content.Troops.Any(k=>Content.Get(k).Producer==building.Kind))
                {
                    var destination=building.Kind==Kind.Shipyard?
                        s.Water.OrderBy(cell=>((Vector2)cell).DistanceSquaredTo(s.RelayPosition)).Select(cell=>(Vector2)cell).FirstOrDefault():
                        s.RelayPosition;
                    if(building.Rally.DistanceTo(destination)>1&&s.CanSetRally(building,destination))
                        Add("rally_"+building.Id,"economy",$"Set {building.Kind} {building.Id} production rally towards the relay at ({destination.X:0},{destination.Y:0})","set-rally",target:building.Id,point:destination);
                }
            }
        }
    }

    private void AddMinerCandidates(Simulation s,AddCandidate Add)
    {
        var miners=s.Units.Where(u=>u.Team==Owner&&u.Ready&&u.Kind==Kind.Harvester).ToArray();
        foreach(var miner in miners)
        {
            var ore=s.Ores.Where(o=>s.IsExplored(Owner,o.Position)&&s.KnownOreAmount(Owner,o)>0&&s.InHarvestArea(miner,o.Position))
                .OrderBy(o=>o.Position.DistanceSquaredTo(miner.Position)).FirstOrDefault(o=>s.CanReachOre(miner,o));
            if(ore!=null&&(miner.Action!="harvest"||miner.Target!=ore.Id))Add("mine_"+miner.Id,"workers",$"Assign harvester {miner.Id} to ore {ore.Id}","harvest",target:ore.Id,point:ore.Position,units:new[]{miner});
        }
    }

    private void AddTacticalCandidates(Simulation s,Vector2 home,AddCandidate Add)
    {
        var army=s.Units.Where(u=>u.Team==Owner&&u.Ready&&!u.Building&&u.Armed&&u.Kind!=Kind.Harvester).OrderBy(u=>u.Id).ToArray();
        if(army.Length>0)
        {
            var ground=army.Where(u=>!u.Seaborne&&!u.Airborne).ToArray();
            var air=army.Where(u=>u.Airborne).ToArray();
            var sea=army.Where(u=>u.Seaborne).ToArray();
            void SquadOptions(string suffix,Unit[] squad,Vector2 rallyPoint,Vector2 advancePoint)
            {
                if(squad.Length==0)return;
                string tag=suffix=="ground"?"":"_"+suffix;
                var rally=Unassigned("rally"+tag,squad);if(rally.Length>0)
                    Add("rally"+tag,"tactics",$"Move {suffix} squad ({rally.Length}) to defensive rally at ({rallyPoint.X:0},{rallyPoint.Y:0})","move",point:rallyPoint,units:rally);
                var withdraw=Unassigned("withdraw"+tag,squad);if(withdraw.Length>0)
                    Add("withdraw"+tag,"tactics",$"Withdraw {suffix} squad ({withdraw.Length}) from danger","retreat",point:rallyPoint,units:withdraw);
                var advance=Unassigned("advance"+tag,squad);if(advance.Length>0)
                    Add("advance"+tag,"tactics",$"Attack-move {suffix} squad ({advance.Length}) towards ({advancePoint.X:0},{advancePoint.Y:0})","advance",point:advancePoint,units:advance);
                var active=squad.Where(u=>u.Action!="hold").ToArray();
                if(active.Length>0)Add("stop"+tag,"tactics",$"Stop {suffix} squad ({active.Length}) at its current positions","hold",units:active);
                var guarding=Unassigned("guard"+tag,squad);if(guarding.Length>0)
                    Add("guard"+tag,"tactics",$"Guard current positions with {suffix} squad ({guarding.Length}), allowing local reactions","guard",units:guarding);
                if(HasVisibleThreat())Add("scatter"+tag,"tactics",$"Scatter {suffix} squad away from visible fire","scatter",units:squad);
            }
            SquadOptions("ground",ground,home+s.HomeForward(Owner)*4,s.EnemyBase(Owner).Position);
            SquadOptions("air",air,home+s.HomeForward(Owner)*3,s.EnemyBase(Owner).Position);
            if(sea.Length>0)
            {
                var nearHome=s.Water.OrderBy(p=>((Vector2)p).DistanceSquaredTo(home)).Select(p=>(Vector2)p).FirstOrDefault();
                var nearEnemy=s.Water.OrderBy(p=>((Vector2)p).DistanceSquaredTo(s.EnemyBase(Owner).Position)).Select(p=>(Vector2)p).FirstOrDefault();
                if(s.Water.Count>0)SquadOptions("sea",sea,nearHome,nearEnemy);
            }
            foreach(var damaged in air.Concat(sea).Where(u=>u.Hp<u.MaxHp*.6f&&u.ServiceBay<0).Take(3))
            {
                var facility=s.Units.Where(u=>u.Team==Owner&&u.Ready&&s.BuildingEfficiency(u)>0&&u.Kind==(damaged.Seaborne?Kind.Shipyard:Kind.DroneBay))
                    .OrderBy(u=>u.Position.DistanceSquaredTo(damaged.Position)).FirstOrDefault();
                if(facility!=null)
                {
                    var destination=damaged.Seaborne?s.SeaApproach(facility.Position,damaged.Position):facility.Position;
                    if(!damaged.Seaborne||destination.DistanceTo(facility.Position)<=1.5f&&s.FindPath(damaged.Position,destination,true).Count>0)
                        Add("service_"+damaged.Id,"tactics",$"Return damaged {damaged.Kind} {damaged.Id} to {facility.Kind} {facility.Id} for paid repair","service",target:facility.Id,point:destination,units:new[]{damaged});
                }
            }
            if(ground.Length>0)
            {
                var infantry=ground.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket).ToArray();
                var capture=Unassigned("capture",infantry);if(capture.Length>0&&s.RelayOwner!=Owner)Add("capture","tactics","Send infantry to capture the central relay","capture",target:20000,point:s.RelayPosition,units:capture);
            }
            var deploy=army.Where(u=>u.Kind is Kind.Artillery or Kind.Atlas&&u.Deployed<.9f).ToArray();
            if(deploy.Length>0)Add("deploy","tactics",$"Deploy {deploy.Length} siege or missile units at current positions","deploy",units:deploy);
            foreach(var medic in s.Units.Where(u=>u.Team==Owner&&u.Ready&&u.Kind==Kind.Medic).Take(3))
            {
                var patient=s.Units.Where(u=>u.Alive&&u.Team==Owner&&u.Id!=medic.Id&&!u.Airborne&&u.Hp<u.MaxHp*.65f)
                    .OrderBy(u=>u.Position.DistanceSquaredTo(medic.Position)).FirstOrDefault();
                if(patient!=null)Add("heal_"+medic.Id,"tactics",$"Send repair rover {medic.Id} to heal {patient.Kind} {patient.Id}","repair",target:patient.Id,point:patient.Position,units:new[]{medic});
            }
            foreach(var enemy in s.Units.Where(u=>u.Ready&&s.AreHostile(Owner,u.Team)&&s.CanSee(Owner,u)).OrderBy(u=>u.Position.DistanceSquaredTo(army[0].Position)).Take(6))
            {
                var attackers=Unassigned("attack_"+enemy.Id,army.Where(u=>Combat.CanTarget(u,enemy)));
                if(attackers.Length>0)Add("attack_"+enemy.Id,"tactics",$"Attack visible {enemy.Kind} {enemy.Id}, health {enemy.Hp:F0}","attack",target:enemy.Id,point:enemy.Position,units:attackers);
            }
        }
        foreach(var lifter in s.Units.Where(u=>u.Team==Owner&&u.Kind==Kind.Lifter&&u.Ready))
        {
            if(lifter.Passengers.Count>0)Add("unload_"+lifter.Id,"tactics",$"Unload {lifter.Passengers.Count} troops from lifter {lifter.Id} near ({lifter.Position.X:0},{lifter.Position.Y:0})","unload",target:lifter.Id,units:new[]{lifter});
            if(lifter.Passengers.Count<Simulation.LifterCapacity)
            {
                var riders=s.Units.Where(u=>u.Team==Owner&&u.Ready&&u.Kind is Kind.Infantry or Kind.Rocket&&u.Position.DistanceTo(lifter.Position)<=2)
                    .OrderBy(u=>u.Id).Take(Simulation.LifterCapacity-lifter.Passengers.Count).ToArray();
                if(riders.Length>0)Add("load_"+lifter.Id,"tactics",$"Load {riders.Length} nearby infantry into lifter {lifter.Id}","load",target:lifter.Id,units:new[]{lifter}.Concat(riders).ToArray());
            }
        }
        var targets=s.Units.Where(u=>u.Alive&&u.Kind!=Kind.Wall&&s.AreHostile(Owner,u.Team)&&s.CanSee(Owner,u)).OrderByDescending(u=>u.Building).ThenBy(u=>u.Id).Take(4).ToArray();
        bool supportReady=s.Time>=s.Teams[Owner].SupportReadyAt&&s.Teams[Owner].Credits>=400&&s.Efficiency(Owner)>=1&&
            s.Units.Any(u=>u.Team==Owner&&u.Kind==Kind.Factory&&u.Ready&&u.DisabledUntil<=s.Time);
        foreach(var enemy in targets)
        {
            var point=enemy.Position;
            if(supportReady)Add("support_"+enemy.Id,"tactics",$"Call {Factions.Ability(s.Teams[Owner].Faction)} on visible {enemy.Kind} {enemy.Id}; costs 400","support",target:enemy.Id,point:point);
            if(s.StormReady(Owner))Add("storm_"+enemy.Id,"tactics",$"Call charged storm on visible {enemy.Kind} {enemy.Id}","storm",target:enemy.Id,point:point);
            if(s.NukeReady(Owner))Add("warhead_"+enemy.Id,"tactics",$"Launch charged warhead at visible {enemy.Kind} {enemy.Id}","warhead",target:enemy.Id,point:point);
            if(s.ReadySignalSpire(Owner)!=null)Add("signal-storm_"+enemy.Id,"tactics",$"Call charged signal storm on visible {enemy.Kind} {enemy.Id}","signal-storm",target:enemy.Id,point:point);
            if(s.ChronoReady(Owner)&&s.ChronoMovers(Owner,point).Length>0)Add("chrono_"+enemy.Id,"tactics",$"Shift nearby ground troops to visible {enemy.Kind} {enemy.Id}","chrono",target:enemy.Id,point:point);
        }
        if(s.FieldReady(Owner))
        {
            var threatened=s.Units.Where(u=>u.Alive&&u.Team==Owner&&s.Units.Any(enemy=>enemy.Alive&&s.AreHostile(Owner,enemy.Team)&&s.CanSee(Owner,enemy)&&enemy.Position.DistanceSquaredTo(u.Position)<36))
                .OrderByDescending(u=>u.Building).FirstOrDefault();
            if(threatened!=null)Add("field_"+threatened.Id,"tactics",$"Raise charged defensive field around {threatened.Kind} {threatened.Id}","field",target:threatened.Id,point:threatened.Position);
        }
    }

}
