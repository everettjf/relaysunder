// AiScheduling.cs — 按等待时间与紧急程度选择 AI 请求批次，限制饥饿与重复抢占。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：Next。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
/// <summary>按等待时间与紧急程度选择 AI 请求批次，限制饥饿与重复抢占。</summary>
public static class AiScheduling
{
    // Bounded urgency bonus lets old requests overtake repeatedly urgent units.
    public static float Age(Unit u,float now)=>Math.Max(0,now-Math.Max(u.SchedulingStartedAt,Math.Max(0,u.LastRequest)));
    public static float Priority(Unit u,float now)=>Age(u,now)+(u.Source=="Pending"?12:0)+(u.Hp<u.MaxHp*.35f?20:0);
    public static bool Urgent(Simulation sim,Unit unit)=>unit.Hp<unit.MaxHp*Math.Max(.35f,unit.RetreatThreshold)&&BattleObservation.HasIncomingThreat(sim,unit);
    public static Unit[] Next(Simulation sim,bool adaptive=false,bool separateSupport=false)
    {
        var eligible=sim.Units.Where(u=>sim.AiReviewReason(u)!="").OrderByDescending(u=>Priority(u,sim.Time)).ThenBy(u=>u.Id).ToArray();
        if(eligible.Length==0)return Array.Empty<Unit>();
        var team=eligible.Where(u=>u.Team==eligible[0].Team);
        if(!adaptive)return team.Take(4).ToArray();
        team=team.Where(u=>u.Airborne==eligible[0].Airborne&&(!u.Airborne||u.Kind==eligible[0].Kind));
        if(separateSupport)team=team.Where(u=>(u.Kind==Kind.Medic)==(eligible[0].Kind==Kind.Medic));
        // Keep the oldest/most urgent leader so bounded priority still prevents starvation.
        // Do not pad urgent requests with ordinary work or bury an urgent unit in a large batch.
        return Urgent(sim,eligible[0])?team.Where(u=>Urgent(sim,u)).Take(2).ToArray():
            team.TakeWhile(u=>!Urgent(sim,u)).Take(8).ToArray();
    }
}
