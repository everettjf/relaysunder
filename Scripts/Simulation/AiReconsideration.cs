// AiReconsideration.cs — 捕获 AI 请求时的态势并判断结果返回前是否需要重审。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：SenseAiContext、BeginAiRequest、ConfirmAiReview、AiReviewReason。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：捕获 AI 请求时的态势并判断结果返回前是否需要重审；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    /// <summary>请求发出时保存的单位态势，用于判断后续变化。</summary>
    private sealed record AiContext(float Health,string Enemies,string Patients,string Ore,int Relay,bool CombatPhase,int Level,RetreatPolicy RetreatPolicy);
    /// <summary>保存请求态势与下一次允许重审的模拟时间。</summary>
    private sealed record AiReview(AiContext Context,float NextAt);
    private readonly Dictionary<int,(int Revision,AiContext Context)> aiRequests=new();
    private readonly Dictionary<int,AiReview> aiReviews=new();
    private AiContext SenseAiContext(Unit unit)
    {
        string enemies=string.Join(",",Units.Where(v=>v.Ready&&v.Kind!=Kind.Wall&&AreHostile(v.Team,unit.Team)&&CanSee(unit.Team,v)&&v.Position.DistanceTo(unit.Position)<=unit.Range+2).Select(v=>v.Id).OrderBy(id=>id));
        string patients=unit.Kind!=Kind.Medic?"":string.Join(",",Units.Where(v=>v.Ready&&v.Team==unit.Team&&v.Id!=unit.Id&&!v.Airborne&&((v.Hp<v.MaxHp*.9f&&!OvertimeBlocksRepair(v))||NeedsEngineeringReset(unit,v))&&v.Position.DistanceTo(unit.Position)<=6).Select(v=>v.Id).OrderBy(id=>id));
        string ore=unit.Kind!=Kind.Harvester?"":string.Join(",",Ores.Where(o=>IsExplored(unit.Team,o.Position)&&KnownOreAmount(unit.Team,o)>0&&InHarvestArea(unit,o.Position)).Select(o=>o.Id).OrderBy(id=>id));
        return new(unit.Hp,enemies,patients,ore,unit.Armed?RelayOwner:-1,unit.Armed&&Time>=150,unit.AiLevel,unit.RetreatPolicy);
    }
    public void BeginAiRequest(Unit unit)
    {
        // Keep the observation from request time, so damage during inference is not forgotten.
        aiRequests[unit.Id]=(unit.Revision,SenseAiContext(unit));unit.LastRequest=Time;
        foreach(int id in aiReviews.Keys.Where(id=>Get(id)==null).ToArray())aiReviews.Remove(id);
        foreach(int id in aiRequests.Keys.Where(id=>Get(id)==null).ToArray())aiRequests.Remove(id);
    }
    private void ConfirmAiReview(Unit unit,int requestedRevision)
    {
        var context=aiRequests.TryGetValue(unit.Id,out var request)&&request.Revision==requestedRevision?request.Context:SenseAiContext(unit);
        float interval=context.Enemies.Length>0?8:unit.Kind==Kind.Harvester?60:unit.Kind==Kind.Medic?20:30;
        aiReviews[unit.Id]=new(context,Time+interval);aiRequests.Remove(unit.Id);
    }
    public string AiReviewReason(Unit unit)
    {
        if(!unit.Ready||unit.Building||Time<unit.LockUntil)return "";
        if(RuleRetreatInProgress(unit))return "";
        if(unit.Source is "Pending" or "Player")return "Control delegated";
        if(!aiReviews.TryGetValue(unit.Id,out var review))return "Initial review";
        var now=SenseAiContext(unit);
        if(now.Level!=review.Context.Level)return "AI level changed";
        if(now.RetreatPolicy!=review.Context.RetreatPolicy)return "Retreat policy changed";
        if(now.Health<review.Context.Health-.5f)return "Damage received";
        if(now.Enemies!=review.Context.Enemies)return "Nearby threats changed";
        if(now.Patients!=review.Context.Patients)return "Repair needs changed";
        if(now.Ore!=review.Context.Ore)return "Mining access changed";
        if(now.Relay!=review.Context.Relay)return "Relay ownership changed";
        if(now.CombatPhase!=review.Context.CombatPhase)return "Opening phase ended";
        if(unit.Action is "attack" or "repair"&&Get(unit.Target)==null)return "Target lost";
        if(unit.Action=="attack"&&Get(unit.Target) is { } target&&!CanSee(unit.Team,target))return "Target out of sight";
        if(Time>=review.NextAt)return "Periodic review";
        return "";
    }
}
