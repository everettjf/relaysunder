using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

public sealed record AgentCandidate(string Id,string Channel,string Label,string Action,Kind Kind,int Producer,int Target,float X,float Y,int[] Units,int[] Revisions);
public sealed record AgentDecision(string Snapshot,int Tick,object Observation,AgentCandidate[] Candidates);
public sealed record AgentSubmission(string RequestId,string Snapshot,string[] Choices);
public sealed record AgentActionResult(string Candidate,bool Applied,string Reason);
public sealed record AgentReceipt(string RequestId,int Tick,AgentActionResult[] Results);
public sealed record AgentEvent(long Id,int Tick,string Action,bool Applied,string Detail);
// This adapter is only called on the simulation thread. Callers select opaque candidates;
// they cannot supply another owner, arbitrary units, money or hidden targets.
public sealed class AgentSession
{
    public Simulation World { get; }
    public int Owner { get; }
    public string Id { get; }=Guid.NewGuid().ToString("N");
    public List<AgentEvent> Events { get; }=new();
    private readonly Dictionary<string,(AgentDecision Decision,float At)> snapshots=new();
    private readonly Dictionary<string,(string Payload,AgentReceipt Receipt)> receipts=new();
    private long sequence;
    private readonly Dictionary<Kind,Vector2> buildSites=new();
    public bool Active=>!World.Finished&&World.Lifecycle?.IsActive(Owner)==true;
    public AgentSession(Simulation world,int owner)
    {
        if(world.Participants==null||!world.Participants.Contains(owner)||world.Participants.Players[owner].Controller!=ParticipantController.ExternalAgent)
            throw new ArgumentException("An external-agent seat is required");
        World=world;Owner=owner;
    }
    public object Observe()
    {
        var s=World;
        return new{session=Id,owner=Owner,tick=s.TickIndex,time=s.Time,finished=s.Finished,winner=s.Winner,active=Active,
            faction=s.Teams[Owner].Faction.ToString(),credits=s.Teams[Owner].Credits,powerSupply=s.Supply(Owner),powerDemand=s.Demand(Owner),population=s.MobileCount(Owner),populationCap=Simulation.UnitCap,
            map=new{width=s.Width,height=s.Height,relay=new{x=s.RelayPosition.X,y=s.RelayPosition.Y,owner=s.RelayOwner}},
            own=s.Units.Where(u=>u.Alive&&u.Team==Owner).Select(u=>new{id=u.Id,kind=u.Kind.ToString(),hp=u.Hp,maxHp=u.MaxHp,x=u.Position.X,y=u.Position.Y,construction=u.Construction,action=u.Action,cargo=u.Cargo,revision=u.Revision,queue=u.Queue.Select(q=>q.Kind.ToString())}).ToArray(),
            visible=s.Units.Where(u=>u.Alive&&u.Team!=Owner&&s.CanSee(Owner,u)).Select(u=>new{id=u.Id,owner=u.Team,kind=u.Kind.ToString(),hp=u.Hp,x=u.Position.X,y=u.Position.Y,hostile=s.AreHostile(Owner,u.Team)}).ToArray(),
            ores=s.Ores.Where(o=>s.IsExplored(Owner,o.Position)).Select(o=>new{id=o.Id,x=o.Position.X,y=o.Position.Y,remaining=s.KnownOreAmount(Owner,o),radius=o.FieldRadius}).ToArray()};
    }
    public AgentDecision Decide()
    {
        var s=World;var choices=new List<AgentCandidate>();
        void Add(string id,string channel,string label,string action,Kind kind=Kind.Infantry,int producer=-1,int target=-1,Vector2? point=null,Unit[]? units=null)
        {
            units??=Array.Empty<Unit>();var p=point??Vector2.Zero;
            choices.Add(new(id,channel,label,action,kind,producer,target,p.X,p.Y,units.Select(u=>u.Id).ToArray(),units.Select(u=>u.Revision).ToArray()));
        }
        foreach(var channel in new[]{"economy","workers","tactics"})Add(channel+"_wait",channel,"Keep existing orders / save resources","wait");
        if(Active)
        {
            var home=s.Base(Owner).Position;
            foreach(var kind in Content.Buildings)
            {
                if(s.BuildRequirement(Owner,kind)!="")continue;
                if(!buildSites.TryGetValue(kind,out var site)||s.CanBuild(Owner,kind,site)!="")
                {
                    var knownOre=s.Ores.Where(o=>s.IsExplored(Owner,o.Position)&&s.KnownOreAmount(Owner,o)>0).ToArray();
                    var sites=(from x in Enumerable.Range(0,s.Width) from y in Enumerable.Range(0,s.Height)
                        let p=new Vector2(x,y) where s.IsExplored(Owner,p)
                        orderby kind==Kind.Refinery?knownOre.Select(o=>o.Position.DistanceSquaredTo(p)).DefaultIfEmpty(100000).Min():p.DistanceSquaredTo(home)
                        select p).Where(p=>s.CanBuild(Owner,kind,p)=="").Take(1).ToArray();
                    if(sites.Length==0)continue;
                    site=sites[0];buildSites[kind]=site;
                }
                var def=Content.Get(kind);Add("build_"+kind,"economy",$"Build {kind}: cost {def.Cost}, power {def.Power}, prerequisite {def.Prereq}","build",kind,point:site);
            }
            foreach(var kind in Content.Troops)
            {
                var producer=s.Units.FirstOrDefault(u=>u.Team==Owner&&u.Ready&&u.Kind==Content.Get(kind).Producer&&u.Queue.Count<2&&s.RecruitmentRequirement(Owner,kind,u.Id)=="");
                if(producer!=null)Add("train_"+kind,"economy",$"Produce {kind}: cost {Content.Get(kind).Cost}, producer {producer.Id}","train",kind,producer.Id);
            }
            var miners=s.Units.Where(u=>u.Team==Owner&&u.Ready&&u.Kind==Kind.Harvester).ToArray();
            foreach(var miner in miners)
            {
                var ore=s.Ores.Where(o=>s.IsExplored(Owner,o.Position)&&s.KnownOreAmount(Owner,o)>0&&s.InHarvestArea(miner,o.Position))
                    .OrderBy(o=>o.Position.DistanceSquaredTo(miner.Position)).FirstOrDefault(o=>s.CanReachOre(miner,o));
                if(ore!=null&&(miner.Action!="harvest"||miner.Target!=ore.Id))Add("mine_"+miner.Id,"workers",$"Assign harvester {miner.Id} to ore {ore.Id}","harvest",target:ore.Id,point:ore.Position,units:new[]{miner});
            }
            var army=s.Units.Where(u=>u.Team==Owner&&u.Ready&&!u.Building&&u.Armed&&u.Kind!=Kind.Harvester).OrderBy(u=>u.Id).ToArray();
            if(army.Length>0)
            {
                var ground=army.Where(u=>!u.Seaborne).ToArray();
                if(ground.Length>0)
                {
                    Add("rally","tactics","Regroup and defend near own base","move",point:home+s.HomeForward(Owner)*4,units:ground);
                    Add("withdraw","tactics","Withdraw the army behind own base","retreat",point:home-s.HomeForward(Owner)*3,units:ground);
                    Add("advance","tactics","Attack-move the army towards the public enemy starting sector","advance",point:s.EnemyBase(Owner).Position,units:ground);
                    var infantry=ground.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket).ToArray();
                    if(infantry.Length>0&&s.RelayOwner!=Owner)Add("capture","tactics","Send infantry to capture the central relay","capture",target:20000,point:s.RelayPosition,units:infantry);
                }
                foreach(var enemy in s.Units.Where(u=>u.Ready&&s.AreHostile(Owner,u.Team)&&s.CanSee(Owner,u)).OrderBy(u=>u.Position.DistanceSquaredTo(home)).Take(4))
                {
                    var attackers=army.Where(u=>Combat.CanTarget(u,enemy)).ToArray();
                    if(attackers.Length>0)Add("attack_"+enemy.Id,"tactics",$"Attack visible {enemy.Kind} {enemy.Id}, health {enemy.Hp:F0}","attack",target:enemy.Id,point:enemy.Position,units:attackers);
                }
            }
        }
        foreach(var key in snapshots.Where(p=>s.Time-p.Value.At>20).Select(p=>p.Key).ToArray())snapshots.Remove(key);
        if(snapshots.Count>=32)snapshots.Remove(snapshots.Keys.First());
        var packet=new AgentDecision(Guid.NewGuid().ToString("N"),s.TickIndex,Observe(),choices.ToArray());snapshots[packet.Snapshot]=(packet,s.Time);return packet;
    }
    public AgentReceipt Submit(AgentSubmission input)
    {
        if(string.IsNullOrWhiteSpace(input.RequestId)||input.RequestId.Length>100||string.IsNullOrWhiteSpace(input.Snapshot)||input.Snapshot.Length>100||input.Choices==null||input.Choices.Length>3||input.Choices.Any(id=>string.IsNullOrWhiteSpace(id)||id.Length>100))throw new ArgumentException("Invalid action request");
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
        if(c.Action=="build")return s.Build(Owner,c.Kind,new(c.X,c.Y),out reason,external:true);
        if(c.Action=="train")return s.Enqueue(Owner,c.Kind,c.Producer,out reason,external:true);
        var units=c.Units.Select(s.Get).ToArray();
        if(units.Where((u,i)=>u==null||!u.Ready||u.Team!=Owner||u.Revision!=c.Revisions[i]).Any()){reason="Unit order changed";return false;}
        var target=s.Get(c.Target);var goal=new Vector2(c.X,c.Y);
        if(c.Action=="attack"&&(target==null||!s.CanSee(Owner,target)||!s.AreHostile(Owner,target.Team)||units.Any(u=>!Combat.CanTarget(u!,target)))){reason="Target no longer visible or attackable";return false;}
        if(c.Action=="harvest")
        {
            var ore=s.Ores.FirstOrDefault(o=>o.Id==c.Target);
            if(ore==null||s.KnownOreAmount(Owner,ore)<=0||!s.IsExplored(Owner,ore.Position)||units.Any(u=>!s.InHarvestArea(u!,ore.Position)||!s.CanReachOre(u!,ore))){reason="Ore no longer reachable";return false;}
        }
        var members=units.Select(u=>u!).ToArray();
        var slots=c.Action is "move" or "retreat"?s.FormationSlots(members,goal):new Dictionary<int,Vector2>();
        foreach(var unit in members)
        {
            var destination=slots.GetValueOrDefault(unit.Id,goal);
            if(unit.Action==c.Action&&unit.Target==c.Target&&unit.Goal.DistanceTo(destination)<.5f)continue;
            s.Order(unit,c.Action,c.Target,destination,"External agent: "+c.Id,manual:true);
        }
        return true;
    }
}
