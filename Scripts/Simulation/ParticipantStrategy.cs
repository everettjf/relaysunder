// ParticipantStrategy.cs — 保存和应用参与者战略选择及模型用量。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ApplyStrategy。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SignalFront;
/// <summary>保存和应用参与者战略选择及模型用量。</summary>
public sealed record ParticipantStrategy(int Owner,int Enemy,string Production,bool Expand,float Until);
/// <summary>单参与者模型请求、令牌与失败等用量记录。</summary>
public sealed record ParticipantModelUsage(int Owner,int Requests,int Tokens,int Failures,bool UsageKnown,bool Disabled=false);
// 本分文件负责：保存和应用参与者战略选择及模型用量；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    public readonly System.Collections.Generic.Dictionary<int,ParticipantStrategy> ModelStrategies=new();
    public readonly System.Collections.Generic.Dictionary<int,ParticipantModelUsage> ModelUsage=new();
    public ParticipantStrategy? StrategyFor(int owner)=>ModelStrategies.TryGetValue(owner,out var plan)&&Time<plan.Until?plan:null;
    internal bool ApplyStrategy(int owner,int enemy,string production,bool expand)
    {
        if(Participants==null||Finished||!Lifecycle!.IsActive(owner)||!Lifecycle.IsActive(enemy)||!AreHostile(owner,enemy)||
            !(Participants.Players[owner].Model.Roles.HasFlag(ModelRole.Strategy)||Participants.Players[owner].RuleBaseline)||
            !new[]{"balanced","armor","siege"}.Contains(production))return false;
        ModelStrategies[owner]=new(owner,enemy,production,expand,Time+45);
        if(Recording)Replay.Add(new(TickIndex,owner,"model-strategy",enemy,0,0,"Strategy",false){Owner=owner,Strategy=ModelStrategies[owner]});
        return true;
    }
}
