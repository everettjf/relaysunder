// AgentSession.cs — 把单个参与者的可见世界转成有限候选动作，并校验外部代理提交。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：Observe、DecisionStateKey、HasVisibleThreat、Submit。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
namespace SignalFront;

// This adapter is only called on the simulation thread. Callers select opaque candidates;
// they cannot supply another owner, arbitrary units, money or hidden targets.
public sealed partial class AgentSession
{
    public Simulation World { get; }
    private readonly IBattleCommands commands;
    public int Owner { get; }
    public string Id { get; }=Guid.NewGuid().ToString("N");
    public List<AgentEvent> Events { get; }=new();
    private readonly Dictionary<string,(AgentDecision Decision,float At)> snapshots=new();
    private readonly Dictionary<string,(string Payload,AgentReceipt Receipt)> receipts=new();
    private long sequence;
    private readonly Dictionary<Kind,Vector2> buildSites=new();
    private readonly Dictionary<Kind,Vector2[]> alternateBuildSites=new();
    private readonly Dictionary<int,(string Id,int Revision)> unitMissions=new();
    private int observedSpending;
    private float lastSpendAt;
    private readonly LayaOpeningPlan? openingPlan;
    public string AdviceStatus=>World.Participants?.Players[Owner].RuleBaseline==true?
        openingPlan?.Evidence??"No validated counter for this match; ordinary rules remain active":"Direct agent control";
    public bool Active=>!World.Finished&&World.Lifecycle?.IsActive(Owner)==true;
    public AgentSession(Simulation world,int owner,bool useOpeningBook=false)
    {
        if(world.Participants==null||!world.Participants.Contains(owner)||world.Participants.Players[owner].Controller!=ParticipantController.ExternalAgent)
            throw new ArgumentException("An external-agent seat is required");
        World=world;commands=new BattleCommands(world);Owner=owner;openingPlan=LayaOpeningBook.For(world,owner,useOpeningBook);
    }
    /// <summary>从当前参与者可见的信息生成观察与候选；候选 ID 是受限能力，不允许客户端自行构造任意操作。</summary>
    public object Observe()
    {
        var s=World;
        if(s.Teams[Owner].Spent!=observedSpending){observedSpending=s.Teams[Owner].Spent;lastSpendAt=s.Time;}
        // Wall segments are left out of model facts: a fortified base would otherwise fill the observation.
        var own=s.Units.Where(u=>u.Alive&&u.Team==Owner&&u.Kind!=Kind.Wall).ToArray();
        bool refinery=own.Any(u=>u.Kind==Kind.Refinery&&u.Ready);
        bool miner=own.Any(u=>u.Kind==Kind.Harvester&&u.Ready);
        bool power=own.Any(u=>u.Kind==Kind.PowerPlant&&u.Ready);
        bool barracks=own.Any(u=>u.Kind==Kind.Barracks&&u.Ready);
        bool factory=own.Any(u=>u.Kind==Kind.Factory&&u.Ready);
        string OpeningStep(Kind kind,string action)
        {
            var building=own.FirstOrDefault(u=>u.Kind==kind&&u.Construction>0);
            return building==null?action:$"Wait for existing {kind} {building.Id} to finish ({building.Construction:F0}s remaining)";
        }
        string nextOpeningStep=!refinery?OpeningStep(Kind.Refinery,"Build a refinery to turn ore into future credits"):
            !power?OpeningStep(Kind.PowerPlant,"Build a power plant to run production"):
            !miner?"Produce and assign a harvester":
            !barracks?OpeningStep(Kind.Barracks,"Build barracks to unlock infantry and the vehicle factory"):
            !factory?OpeningStep(Kind.Factory,"Build a vehicle factory to field armor"):
            "Produce a mixed army and protect income";
        var idle=own.Where(u=>u.Ready&&u.Queue.Count==0&&u.Kind is Kind.Barracks or Kind.Factory or Kind.DroneBay or Kind.Shipyard).Select(u=>new{id=u.Id,kind=u.Kind.ToString()}).ToArray();
        return new{session=Id,owner=Owner,tick=s.TickIndex,time=s.Time,finished=s.Finished,winner=s.Winner,active=Active,
            ruleBaseline=s.Participants?.Players[Owner].RuleBaseline??false,adviceStatus=AdviceStatus,
            faction=s.Teams[Owner].Faction.ToString(),opponentFaction=s.Participants?.Players
                .Where(p=>s.AreHostile(Owner,p.Id)&&s.Lifecycle!.IsActive(p.Id)).Select(p=>p.Faction.ToString()).FirstOrDefault(),
            credits=s.Teams[Owner].Credits,powerSupply=s.Supply(Owner),powerDemand=s.Demand(Owner),population=s.MobileCount(Owner),populationCap=Simulation.UnitCap,
            economy=new{hasReadyRefinery=refinery,hasReadyHarvester=miner,incomeAtRisk=!refinery||!miner,idleProducers=idle,
                affordableCreditsIdleSeconds=s.Teams[Owner].Credits>=Content.Get(Kind.Refinery).Cost?Math.Max(0,s.Time-lastSpendAt):0,
                nextOpeningStep},
            recentActions=Events.TakeLast(4).Select(e=>new{e.Action,e.Applied,e.Detail}).ToArray(),
            map=new{name=s.Map.Name,style=s.Map.Style.ToString(),width=s.Width,height=s.Height,
                ownStart=new{x=s.Base(Owner).Position.X,y=s.Base(Owner).Position.Y},
                enemyStart=new{x=s.EnemyBase(Owner).Position.X,y=s.EnemyBase(Owner).Position.Y},
                relay=new{x=s.RelayPosition.X,y=s.RelayPosition.Y,owner=s.RelayOwner},
                plateaus=s.Map.Plateaus?.Select(p=>new{p.X,p.Y,p.Width,p.Height,p.Level}).ToArray(),waterCells=s.Water.Count},
            abilities=new{supportReady=s.Time>=s.Teams[Owner].SupportReadyAt&&s.Teams[Owner].Credits>=400&&s.Efficiency(Owner)>=1,
                stormReady=s.StormReady(Owner),warheadReady=s.NukeReady(Owner),chronoReady=s.ChronoReady(Owner),fieldReady=s.FieldReady(Owner),signalStormReady=s.ReadySignalSpire(Owner)!=null},
            own=own.Select(u=>new{id=u.Id,kind=u.Kind.ToString(),hp=u.Hp,maxHp=u.MaxHp,x=u.Position.X,y=u.Position.Y,construction=u.Construction,
                action=u.Action,target=u.Target,goalX=u.Goal.X,goalY=u.Goal.Y,mission=unitMissions.GetValueOrDefault(u.Id).Id,
                cargo=u.Cargo,revision=u.Revision,queue=u.Queue.Select(q=>q.Kind.ToString())}).ToArray(),
            visible=s.Units.Where(u=>u.Alive&&u.Kind!=Kind.Wall&&u.Team!=Owner&&s.CanSee(Owner,u)).Select(u=>new{id=u.Id,owner=u.Team,kind=u.Kind.ToString(),hp=u.Hp,x=u.Position.X,y=u.Position.Y,hostile=s.AreHostile(Owner,u.Team)}).ToArray(),
            offices=OfficeFacts(),
            ores=s.Ores.Where(o=>s.IsExplored(Owner,o.Position)).Select(o=>new{id=o.Id,x=o.Position.X,y=o.Position.Y,remaining=s.KnownOreAmount(Owner,o),radius=o.FieldRadius}).ToArray()};
    }
    // A changed battlefield requests another decision immediately after the minimum cadence.
    // Stable states get a slower periodic review instead of paying for five identical calls a second.
    public string DecisionStateKey()
    {
        var s=World;var key=new StringBuilder();
        key.Append(s.Supply(Owner)).Append('|').Append(s.Demand(Owner)).Append('|').Append(s.RelayOwner)
            .Append('|').Append(s.Teams[Owner].Credits>=Content.Get(Kind.Refinery).Cost?1:0)
            .Append('|').Append(Events.LastOrDefault(e=>!e.Applied)?.Id??0);
        if(s.Participants?.Players[Owner].RuleBaseline==true)
            key.Append('|').Append(s.StrategyFor(Owner) is { } plan&&plan.Until-s.Time>8?"plan-active":"plan-renew");
        foreach(var u in s.Units.Where(u=>u.Alive&&u.Team==Owner&&u.Kind!=Kind.Wall).OrderBy(u=>u.Id))
            key.Append('|').Append(u.Id).Append(':').Append(u.Ready?1:0).Append(':').Append(u.Queue.Count==0?0:1)
                .Append(':').Append(u.Kind==Kind.Harvester&&u.Action!="harvest"?1:0)
                .Append(':').Append(u.Hp<u.MaxHp*.35f?1:0);
        foreach(var u in s.Units.Where(u=>u.Alive&&u.Team!=Owner&&s.CanSee(Owner,u)).OrderBy(u=>u.Id))
            key.Append('|').Append('E').Append(u.Id);
        AppendOfficeDecisionKey(key);
        return key.ToString();
    }
    public bool HasVisibleThreat()=>World.Units.Any(enemy=>enemy.Alive&&enemy.Team!=Owner&&World.AreHostile(Owner,enemy.Team)&&World.CanSee(Owner,enemy)&&
        World.Units.Any(own=>own.Alive&&own.Team==Owner&&own.Position.DistanceSquaredTo(enemy.Position)<100))||HasOfficeThreat();
    private bool EmergencySalvage(Unit building)=>building.Hp<building.MaxHp*.5f&&World.Units.Any(enemy=>enemy.Alive&&World.AreHostile(Owner,enemy.Team)&&
        World.CanSee(Owner,enemy)&&enemy.Position.DistanceSquaredTo(building.Position)<25);
    private bool EmergencyConstructionRefund(Unit building)
    {
        if(building.Construction<=0||building.Kind==Kind.Refinery)return false;
        var own=World.Units.Where(u=>u.Alive&&u.Team==Owner).ToArray();
        bool hasRefinery=own.Any(u=>u.Kind==Kind.Refinery);
        bool hasReadyRefinery=own.Any(u=>u.Kind==Kind.Refinery&&u.Ready);
        bool hasMiner=own.Any(u=>u.Kind==Kind.Harvester||u.Kind==Kind.Refinery&&u.Queue.Any(job=>job.Kind==Kind.Harvester));
        int rescueCost=!hasRefinery?Content.Get(Kind.Refinery).Cost:hasReadyRefinery&&!hasMiner?Content.Get(Kind.Harvester).Cost:0;
        float credits=World.Teams[Owner].Credits;
        return rescueCost>0&&credits<rescueCost&&credits+Content.Get(building.Kind).Cost*.75f>=rescueCost;
    }
    private bool CoreBuilding(Unit building)=>building.Kind is Kind.PowerPlant or Kind.Refinery or Kind.Barracks or Kind.Factory;
    private bool CanOfferSale(Unit building)=>!CoreBuilding(building)||World.Units.Count(u=>u.Ready&&u.Team==Owner&&u.Kind==building.Kind)>1||EmergencySalvage(building);
    private Unit[] Unassigned(string mission,IEnumerable<Unit> units)=>units.Where(u=>
        !unitMissions.TryGetValue(u.Id,out var previous)||previous.Id!=mission||previous.Revision!=u.Revision).ToArray();
    /// <summary>按请求 ID 幂等处理提交；仅接受未过期快照中的候选，同一通道最多一个动作，并保留逐动作回执。</summary>
    public AgentReceipt Submit(AgentSubmission input)
    {
        if(string.IsNullOrWhiteSpace(input.RequestId)||input.RequestId.Length>100||string.IsNullOrWhiteSpace(input.Snapshot)||input.Snapshot.Length>100||input.Choices==null||input.Choices.Length>4||input.Choices.Any(id=>string.IsNullOrWhiteSpace(id)||id.Length>100))throw new ArgumentException("Invalid action request");
        var payload=JsonSerializer.Serialize(new{input.Snapshot,input.Choices});
        if(receipts.TryGetValue(input.RequestId,out var previous))
        {if(previous.Payload!=payload)throw new ArgumentException("Request id already used for a different payload");return previous.Receipt;}
        if(receipts.Count>=10000)throw new ArgumentException("Session request limit reached");
        var results=new List<AgentActionResult>();var channels=new HashSet<string>();
        foreach(var id in input.Choices)
        {
            AgentCandidate? c=null;string reason="Snapshot expired";bool applied=false;
            if(Active&&snapshots.TryGetValue(input.Snapshot,out var snapshot)&&World.Time-snapshot.At<=15)
            {
                c=snapshot.Decision.Candidates.FirstOrDefault(v=>v.Id==id);reason="Unknown candidate";
                if(c!=null)
                {
                    if(!channels.Add(c.Channel))reason="Only one action per channel";
                    else applied=Apply(c,out reason);
                }
            }
            results.Add(new(id,applied,reason));Events.Add(new(++sequence,World.TickIndex,c?.Label??id,applied,reason));
        }
        if(Events.Count>100)Events.RemoveRange(0,Events.Count-100);
        var receipt=new AgentReceipt(input.RequestId,World.TickIndex,results.ToArray());receipts[input.RequestId]=(payload,receipt);return receipt;
    }
    private bool Apply(AgentCandidate c,out string reason)
    {
        var s=World;reason="Accepted";
        if(c.Action=="wait")return true;
        if(c.Action is "office-enter" or "office-exit" or "office-attack")return ApplyOfficeCandidate(c,out reason);
        if(c.Action=="strategy")
        {
            if(s.Participants?.Players[Owner].RuleBaseline!=true||
                s.StrategyFor(Owner) is { } activePlan&&activePlan.Until-s.Time>8)
            {reason="Strategy is unavailable or already active";return false;}
            string production=c.Id switch {"strategy_balanced"=>"balanced","strategy_armor"=>"armor","strategy_siege"=>"siege",_=>""};
            bool accepted=commands.Execute(new StrategyCommand(Owner,c.Target,production,true),out _);
            reason=accepted?$"Rule director adopted {production} production":"Strategy is no longer legal";
            return accepted;
        }
        if(c.Action=="build")return commands.Execute(new BuildCommand(Owner,c.Kind,new(c.X,c.Y)),out reason);
        if(c.Action=="train")return commands.Execute(new RecruitCommand(Owner,c.Producer,c.Kind),out reason);
        if(c.Action is "cancel-build" or "cancel-queue" or "repair-setting" or "sell" or "set-rally")
        {
            var building=s.Get(c.Target);
            if(building==null||!building.Alive||building.Team!=Owner||!building.Building){reason="Building no longer owned or available";return false;}
            if(c.Action=="cancel-build")
            {if(!EmergencyConstructionRefund(building)){reason="Mining cash emergency has passed";return false;}return commands.Execute(new BuildingCommand(Owner,building.Id,BuildingOperation.CancelConstruction),out reason);}
            if(c.Action=="cancel-queue")
            {if(building.Queue.Count==0||building.Queue[^1].Kind!=c.Kind){reason="Queued unit changed";return false;}bool done=commands.Execute(new BuildingCommand(Owner,building.Id,BuildingOperation.CancelProduction),out _);reason=done?"Last queued unit refunded":"Queue no longer available";return done;}
            if(c.Action=="repair-setting")
            {if(!building.Ready||building.RepairEnabled!=(c.Producer==1)){reason="Building repair state changed";return false;}commands.Execute(new RepairSettingCommand(Owner,building.Id,!building.RepairEnabled),out _);reason=building.RepairEnabled?"Paid repair enabled":"Paid repair disabled";return true;}
            if(c.Action=="sell")
            {if(!CanOfferSale(building)){reason="Only remaining core structure is needed for production";return false;}return commands.Execute(new BuildingCommand(Owner,building.Id,BuildingOperation.Sell),out reason);}
            return commands.Execute(new RallyCommand(Owner,building.Id,new(c.X,c.Y)),out reason);
        }
        if(c.Action is "support" or "storm" or "warhead" or "signal-storm" or "chrono" or "field")
        {
            var powerTarget=s.Get(c.Target);
            if(powerTarget==null||!powerTarget.Alive||!s.IsVisible(Owner,powerTarget.Position)||
                (c.Action!="field"&&(!s.AreHostile(Owner,powerTarget.Team)||!s.CanSee(Owner,powerTarget)))||
                (c.Action=="field"&&powerTarget.Team!=Owner)){reason="Power target no longer visible or valid";return false;}
            var point=powerTarget.Position;
            return c.Action switch
            {
                "support"=>commands.Execute(new PowerCommand(Owner,BattlePower.Support,point),out reason),
                "storm"=>commands.Execute(new PowerCommand(Owner,BattlePower.Storm,point),out reason),
                "warhead"=>commands.Execute(new PowerCommand(Owner,BattlePower.Warhead,point),out reason),
                "signal-storm"=>commands.Execute(new PowerCommand(Owner,BattlePower.SignalStorm,point),out reason),
                "chrono"=>commands.Execute(new PowerCommand(Owner,BattlePower.Chrono,point),out reason),
                _=>commands.Execute(new PowerCommand(Owner,BattlePower.Field,point),out reason)
            };
        }
        if(c.Action is "load" or "unload")
        {
            var lifter=s.Get(c.Target);
            if(lifter==null||lifter.Team!=Owner||lifter.Kind!=Kind.Lifter||!lifter.Ready||c.Units.Length==0||c.Units[0]!=lifter.Id||c.Revisions[0]!=lifter.Revision)
            {reason="Lifter changed or unavailable";return false;}
            if(c.Action=="unload")return commands.Execute(new UnloadTransportCommand(Owner,lifter.Id),out reason);
            var riders=c.Units.Skip(1).Select((id,index)=>(unit:s.Get(id),revision:c.Revisions[index+1]))
                .Where(pair=>pair.unit!=null&&pair.unit.Team==Owner&&pair.unit.Ready&&pair.unit.Revision==pair.revision&&pair.unit.Position.DistanceTo(lifter.Position)<=2)
                .Select(pair=>pair.unit!).ToArray();
            if(riders.Length==0){reason="Nearby riders changed or unavailable";return false;}
            return commands.Execute(new LoadTransportCommand(Owner,lifter.Id,riders.Select(u=>u.Id).ToArray()),out reason);
        }
        var units=c.Units.Select(s.Get).ToArray();
        var members=units.Where((u,i)=>u!=null&&u.Ready&&u.Team==Owner&&u.Revision==c.Revisions[i]).Select(u=>u!).ToArray();
        if(members.Length==0){reason="Unit order changed";return false;}
        var target=s.Get(c.Target);var goal=new Vector2(c.X,c.Y);
        if(c.Action=="attack"&&(target==null||!s.CanSee(Owner,target)||!s.AreHostile(Owner,target.Team))){reason="Target no longer visible or attackable";return false;}
        if(c.Action=="attack")members=members.Where(u=>Combat.CanTarget(u,target!)).ToArray();
        if(c.Action=="repair"&&(target==null||!target.Alive||target.Team!=Owner||target.Airborne||target.Hp>=target.MaxHp))
        {reason="Repair target no longer needs service";return false;}
        if(c.Action=="service"&&(target==null||!target.Ready||target.Team!=Owner||target.Kind is not (Kind.DroneBay or Kind.Shipyard)))
        {reason="Service facility no longer available";return false;}
        if(c.Action=="service")members=members.Where(u=>u.Airborne&&target!.Kind==Kind.DroneBay||u.Seaborne&&target!.Kind==Kind.Shipyard).ToArray();
        if(c.Action=="service"&&members.Any(u=>u.Seaborne&&(goal.DistanceTo(target!.Position)>1.5f||s.FindPath(u.Position,goal,true).Count==0)))
        {reason="Ship cannot reach service berth";return false;}
        if(members.Length==0){reason="No available units can execute this order";return false;}
        if(c.Action=="harvest")
        {
            var ore=s.Ores.FirstOrDefault(o=>o.Id==c.Target);
            if(ore==null||s.KnownOreAmount(Owner,ore)<=0||!s.IsExplored(Owner,ore.Position)||members.Any(u=>!s.InHarvestArea(u,ore.Position)||!s.CanReachOre(u,ore))){reason="Ore no longer reachable";return false;}
        }
        if(c.Action is "guard" or "scatter" or "deploy")
        {
            int applied=0;
            foreach(var unit in members)
            {
                if(c.Action=="guard")commands.Execute(new PlayerControlCommand(Owner,unit.Id,PlayerControl.Guard),out _);
                else if(c.Action=="deploy")
                {if(unit.Kind is not (Kind.Artillery or Kind.Atlas))continue;commands.Execute(new PlayerUnitOrder(Owner,unit.Id,UnitAction.Hold,-1,unit.Position,"External agent deploy"),out _);}
                else if(!commands.Execute(new PlayerControlCommand(Owner,unit.Id,PlayerControl.Scatter),out _))continue;
                unitMissions[unit.Id]=(c.Id,unit.Revision);applied++;
            }
            reason=applied>0?$"Accepted {applied}/{c.Units.Length} units":"No units could execute this order";
            return applied>0;
        }
        if(!BattleCommands.TryDecodeAction(c.Action=="service"?"move":c.Action,out var action)){reason="Unknown action";return false;}
        var slots=c.Action is "move" or "retreat"?s.FormationSlots(members,goal):new Dictionary<int,Vector2>();
        foreach(var unit in members)
        {
            var destination=slots.GetValueOrDefault(unit.Id,goal);
            if(unit.Action==c.Action&&unit.Target==c.Target&&unit.Goal.DistanceTo(destination)<.5f)
            {unitMissions[unit.Id]=(c.Id,unit.Revision);continue;}
            commands.Execute(new PlayerUnitOrder(Owner,unit.Id,action,c.Action=="service"?-1:c.Target,destination,"External agent: "+c.Id),out _);
            unitMissions[unit.Id]=(c.Id,unit.Revision);
        }
        if(members.Length<c.Units.Length)reason=$"Accepted {members.Length}/{c.Units.Length} available units; skipped changed units";
        return true;
    }
}
