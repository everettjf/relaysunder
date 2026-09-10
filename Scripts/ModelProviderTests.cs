using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
public static class ModelProviderTests
{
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
        var standby=new Simulation(expandedMap:false){Time=200};standby.Rocks.Clear();standby.Units.RemoveAll(u=>!u.Building);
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
