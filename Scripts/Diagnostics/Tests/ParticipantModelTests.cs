// ParticipantModelTests.cs — 回归验证参与者模型契约的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
/// <summary>回归验证参与者模型契约的正常路径与边界条件。</summary>
public static class ParticipantModelTests
{
    /// <summary>模型传输测试的 HTTP 替身，隔离真实服务依赖。</summary>
    private sealed class Handler : HttpMessageHandler
    {
        public Func<HttpRequestMessage,Task<HttpResponseMessage>> Reply=null!;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>Reply(request);
    }
    /// <summary>参与者模型测试替身，允许控制完成、失败或取消时机。</summary>
    private sealed class Fake(string id) : IParticipantModel
    {
        public ModelProfile Profile {get;}=new(id,ModelService.Compatible,"http://localhost:1234/v1",id);
        public Func<ModelRequest,CancellationToken,Task<ModelReply>> Reply=(_,_)=>Task.FromResult(new ModelReply("","unavailable"));
        public int Calls;
        public Task<ModelReply> Complete(ModelRequest r,CancellationToken c){Calls++;return Reply(r,c);}
        public void Dispose(){}
    }
    /// <summary>回归验证参与者模型契约的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static async Task Run(Action<bool,string> check)
    {
        var setup=new ParticipantLobbySettings(MatchParticipants.OneAgainstComputers(5).Players.ToArray(),true);
        setup.Players[3]=setup.Players[3] with {RuleSet=RuleSet.Expansion,Model=new(){ProfileId="local-strategy",Roles=ModelRole.Strategy}};
        string setupJson=JsonSerializer.Serialize(setup,SaveGame.Options);
        var loadedSetup=JsonSerializer.Deserialize<ParticipantLobbySettings>(setupJson,SaveGame.Options)!;
        var loadedMatch=new MatchParticipants(loadedSetup.Players,loadedSetup.SharedAllianceVision);
        check(loadedMatch.Players.Count==6&&loadedMatch.SharedAllianceVision&&loadedMatch.Players[3].RuleSet==RuleSet.Expansion&&loadedMatch.Players[3].Model.ProfileId=="local-strategy"&&loadedMatch.Players[3].Model.Roles==ModelRole.Strategy,
            "lobby preferences retain six seats, alliances, shared vision and independent model settings using production serializer");
        var request=new ModelRequest("Choose hold.","{}",JsonNode.Parse("""{"type":"object","properties":{"hold":{"type":"boolean"}},"required":["hold"],"additionalProperties":false}""")!);
        foreach(var service in Enum.GetValues<ModelService>())
        {
            var profile=new ModelProfile("test",service,service==ModelService.OpenAI?"https://api.openai.com/v1":service==ModelService.Ollama?"http://localhost:11434":"http://localhost:1234/v1","chosen-model");
            var handler=new Handler();using var client=new ParticipantModelClient(profile,"test-key",handler);
            handler.Reply=async message=>
            {
                var body=JsonNode.Parse(await message.Content!.ReadAsStringAsync())!;
                check(message.Headers.Authorization?.Parameter=="test-key"&&body["model"]!.GetValue<string>()=="chosen-model",service+" preserves selected model and bearer credential");
                check(message.RequestUri!.AbsolutePath==(service==ModelService.OpenAI?"/v1/responses":service==ModelService.Ollama?"/api/chat":"/v1/chat/completions"),service+" uses its own protocol endpoint");
                if(service==ModelService.OpenAI)check(body["store"]!.GetValue<bool>()==false&&body["text"]!["format"]!["type"]!.GetValue<string>()=="json_schema"&&body["max_output_tokens"]!.GetValue<int>()==1024,"Responses uses nonstored structured output and an explicit output limit");
                string payload=service switch
                {
                    ModelService.OpenAI=>"""{"status":"completed","output":[{"type":"reasoning"},{"type":"message","content":[{"type":"output_text","text":"{\"hold\":true}"}]}],"usage":{"input_tokens":10,"output_tokens":5}}""",
                    ModelService.Compatible=>"""{"choices":[{"finish_reason":"stop","message":{"content":"{\"hold\":true}"}}],"usage":{"prompt_tokens":10,"completion_tokens":5}}""",
                    _=>"""{"done":true,"message":{"content":"{\"hold\":true}"},"prompt_eval_count":10,"eval_count":5}"""
                };
                return new(HttpStatusCode.OK){Content=new StringContent(payload)};
            };
            var result=await client.Complete(request,CancellationToken.None);
            check(result.Error==""&&result.Content=="{\"hold\":true}"&&result.InputTokens==10&&result.OutputTokens==5&&result.UsageKnown,service+" extracts content and token accounting");
            handler.Reply=_=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized){Content=new StringContent("test-key")});
            result=await client.Complete(request,CancellationToken.None);
            check(result.Error=="HTTP 401"&&!result.Error.Contains("test-key"),service+" failure hides credentials and server body");
        }
        var badHandler=new Handler{Reply=_=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("""{"status":"incomplete","output":[{"type":"message","content":[{"type":"output_text","text":"{\"hold\":true}"}]}]}""")})};
        using(var client=new ParticipantModelClient(new("openai",ModelService.OpenAI,"https://api.openai.com/v1","selected"),handler:badHandler))
            check((await client.Complete(request,CancellationToken.None)).Error!="","incomplete Responses output is rejected even if its text parses");

        var players=MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with {Model=new(){ProfileId="model"+p.Id,Roles=ModelRole.Strategy}}).ToArray();
        var sim=new Simulation(participants:new MatchParticipants(players));
        using(var observation=JsonDocument.Parse(StrategyRequestBuilder.Create(sim,0).Observation))
        {
            var root=observation.RootElement;
            var roster=root.GetProperty("roster").EnumerateArray().ToArray();
            check(root.GetProperty("faction").GetString()=="Bastion"&&
                roster.Any(v=>v.GetProperty("kind").GetString()=="StormConduit")&&
                !roster.Any(v=>v.GetProperty("kind").GetString()=="MissileSilo"),"strategy observation includes only the owner's faction technology");
            var factory=roster.Single(v=>v.GetProperty("kind").GetString()=="Factory");
            check(factory.GetProperty("prerequisite").GetString()=="Barracks"&&factory.GetProperty("roles").GetString()=="Production",
                "strategy roster explains actual production prerequisite and capability");
        }
        var slow=new Fake("model0");var fast=new Fake("model1");var third=new Fake("model2");
        var delayed=new TaskCompletionSource<ModelReply>();slow.Reply=(_,_)=>delayed.Task;
        fast.Reply=(_,_)=>Task.FromResult(new ModelReply("""{"enemy":2,"production":"siege","expand":true}""","",10,5,true));
        third.Reply=(_,_)=>Task.FromResult(new ModelReply("""{"enemy":0,"production":"armor","expand":false}""","",10,5,true));
        double now=0;
        using(var runtime=new ParticipantModelRuntime(sim,new[]{slow,fast,third},clock:()=>now))
        {
            runtime.Tick();runtime.Tick();runtime.Tick();
            check(slow.Calls==1&&fast.Calls==1&&third.Calls==1&&runtime.States[1].Applied==1&&runtime.States[2].Applied==1,"slow owner does not starve two other owners under global concurrency two");
            check(sim.EnemyBase(1).Team==2&&sim.StrategyFor(1)?.Production=="siege","accepted strategic model plan changes real director target");
            float before=sim.Time;for(int i=0;i<90;i++){sim.TickHybridAi();sim.Tick(1f/30);}
            check(sim.Time>before+2&&runtime.States[0].Applied==0,"simulation advances while one provider has no response");
            now=11;runtime.Tick();delayed.SetResult(new("""{"enemy":1,"production":"siege","expand":true}""",""));runtime.Tick();
            check(runtime.States[0].Failures==1&&sim.StrategyFor(0)==null,"timeout cancels ownership of a late strategic response");
            runtime.Disable(1);
            check(sim.StrategyFor(1)==null&&runtime.States[1].Disabled,"disabling one model immediately restores its rule strategy");
            var disabledSave=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            int callsBefore=fast.Calls;
            using(var resumed=new ParticipantModelRuntime(disabledSave,new[]{slow,fast,third},clock:()=>now))
            {
                resumed.Tick();
                check(resumed.States[1].Disabled&&fast.Calls==callsBefore&&disabledSave.StrategyFor(1)==null,"immediate save and reload keeps a disabled owner's model off without another request");
            }
        }
        var alliance=MatchParticipants.OneAgainstComputers(2);
        var allied=new Simulation(participants:alliance){ComputerEnabled=false};
        allied.Spawn(2,Kind.Tank,allied.Base(1).Position+new Vector2(2,0));allied.RefreshVision();
        using(var world=JsonDocument.Parse(JsonSerializer.Serialize(BattleObservation.WorldPayload(BattleObservation.Observe(allied,new[]{allied.Base(1)}),true,1,alliance))))
            check(world.RootElement.GetProperty("allies").GetArrayLength()>0&&world.RootElement.GetProperty("enemies").GetArrayLength()==0,"multi-owner model payload identifies visible allies without inventing hidden enemies");
        var encoded=SaveGame.Encode(sim.Snapshot());
        check(encoded.Contains("model0")&&!encoded.Contains("test-key"),"participant model roles and profile references save without provider credentials");
        var restored=Simulation.Restore(SaveGame.Decode(encoded));
        check(restored.Participants!.Players[2].Model.Roles==ModelRole.Strategy,"per-owner optional model configuration survives save restore");
        check(restored.StrategyFor(2)?.Production=="armor"&&restored.WorldHash()==sim.WorldHash(),"accepted strategic intent and expiry survive save restore");

        var tacticalPlayers=MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with {Model=new(){ProfileId="tactical",Roles=p.Id==0?ModelRole.Tactics:ModelRole.None}});
        var tacticalSim=new Simulation(participants:new MatchParticipants(tacticalPlayers)){ComputerEnabled=false};
        var tactician=new Fake("tactical");
        var delayedTactics=new TaskCompletionSource<ModelReply>();ModelRequest? observed=null;
        tactician.Reply=(r,_)=>{observed=r;return delayedTactics.Task;};
        now=0;
        using(var runtime=new ParticipantModelRuntime(tacticalSim,new[]{tactician},clock:()=>now))
        {
            runtime.Tick();
            using var observation=JsonDocument.Parse(observed!.Observation);
            var ids=observation.RootElement.GetProperty("requested").EnumerateArray().Select(u=>u.GetProperty("id").GetInt32()).ToArray();
            var locked=tacticalSim.Get(ids[0])!;
            tacticalSim.Order(locked,"hold",-1,locked.Position,"manual",true);
            var decisions=ids.ToDictionary(id=>id.ToString(),_=>"hold:-1");
            delayedTactics.SetResult(new(JsonSerializer.Serialize(decisions),"",10,5,true));
            for(int i=0;i<10&&runtime.States[0].Applied==0;i++){await Task.Delay(1);runtime.Tick();}
            check(locked.Source=="Player"&&runtime.States[0].Rejected==1&&runtime.States[0].Applied==ids.Length-1,"delayed tactical batch preserves a newer manual order and applies only valid sibling orders");
            check(runtime.States[0].LastRejection=="Order revision changed","rejected late model decision exposes the state-change reason to the monitor");
        }

        var budgetConfig=MatchParticipants.FreeForAll(2,false).Players.Select(p=>p with {Model=new(){ProfileId="budget",Roles=ModelRole.Strategy,RequestsPerMatch=1}});
        var budgetSim=new Simulation(participants:new MatchParticipants(budgetConfig)){ComputerEnabled=false};
        var budget=new Fake("budget");
        budget.Reply=(r,_)=>{using var d=JsonDocument.Parse(r.Observation);int owner=d.RootElement.GetProperty("owner").GetInt32();return Task.FromResult(new ModelReply(JsonSerializer.Serialize(new{enemy=1-owner,production="balanced",expand=false}),"",1,1,true));};
        using(var runtime=new ParticipantModelRuntime(budgetSim,new[]{budget},clock:()=>now))
        {
            runtime.Tick();runtime.Tick();budgetSim.Time=100;now=100;runtime.Tick();
            check(budget.Calls==2&&runtime.States.All(s=>s.Requests==1),"per-match request limits stop each owner independently");
        }
        var loadedBudget=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(budgetSim.Snapshot())));
        using(var runtime=new ParticipantModelRuntime(loadedBudget,new[]{budget},clock:()=>now))
        {
            runtime.Tick();check(budget.Calls==2,"save and resume cannot reset spent model request budgets");
        }
        var foreignSim=new Simulation(participants:new MatchParticipants(tacticalPlayers)){ComputerEnabled=false};
        tactician.Reply=(_,_)=>Task.FromResult(new ModelReply(JsonSerializer.Serialize(new Dictionary<string,string>{{foreignSim.Base(2).Id.ToString(),"hold:-1"}}),""));
        using(var runtime=new ParticipantModelRuntime(foreignSim,new[]{tactician},clock:()=>now))
        {
            runtime.Tick();runtime.Tick();
            check(runtime.States[0].Failures==1&&runtime.States[0].Applied==0,"a model batch naming another owner's unit is rejected before application");
        }
    }
}
