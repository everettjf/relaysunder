// ModelProviderTests.cs — 回归验证：组装聊天补全请求并提取供应商响应内容。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：RunLive、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>回归验证：组装聊天补全请求并提取供应商响应内容。</summary>
public static class ModelProviderTests
{
    /// <summary>模型传输测试的 HTTP 替身，隔离真实服务依赖。</summary>
    private sealed class Handler : HttpMessageHandler
    {
        public Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> Reply=null!;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>Reply(request,token);
    }
    public static async Task RunLive(Action<bool,string> check)
    {
        using var brain=new OllamaBrain{CompatibleBaseUrl="http://127.0.0.1:11434/v1"};
        var sim=new Simulation{ComputerEnabled=false};var unit=sim.Units.First(u=>u.Team==0&&!u.Building&&u.Armed);
        foreach(var model in new[]{"qwen2.5:7b","API / qwen2.5:7b"})
        {
            var reply=await brain.Decide(model,sim,new[]{unit},true,CancellationToken.None,includeReason:false,keyedOutput:true);
            check(reply.Error==""&&reply.Decisions.Count==1,"Live provider returns a decoded decision: "+model+" / "+reply.Error);
            var d=reply.Decisions.Single();
            check(sim.Apply(d.Id,d.Revision,d.Action,d.Target,d.Reason,true,out _),"Live provider decision passes world validation: "+model);
        }
    }
    /// <summary>回归验证：组装聊天补全请求并提取供应商响应内容；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static async Task Run(Action<bool,string> check)
    {
        check(OllamaBrain.CompletionUri("https://example.com/v1/").AbsoluteUri=="https://example.com/v1/chat/completions","Compatible API preserves base path");
        foreach(var url in new[]{"http://example.com/v1","https://key@example.com/v1","https://example.com/v1?key=secret","file:///tmp/test"})
        {
            bool rejected=false;try{OllamaBrain.CompletionUri(url);}catch(ArgumentException){rejected=true;}
            check(rejected,"Provider rejects unsafe or ambiguous URL");
        }
        var sim=new Simulation{ComputerEnabled=false};var unit=sim.Units.First(u=>u.Team==0&&!u.Building&&u.Armed);
        var handler=new Handler();using var brain=new OllamaBrain(handler){CompatibleBaseUrl="http://localhost:1234/v1",CompatibleApiKey="test-session-key"};
        handler.Reply=async(request,ct)=>{
            using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            check(request.RequestUri!.AbsolutePath=="/v1/chat/completions"&&request.Headers.Authorization?.Parameter=="test-session-key","Compatible request uses configured endpoint and bearer authentication");
            check(body.RootElement.GetProperty("model").GetString()=="test-model"&&body.RootElement.GetProperty("messages").GetArrayLength()==2&&!body.RootElement.TryGetProperty("keep_alive",out _),"Compatible payload uses model and chat messages without Ollama options");
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{choices=new[]{new{message=new{content=$"{{\"d\":[{{\"i\":{unit.Id},\"a\":\"hold\",\"t\":-1}}]}}"}}}}))};
        };
        var result=await brain.Decide("API / test-model",sim,new[]{unit},true,CancellationToken.None,includeReason:false);
        check(result.Error==""&&result.Decisions.Single().Revision==unit.Revision,"Compatible reply decodes with original revision");
        var armorTank=sim.Spawn(0,Kind.Tank,new Godot.Vector2(10,10));armorTank.Faction=Faction.Bastion;armorTank.BraceTimer=1.5f;
        using(var armorBrain=new OllamaBrain(new Handler{Reply=async(request,ct)=>
        {
            using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var messages=body.RootElement.GetProperty("messages");
            using var observation=JsonDocument.Parse(messages[1].GetProperty("content").GetString()!);
            var armor=observation.RootElement.GetProperty("stationaryArmor");
            check(sim.StationaryArmorEnabled?armor.GetArrayLength()==1&&armor[0].GetProperty("id").GetInt32()==armorTank.Id&&armor[0].GetProperty("ready").GetBoolean():armor.GetArrayLength()==0,
                "tactical request advertises owned armor state only under enabled combat rules");
            check(messages[0].GetProperty("content").GetString()!.Contains(Combat.StationaryArmorDescription)==sim.StationaryArmorEnabled,
                "tactical armor instructions match saved combat rules");
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{message=new{content=$"{{\"d\":[{{\"i\":{armorTank.Id},\"a\":\"hold\",\"t\":-1}}]}}"}}))};
        }}))
        {
            foreach(bool enabled in new[]{true,false})
            foreach(bool lean in new[]{false,true})
            {
                sim.StationaryArmorEnabled=enabled;
                var armorResult=await armorBrain.Decide("test-model",sim,new[]{armorTank},true,CancellationToken.None,includeReason:false,leanFacts:lean,sharedFacts:lean);
                check(armorResult.Error=="","armor capability survives normal and shared lean request formats");
            }
            sim.StationaryArmorEnabled=true;
        }
        var focusWorld=new Simulation(playerFaction:Faction.Resonance){ComputerEnabled=false,ParticipantRulesRevision=8,Time=3};
        var focusTank=focusWorld.Spawn(0,Kind.Tank,new Godot.Vector2(10,10));
        var focusEnemy=focusWorld.Spawn(1,Kind.Tank,new Godot.Vector2(11,10));
        var hiddenEnemy=focusWorld.Spawn(1,Kind.Tank,new Godot.Vector2(50,50));
        var focusFactory=focusWorld.Spawn(0,Kind.Factory,new Godot.Vector2(8,10));
        focusWorld.Spawn(0,Kind.PowerPlant,new Godot.Vector2(8,11));focusWorld.Spawn(0,Kind.PowerPlant,new Godot.Vector2(8,12));
        focusWorld.Supports.Add(new(0,focusFactory.Id,focusEnemy.Position,Faction.Resonance,2.5f));
        focusWorld.Supports.Add(new(0,focusFactory.Id,hiddenEnemy.Position,Faction.Resonance,2.5f));focusWorld.RefreshVision();
        using(var focusBrain=new OllamaBrain(new Handler{Reply=async(request,ct)=>
        {
            using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var messages=body.RootElement.GetProperty("messages");
            using var observation=JsonDocument.Parse(messages[1].GetProperty("content").GetString()!);
            var focus=observation.RootElement.GetProperty("signalFocus");
            check(focusWorld.ParticipantRulesRevision<8?focus.GetArrayLength()==0:
                focus.GetArrayLength()==1&&focus[0].GetProperty("id").GetInt32()==focusTank.Id&&
                focus[0].GetProperty("targets").EnumerateArray().Select(t=>t.GetInt32()).SequenceEqual(new[]{focusEnemy.Id}),
                "tactical focus reports visible eligible targets without revealing hidden suppressed units");
            check(messages[0].GetProperty("content").GetString()!.Contains(focusWorld.ParticipantRulesRevision>=13?Combat.ResonancePulseFocusDescription:Combat.ResonanceFocusDescription)==(focusWorld.ParticipantRulesRevision>=8),
                "tactical focus prompt respects archived rule version");
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{message=new{content=$"{{\"d\":[{{\"i\":{focusTank.Id},\"a\":\"hold\",\"t\":-1}}]}}"}}))};
        }}))
        foreach(int focusRevision in new[]{7,8,13})foreach(bool lean in new[]{false,true})
        {
            focusWorld.ParticipantRulesRevision=focusRevision;
            var reply=await focusBrain.Decide("test-model",focusWorld,new[]{focusTank},true,CancellationToken.None,includeReason:false,leanFacts:lean,sharedFacts:lean);
            check(reply.Error=="","focus facts survive ordinary and shared compact requests");
        }
        var modelAircraft=focusWorld.Spawn(0,Kind.Hornet,new Godot.Vector2(10,11));focusWorld.RefreshVision();
        using(var aircraftBrain=new OllamaBrain(new Handler{Reply=async(request,ct)=>
        {
            using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var messages=body.RootElement.GetProperty("messages");
            using var observation=JsonDocument.Parse(messages[1].GetProperty("content").GetString()!);
            var abilities=observation.RootElement.GetProperty("unitAbilities");
            string? expected=modelAircraft.Faction switch
            {
                Faction.Bastion when focusWorld.ParticipantRulesRevision>=15=>Combat.FragmentationDescription,
                Faction.Veil when focusWorld.ParticipantRulesRevision>=14=>Combat.OrbitFireDescription,
                Faction.Resonance when focusWorld.ParticipantRulesRevision>=16=>Combat.AirFocusDescription,
                _=>null
            };
            check(expected==null?abilities.GetArrayLength()==0:abilities.GetArrayLength()==1&&abilities[0].GetProperty("id").GetInt32()==modelAircraft.Id&&
                abilities[0].GetProperty("abilities").EnumerateArray().Select(x=>x.GetString()).SequenceEqual(new[]{expected}),"actual aircraft model request includes only its own supported faction ability");
            var focus=observation.RootElement.GetProperty("signalFocus");bool eligible=modelAircraft.Faction==Faction.Resonance&&focusWorld.ParticipantRulesRevision>=16;
            check(eligible?focus.GetArrayLength()==1&&focus[0].GetProperty("id").GetInt32()==modelAircraft.Id&&
                focus[0].GetProperty("targets").EnumerateArray().Select(x=>x.GetInt32()).SequenceEqual(new[]{focusEnemy.Id}):focus.GetArrayLength()==0,
                "aircraft model focus lists visible eligible target without hidden enemy or unrequested tank");
            check(messages[0].GetProperty("content").GetString()!.Contains(Combat.AirFocusDescription)==eligible,
                "aircraft system prompt gives correct air focus multiplier only under supported rules");
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{message=new{content=$"{{\"d\":[{{\"i\":{modelAircraft.Id},\"a\":\"hold\",\"t\":-1}}]}}"}}))};
        }}))
        foreach(int aircraftRevision in new[]{13,14,15,16})foreach(var aircraftFaction in new[]{Faction.Bastion,Faction.Veil,Faction.Resonance})foreach(bool lean in new[]{false,true})
        {
            focusWorld.ParticipantRulesRevision=aircraftRevision;modelAircraft.Faction=aircraftFaction;
            var aircraftReply=await aircraftBrain.Decide("test-model",focusWorld,new[]{modelAircraft},true,CancellationToken.None,includeReason:false,leanFacts:lean,sharedFacts:lean);
            check(aircraftReply.Error=="","aircraft capability survives ordinary and shared lean actual requests");
        }
        var mobileWorld=new Simulation(playerFaction:Faction.Veil){ComputerEnabled=false,ParticipantRulesRevision=10};
        var mobileTank=mobileWorld.Spawn(0,Kind.Tank,new Godot.Vector2(10,10));
        mobileWorld.Spawn(0,Kind.Tank,new Godot.Vector2(11,10)); // Not requested: never include it in the ability batch.
        using(var mobileBrain=new OllamaBrain(new Handler{Reply=async(request,ct)=>
        {
            using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var messages=body.RootElement.GetProperty("messages");
            using var observation=JsonDocument.Parse(messages[1].GetProperty("content").GetString()!);
            var ids=observation.RootElement.GetProperty("skirmishTanks").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
            check(mobileWorld.ParticipantRulesRevision>=10?ids.SequenceEqual(new[]{mobileTank.Id}):ids.Length==0,
                "skirmish model capability includes only requested tanks under supported rules");
            check(messages[0].GetProperty("content").GetString()!.Contains(Combat.SkirmishDescription)==(mobileWorld.ParticipantRulesRevision>=10),
                "skirmish model instructions preserve old rule behavior");
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{message=new{content=$"{{\"d\":[{{\"i\":{mobileTank.Id},\"a\":\"hold\",\"t\":-1}}]}}"}}))};
        }}))
        foreach(int mobileRevision in new[]{9,10})foreach(bool lean in new[]{false,true})
        {
            mobileWorld.ParticipantRulesRevision=mobileRevision;
            var reply=await mobileBrain.Decide("test-model",mobileWorld,new[]{mobileTank},true,CancellationToken.None,includeReason:false,leanFacts:lean,sharedFacts:lean);
            check(reply.Error=="","skirmish capability survives ordinary and shared compact requests");
        }
        var precisionWorld=new Simulation(playerFaction:Faction.Veil){ComputerEnabled=false,ParticipantRulesRevision=12};
        var precisionGun=precisionWorld.Spawn(0,Kind.Artillery,new Godot.Vector2(10,10));
        using(var precisionBrain=new OllamaBrain(new Handler{Reply=async(request,ct)=>
        {
            using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            using var observation=JsonDocument.Parse(body.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!);
            var abilities=observation.RootElement.GetProperty("unitAbilities");
            check(precisionWorld.ParticipantRulesRevision<12?abilities.GetArrayLength()==0:
                abilities.GetArrayLength()==1&&abilities[0].GetProperty("id").GetInt32()==precisionGun.Id&&
                abilities[0].GetProperty("abilities")[0].GetString()==Combat.PrecisionSiegeDescription,
                "tactical model receives precision single-target weapon facts only under enabled rules");
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{message=new{content=$"{{\"d\":[{{\"i\":{precisionGun.Id},\"a\":\"hold\",\"t\":-1}}]}}"}}))};
        }}))
        foreach(int precisionRevision in new[]{11,12})foreach(bool lean in new[]{false,true})
        {
            precisionWorld.ParticipantRulesRevision=precisionRevision;
            var reply=await precisionBrain.Decide("test-model",precisionWorld,new[]{precisionGun},true,CancellationToken.None,includeReason:false,leanFacts:lean,sharedFacts:lean);
            check(reply.Error=="","precision weapon facts survive ordinary and shared compact requests");
        }
        sim.Order(unit,"hold",-1,unit.Position,"Player override",true);
        var decision=result.Decisions.Single();
        check(!sim.Apply(decision.Id,decision.Revision,decision.Action,decision.Target,decision.Reason,true,out _),"Compatible reply cannot overwrite newer player order");
        foreach(var body in new[]{"{}","{\"choices\":[]}","{\"choices\":[{\"message\":{\"content\":null}}]}","not json"})
        {
            handler.Reply=(_,_)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(body)});
            result=await brain.Decide("API / test-model",sim,new[]{unit},true,CancellationToken.None,includeReason:false);
            check(result.Error!=""&&result.Decisions.Count==0,"Malformed or empty compatible response yields no orders");
        }
        handler.Reply=(_,_)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized){Content=new StringContent("test-session-key")});
        result=await brain.Decide("API / test-model",sim,new[]{unit},true,CancellationToken.None);
        check(result.Error!=""&&!result.Error.Contains("test-session-key"),"Provider failure does not expose API key or response body");
        handler.Reply=async(_,ct)=>{await Task.Delay(Timeout.Infinite,ct);return new HttpResponseMessage(HttpStatusCode.OK);};
        using var cancel=new CancellationTokenSource();
        var pending=brain.Decide("API / test-model",sim,new[]{unit},true,cancel.Token);
        float before=sim.Time;int revision=unit.Revision;
        for(int i=0;i<90;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(!pending.IsCompleted&&sim.Time>before+2&&unit.Revision==revision&&unit.Source=="Player","Local simulation continues during unresolved API request and preserves player command");
        sim.ComputerEnabled=true;sim.Time=200;sim.Rocks.Clear();
        var squad=Enumerable.Range(0,4).Select(i=>sim.Spawn(1,Kind.Tank,new Godot.Vector2(25+i%2,10+i/2))).ToArray();
        var origin=squad[0].Position;
        for(int i=0;i<90;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(!pending.IsCompleted&&squad.All(u=>u.Source=="Rules")&&squad[0].Position.DistanceTo(origin)>.3f,"Local commander launches and moves ground squad while API never responds");
        var standby=new Simulation(expandedMap:false){Time=200};standby.Rocks.Clear();standby.MutableUnits.RemoveAll(u=>!u.Building);
        var reserves=Enumerable.Range(0,4).Select(i=>standby.Spawn(1,Kind.Tank,new Godot.Vector2(15+i%2,10+i/2))).ToArray();
        foreach(var u in reserves){standby.Order(u,"hold",-1,u.Position,"Model standby");u.LastDecisionAt=standby.Time;}
        standby.Time=219;standby.TickHybridAi();
        check(reserves.All(u=>u.Source=="Ollama"),"Fresh model standby is preserved");
        var resumed=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(standby.Snapshot())));
        resumed.Time=221;resumed.TickHybridAi();
        check(reserves.All(u=>resumed.Get(u.Id)!.Source=="Rules"&&resumed.Get(u.Id)!.Action=="advance"),"Expired model standby returns saved ground squad to local commander");
        standby.Order(reserves[0],"hold",-1,reserves[0].Position,"Player hold",true);
        standby.Time=221;standby.TickHybridAi();
        check(reserves[0].Source=="Player"&&reserves[0].Action=="hold","Standby expiry preserves explicit player hold");
        var defender=reserves[1];standby.Order(defender,"hold",-1,defender.Position,"Model firing position");defender.LastDecisionAt=190;
        standby.Spawn(0,Kind.Infantry,defender.Position+Godot.Vector2.Right*2);standby.RefreshVision();standby.ReleaseExpiredModelStandby();
        check(defender.Source=="Ollama","Standby expiry preserves useful firing position");
        cancel.Cancel();result=await pending;
        check(result.Error=="Cancelled"&&result.Decisions.Count==0,"Cancelled compatible request returns no orders");
        handler.Reply=async(request,ct)=>{
            using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            check(request.RequestUri!.AbsolutePath=="/api/chat"&&request.Headers.Authorization==null&&body.RootElement.TryGetProperty("format",out _),"Ollama retains native schema and never receives compatible API key");
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{message=new{content=$"{{\"d\":[{{\"i\":{unit.Id},\"a\":\"hold\",\"t\":-1}}]}}"}}))};
        };
        result=await brain.Decide("local-model",sim,new[]{unit},true,CancellationToken.None,includeReason:false);
        check(result.Error==""&&result.Decisions.Count==1,"Optional Ollama still decodes native replies");
    }
}
