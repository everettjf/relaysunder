// RepairLinks.cs — 执行维修连接、跟随与工程重置等支援规则。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：NeedsEngineeringReset、TryEngineeringReset、FollowRepairTarget、RepairResonanceNeighbors。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：执行维修连接、跟随与工程重置等支援规则；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public readonly Dictionary<int,int> EngineeringResets=new();
    public bool NeedsEngineeringReset(Unit rover,Unit target)=>Rules.EngineeringReset&&
        rover.Kind==Kind.Medic&&rover.Faction==Faction.Bastion&&target.Ready&&target.Team==rover.Team&&
        target.Id!=rover.Id&&!target.Airborne&&(ArtilleryPulseActive(target)||target.Building&&target.DisabledUntil>Time);
    internal bool TryEngineeringReset(Unit rover,Unit target)
    {
        if(!rover.Ready||rover.Action!="repair"||rover.Cooldown>0||Teams[rover.Team].Credits<3||
            !NeedsEngineeringReset(rover,target)||rover.Position.DistanceSquaredTo(target.Position)>rover.Range*rover.Range||
            !ClearShot(rover.Position,target.Position))return false;
        if(ArtilleryPulseActive(target)){target.PulseUntil=0;target.PulseSource=-1;target.PulseCenter=Vector2.Zero;}
        if(target.Building&&target.DisabledUntil>Time)target.DisabledUntil=Time;
        EngineeringResets[rover.Team]=EngineeringResets.GetValueOrDefault(rover.Team)+1;
        Teams[rover.Team].Credits-=3;rover.Cooldown=.7f;rover.LastVisualRepairAt=Time;
        Shots.Add(new(rover.Position,target.Position,true,Time,SourceKind:Kind.Medic,SourceFaction:Faction.Bastion));
        return true;
    }
    internal bool FollowRepairTarget(Unit rover,Unit target,float dt)
    {
        if(!Rules.MobileRepair||rover.Kind!=Kind.Medic||rover.Faction!=Faction.Veil||rover.Action!="repair"||
            !target.Ready||target.Team!=rover.Team||target.Building||target.Airborne||target.Path.Count==0||
            rover.Position.DistanceSquaredTo(target.Position)<=1.4f*1.4f)return false;
        var next=rover.Position.MoveToward(target.Position,rover.Speed*dt);
        if(!CanMoveTo(rover,next))return false;
        MobileRepairDistance[rover.Team]=MobileRepairDistance.GetValueOrDefault(rover.Team)+rover.Position.DistanceTo(next);
        rover.Facing=(target.Position-rover.Position).Normalized();rover.Position=next;trafficMovers.Add(rover.Id);return true;
    }
    private void RepairResonanceNeighbors(Unit rover,Unit primary)
    {
        if(!Rules.RepairLinks||rover.Faction!=Faction.Resonance)return;
        foreach(var ally in Units.Where(u=>u.Ready&&u.Team==rover.Team&&u.Id!=rover.Id&&u.Id!=primary.Id&&!u.Building&&!u.Airborne&&
            u.Hp<u.MaxHp&&u.Position.DistanceSquaredTo(primary.Position)<=1.4f*1.4f&&u.Position.DistanceSquaredTo(rover.Position)<=rover.Range*rover.Range&&ClearShot(rover.Position,u.Position))
            .OrderBy(u=>u.Hp/u.MaxHp).ThenBy(u=>u.Id).Take(2))
        {
            float amount=Math.Min(Math.Min(rover.Variant.RepairAmount*.5f,ally.MaxHp-ally.Hp),Teams[rover.Team].Credits*3);
            if(amount<=0)break;
            ally.Hp+=amount;Teams[rover.Team].Credits-=amount/3;
            RepairLinkHealing[rover.Team]=RepairLinkHealing.GetValueOrDefault(rover.Team)+amount;
            RepairLinkCredits[rover.Team]=RepairLinkCredits.GetValueOrDefault(rover.Team)+amount/3;
            Shots.Add(new(rover.Position,ally.Position,true,Time,SourceKind:Kind.Medic,SourceFaction:Faction.Resonance));
        }
    }
}
