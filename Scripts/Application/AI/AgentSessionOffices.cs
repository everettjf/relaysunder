// AgentSessionOffices.cs — 受限模型会话的办公楼观察、候选与提交验证。
// 学习顺序：AgentSession.cs → OfficeSimulation.cs → 当前文件。
// 使用方式：仅游戏线程；隐藏楼使用旧情报，敌方不提供乘员身份；提交必须重验视野、归属和单位版本。
using Godot;
using System;
using System.Linq;
using System.Text;
namespace SignalFront;
public sealed partial class AgentSession
{
    private OfficeView[] KnownOffices()=>World.Offices.Select(o=>World.ObserveOffice(Owner,o.Plot.Id))
        .Where(v=>v!=null).Select(v=>v!).OrderBy(v=>v.Plot.Id).ToArray();
    private object[] OfficeFacts()=>KnownOffices().Select(v=>(object)new
    {
        id=v.Plot.Id,x=v.Plot.Position.X,y=v.Plot.Position.Y,entranceX=v.Plot.Entrance.X,entranceY=v.Plot.Entrance.Y,
        capacity=v.Plot.Capacity,maxHp=v.Plot.MaximumHealth,owner=v.Owner,hp=v.Health,occupants=v.Occupants,
        visible=v.Visible,disabledUntil=v.DisabledUntil,
        inbound=World.OfficeInboundCount(Owner,v.Plot.Id),
        crew=World.OwnOfficeCrew(Owner,v.Plot.Id).Select(u=>new{id=u.Id,kind=u.Kind.ToString(),hp=u.Hp,maxHp=u.MaxHp,revision=u.Revision}).ToArray()
    }).ToArray();
    private void AppendOfficeDecisionKey(StringBuilder key)
    {
        foreach(var view in KnownOffices())
            key.Append("|O").Append(view.Plot.Id).Append(':').Append(view.Visible).Append(':').Append(view.Owner)
                .Append(':').Append(view.Health is {} hp?(int)(hp/view.Plot.MaximumHealth*4):-1)
                .Append(':').Append(view.Occupants).Append(':').Append(view.DisabledUntil>World.Time)
                .Append(':').Append(World.OfficeInboundCount(Owner,view.Plot.Id));
    }
    private bool HasOfficeThreat()=>KnownOffices().Any(view=>view.Visible&&view.Health>0&&
        (view.Owner is >=0&&World.AreHostile(Owner,view.Owner.Value)&&World.Units.Any(u=>u.Ready&&u.Team==Owner&&
            u.Position.DistanceSquaredTo(view.Plot.Entrance)<100)||view.Owner==Owner&&World.Units.Any(u=>u.Ready&&
            World.AreHostile(Owner,u.Team)&&World.CanSee(Owner,u)&&u.Position.DistanceSquaredTo(view.Plot.Entrance)<100)));
    private void AddOfficeCandidates(AddCandidate Add)
    {
        var s=World;
        var troops=s.Units.Where(u=>u.Team==Owner&&u.Ready).OrderBy(u=>u.Id).ToArray();
        var visible=KnownOffices().Where(v=>v.Visible&&v.Health>0).ToArray();
        foreach(var view in visible.Where(v=>v.Owner==Owner))
        {
            var crew=s.OwnOfficeCrew(Owner,view.Plot.Id);
            if(crew.Length>0)Add("office_exit_"+view.Plot.Id,"tactics",$"Evacuate {crew.Length} own troops from office {view.Plot.Id}, health {view.Health:F0}/{view.Plot.MaximumHealth:F0}",
                "office-exit",target:view.Plot.Id,units:crew);
        }
        foreach(var view in visible
            .OrderBy(v=>troops.Select(u=>u.Position.DistanceSquaredTo(v.Plot.Entrance)).DefaultIfEmpty(float.MaxValue).Min())
            .ThenBy(v=>v.Plot.Id).Take(6))
        {
            int id=view.Plot.Id;
            if(view.Owner==-1||view.Owner==Owner)
            {
                int free=Math.Max(0,view.Plot.Capacity-(view.Occupants??view.Plot.Capacity)-s.OfficeInboundCount(Owner,id));
                var incoming=Unassigned("office_enter_"+id,troops.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket&&u.Passengers.Count==0&&
                    u.Position.DistanceSquaredTo(view.Plot.Entrance)<=144&&s.CanMoveTo(u,view.Plot.Entrance)&&
                    (u.Position.DistanceSquaredTo(view.Plot.Entrance)<=.36f||s.FindPath(u.Position,view.Plot.Entrance).Count>0)))
                    .OrderBy(u=>u.Position.DistanceSquaredTo(view.Plot.Entrance)).ThenBy(u=>u.Id).Take(free).ToArray();
                if(incoming.Length>0)Add("office_enter_"+id,"tactics",$"Garrison office {id} with {incoming.Length} infantry; capacity {view.Plot.Capacity}, health {view.Health:F0}/{view.Plot.MaximumHealth:F0}; windows improve range and firepower",
                    "office-enter",target:id,point:view.Plot.Entrance,units:incoming);
            }
            else if(view.Owner is >=0&&s.AreHostile(Owner,view.Owner.Value))
            {
                var attackers=Unassigned("office_attack_"+id,troops.Where(u=>s.CanAttackOffice(u)&&u.Position.DistanceSquaredTo(view.Plot.Entrance)<=324)).Take(6).ToArray();
                if(attackers.Length>0)Add("office_attack_"+id,"tactics",$"Attack visible enemy office {id}, health {view.Health:F0}/{view.Plot.MaximumHealth:F0}; enemy crew count unknown",
                    "office-attack",target:id,point:view.Plot.Entrance,units:attackers);
            }
        }
    }
    private bool ApplyOfficeCandidate(AgentCandidate candidate,out string reason)
    {
        var s=World;var view=s.ObserveOffice(Owner,candidate.Target);
        reason="Office no longer visible or available";
        if(view is not {Visible:true,Health:>0})return false;
        if(candidate.Action=="office-exit")
        {
            var crew=s.OwnOfficeCrew(Owner,candidate.Target);
            // Evacuation affects the whole building: reject a changed membership instead
            // of applying an old candidate to newly arrived or newly commanded soldiers.
            if(view.Owner!=Owner||crew.Length==0||crew.Length!=candidate.Units.Length||
                candidate.Units.Select((id,i)=>crew.Any(u=>u.Id==id&&u.Revision==candidate.Revisions[i])).Any(same=>!same))
            {reason="Office crew changed";return false;}
            bool done=commands.Execute(new EvacuateOfficeCommand(Owner,candidate.Target),out reason);
            if(done)foreach(var unit in crew.Where(s.Units.Contains))unitMissions[unit.Id]=(candidate.Id,unit.Revision);
            return done;
        }
        bool enter=candidate.Action=="office-enter";
        if(enter?view.Owner!=-1&&view.Owner!=Owner:view.Owner is not >=0||!s.AreHostile(Owner,view.Owner.Value))
        {reason="Office ownership changed";return false;}
        int limit=enter?Math.Max(0,view.Plot.Capacity-(view.Occupants??view.Plot.Capacity)-s.OfficeInboundCount(Owner,candidate.Target)):candidate.Units.Length;
        int accepted=0;
        foreach(var pair in candidate.Units.Select((id,i)=>(Unit:s.Get(id),Revision:candidate.Revisions[i])))
        {
            if(accepted>=limit)break;
            var unit=pair.Unit;
            if(unit==null||!unit.Ready||unit.Team!=Owner||unit.Revision!=pair.Revision)continue;
            BattleCommand command=enter?new EnterOfficeCommand(Owner,unit.Id,candidate.Target):new AttackOfficeCommand(Owner,unit.Id,candidate.Target);
            if(!commands.Execute(command,out _))continue;
            unitMissions[unit.Id]=(candidate.Id,unit.Revision);accepted++;
        }
        reason=accepted>0?$"Accepted {accepted}/{candidate.Units.Length} office orders":"Units changed or office capacity unavailable";
        return accepted>0;
    }
}
