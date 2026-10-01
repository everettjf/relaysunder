// ParticipantReplayControls.cs — 记录参与者手动控制与运输等操作，保留回放所需参数。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：GuardPlayerUnit、LoadPlayerTransport、UnloadPlayerTransport、RecordParticipantControl。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// 本分文件负责：记录参与者手动控制与运输等操作，保留回放所需参数；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public void GuardPlayerUnit(Unit unit)
    {
        Order(unit,"hold",-1,unit.Position,"Guarding position",true);
        EnableGuardReaction(unit);
        RecordParticipantControl(unit,"guard-reactions");
    }
    // The recorded hold already owns revision/path changes; this second replay
    // entry restores only the guard stance, exactly as the live command does.
    internal void EnableGuardReaction(Unit unit)
    {
        unit.LockUntil=0;
        if(Rules.BattleUsability){unit.Guarding=true;unit.GuardOrigin=unit.Position;}
    }
    public bool LoadPlayerTransport(int owner,Unit transport,IEnumerable<Unit> troops,out string message)
    {
        var before=transport.Passengers.Select(p=>p.Id).ToHashSet();
        if(!LoadTransport(owner,transport,troops,out message))return false;
        if(Recording&&(Participants!=null||ModernControls))Replay.Add(new(TickIndex,transport.Id,"transport-load",0,0,0,"Player transport",false)
            {Owner=owner,PassengerIds=transport.Passengers.Where(p=>!before.Contains(p.Id)).Select(p=>p.Id).ToArray()});
        return true;
    }
    public bool UnloadPlayerTransport(Unit transport,out string message)
    {
        if(!UnloadTransport(transport,out message))return false;
        RecordParticipantControl(transport,"transport-unload");return true;
    }
    private void RecordParticipantControl(Unit unit,string action,int value=0,Vector2 point=default)
    {
        if(Recording&&(Participants!=null||ModernControls))Replay.Add(new(TickIndex,unit.Id,action,value,point.X,point.Y,"Player setting",false){Owner=unit.Team});
    }
    public void SetPlayerAiLevel(Unit unit,int level)
    {
        if(level is <0 or >1)throw new ArgumentOutOfRangeException(nameof(level));
        unit.AiLevel=level;unit.Revision++;RecordParticipantControl(unit,"ai-level",level);
    }
    public void SetPlayerRetreatPolicy(Unit unit,RetreatPolicy policy)
    {
        if(!Enum.IsDefined(policy))throw new ArgumentOutOfRangeException(nameof(policy));
        unit.RetreatPolicy=policy;unit.Revision++;RecordParticipantControl(unit,"retreat-policy",(int)policy);
    }
    public void SetPlayerRepair(Unit building,bool enabled)
    {
        building.RepairEnabled=enabled;RecordParticipantControl(building,"repair-setting",enabled?1:0);
    }
    public bool SetPlayerProductionHold(Unit building,bool held,out string message)
    {
        message=GameText.T("Nothing is in production there.");
        if(!Rules.ProductionHold||Finished||!building.Alive||!building.Building||building.Queue.Count==0||building.ProductionHeld==held)return false;
        building.ProductionHeld=held;RecordParticipantControl(building,"hold-production",held?1:0);
        message=GameText.T(held?"Production on hold.":"Production resumed.");return true;
    }
    public bool SetPlayerRally(Unit building,Vector2 point,out string message)
    {
        bool accepted;
        if(building.Kind==Kind.Refinery)accepted=SetRefineryRally(building,point,out message);
        else
        {
            accepted=CanSetRally(building,point);
            if(accepted)building.Rally=point;
            message=GameText.T(accepted?"Rally point updated.":building.Kind==Kind.Shipyard?"Choose navigable water connected to this shipyard.":"Choose reachable terrain for the rally point.");
        }
        if(accepted)RecordParticipantControl(building,"rally",point:point);
        return accepted;
    }
    public bool CancelPlayerBuilding(Unit building,out string message)
    {
        if(!CancelBuilding(building,out message))return false;
        RecordParticipantControl(building,"cancel-building");return true;
    }
    public bool CancelPlayerProduction(Unit building)
    {
        if(!CancelProduction(building))return false;
        RecordParticipantControl(building,"cancel-production");return true;
    }
    public bool SellPlayerBuilding(Unit building,out string message)
    {
        if(!SellBuilding(building,out message))return false;
        RecordParticipantControl(building,"sell-building");return true;
    }
}
