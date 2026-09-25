using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SignalFront;
public sealed record ParticipantStrategy(int Owner,int Enemy,string Production,bool Expand,float Until);
public sealed record ParticipantModelUsage(int Owner,int Requests,int Tokens,int Failures,bool UsageKnown,bool Disabled=false);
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
