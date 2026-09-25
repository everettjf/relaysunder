using Godot;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
public static class ParticipantProviderLiveAudit
{
    public static async Task Run(SceneTree tree)
    {
        try
        {
            var participants=new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with
                {Model=new(){ProfileId="live"+p.Id,Roles=p.Id<2?ModelRole.Strategy|ModelRole.Tactics:ModelRole.None}}));
            var sim=new Simulation(participants:participants){ComputerEnabled=false};
            var profiles=new[]{
                new ModelProfile("live0",ModelService.Ollama,"http://127.0.0.1:11434","qwen3:4b-instruct-2507-q4_K_M"){TimeoutSeconds=60},
                new ModelProfile("live1",ModelService.Compatible,"http://127.0.0.1:11434/v1","qwen2.5:3b"){TimeoutSeconds=60}};
            for(int owner=0;owner<profiles.Length;owner++)
            {
                using var client=new ParticipantModelClient(profiles[owner]);
                var watch=System.Diagnostics.Stopwatch.StartNew();
                var reply=await client.Complete(StrategyRequestBuilder.Create(sim,owner),CancellationToken.None);
                if(reply.Error!="")throw new Exception(profiles[owner].Service+" strategy: "+reply.Error);
                using(var document=JsonDocument.Parse(reply.Content))
                {
                    var p=document.RootElement;
                    if(!sim.ApplyStrategy(owner,p.GetProperty("enemy").GetInt32(),p.GetProperty("production").GetString()!,p.GetProperty("expand").GetBoolean()))
                        throw new Exception("Live strategy failed world validation");
                }
                using var brain=new OllamaBrain{Provider=client};
                var unit=sim.Units.First(u=>u.Team==owner&&u.Kind==Kind.Infantry);
                var tactics=await brain.Decide(profiles[owner].Model,sim,new[]{unit},true,CancellationToken.None,includeReason:false,keyedOutput:true,packedGround:true);
                if(tactics.Error!=""||tactics.Decisions.Count!=1)throw new Exception(profiles[owner].Service+" tactics: "+tactics.Error);
                var d=tactics.Decisions.Single();
                if(!sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true,out var rejection))throw new Exception("Live tactical order rejected: "+rejection);
                GD.Print(JsonSerializer.Serialize(new{owner,service=profiles[owner].Service.ToString(),model=profiles[owner].Model,strategy=sim.StrategyFor(owner),tacticalAction=d.Action,
                    seconds=watch.Elapsed.TotalSeconds,input=reply.InputTokens+tactics.PromptTokens,output=reply.OutputTokens+tactics.OutputTokens}));
            }
            GD.Print("PARTICIPANT_PROVIDER_LIVE_OK");tree.Quit();
        }
        catch(Exception e){GD.PrintErr("PARTICIPANT_PROVIDER_LIVE_FAILED "+e.Message);tree.Quit(1);}
    }
}
