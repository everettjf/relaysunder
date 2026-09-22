using Godot;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
public static class JevTests
{
    internal static Simulation World(){var world=new Simulation(participants:new MatchParticipants(new[]{new ParticipantConfig(0,0,ParticipantController.ExternalAgent,Faction.Bastion,0,0),new ParticipantConfig(1,1,ParticipantController.Computer,Faction.Veil,1,1)})){ComputerEnabled=false};world.ResetPathPlanning();return world;}
    public static async Task Run(Action<bool,string> check)
    {
        var world=World();var session=new AgentSession(world,0);var packet=session.Decide();
        check(!world.IsComputer(0),"Jev: external owner does not run the computer director");
        var enemy=world.Spawn(1,Kind.PrismTank,new(world.Width-2,world.Height-2));world.RefreshVision();
        using(var observation=JsonDocument.Parse(JsonSerializer.Serialize(session.Observe())))
            check(!observation.RootElement.GetProperty("visible").EnumerateArray().Any(u=>u.GetProperty("id").GetInt32()==enemy.Id),"Jev: observation excludes hidden enemies");
        var power=packet.Candidates.First(c=>c.Id=="build_PowerPlant");float credits=world.Teams[0].Credits;
        var input=new AgentSubmission("power",packet.Snapshot,new[]{power.Id});var receipt=session.Submit(input);
        check(receipt.Results.Single().Applied&&world.Teams[0].Credits==credits-150,"Jev: selected legal construction spends real credits");
        check(ReferenceEquals(receipt,session.Submit(input))&&world.Teams[0].Credits==credits-150,"Jev: idempotent retries cannot spend twice");
        bool reused=false;try{session.Submit(input with{Choices=new[]{"economy_wait"}});}catch(ArgumentException){reused=true;}
        check(reused,"Jev: request identity cannot be reused for another action");
        check(!session.Submit(new("forged",packet.Snapshot,new[]{"give_money"})).Results.Single().Applied,"Jev: forged action rejected");
        packet=session.Decide();var tactical=packet.Candidates.First(c=>c.Id=="advance");world.Get(tactical.Units[0])!.Revision++;
        check(!session.Submit(new("stale",packet.Snapshot,new[]{tactical.Id})).Results.Single().Applied,"Jev: stale unit revisions rejected");
        packet=session.Decide();world.Time+=16;
        check(!session.Submit(new("expired",packet.Snapshot,new[]{"economy_wait"})).Results.Single().Applied,"Jev: expired snapshot rejected");
        bool malformed=false;try{session.Submit(new("null-choice",packet.Snapshot,new[]{(string)null!}));}catch(ArgumentException){malformed=true;}
        check(malformed,"Jev: null candidate IDs are rejected before entering the event feed");
        var recorder=(Session:(AgentSession?)null,World:(Simulation?)null);
        var (log,report)=ReplayRunner.RecordAndVerify("external-agent",()=>World(),180,(s,tick)=>
        {
            recorder.World=s;recorder.Session??=new(s,0);
            if(tick==0){var decision=recorder.Session.Decide();recorder.Session.Submit(new("record",decision.Snapshot,new[]{"build_PowerPlant","advance"}));}
        },s=>s.TickHybridAi());
        check(report.Contains("REPLAY_MATCH_OK")&&log.Entries.Count>=2,"Jev: external construction and army orders replay deterministically: "+report);
        world=World();session=new(world,0);packet=session.Decide();
        using(var client=new JevClient("test-only",new FakeHandler()))
        {
            var reply=await client.Choose(packet,CancellationToken.None);
            check(reply.Error==""&&reply.Choices.Any(c=>c.Id=="build_PowerPlant")&&reply.Tokens==100,"Jev: typed provider answers parse with usage");
        }
        using(var client=new JevClient("test-only",new FakeHandler(true)))
            check((await client.Choose(packet,CancellationToken.None)).Error!="","Jev: unknown provider choices cannot reach the game");
        double clock=0;
        world=World();session=new(world,0);
        using(var driver=new JevDriver(session,"test-only",()=>clock,new FakeHandler()))
        {
            driver.Tick();driver.Paused=true;driver.Paused=false;
            await Task.Delay(30);driver.Tick();
            check(driver.Late==1&&driver.Applied==0,"Jev: pausing invalidates a pending decision even after resuming");
            clock=3;driver.Tick();await Task.Delay(30);driver.Tick();
            check(driver.Applied>0,"Jev: a fresh decision after resume executes");
            driver.Calls=JevDriver.MaxCalls;clock=6;driver.Tick();
            check(driver.State=="Budget reached","Jev: request budget stops paid calls");
        }
        world=World();session=new(world,0);packet=session.Decide();
        double cadenceClock=0;
        using(var fast=new JevDriver(session,"test-only",()=>cadenceClock,new FakeHandler()))
        {
            fast.Tick();await Task.Delay(30);fast.Tick();cadenceClock=.199;fast.Tick();
            check(fast.Calls==1,"Jev: 200ms cadence does not issue early requests");
            cadenceClock=.2;fast.Tick();
            check(fast.Calls==2&&fast.IntervalSeconds==.2,"Jev: next request starts at 200ms without a two-second floor");
            fast.Tick();check(fast.Calls==2,"Jev: high-frequency loop never queues duplicate in-flight calls");
        }
        world=World();session=new(world,0);packet=session.Decide();
        var portProbe=new System.Net.Sockets.TcpListener(IPAddress.Loopback,0);portProbe.Start();int port=((IPEndPoint)portProbe.LocalEndpoint).Port;portProbe.Stop();
        using var server=new AgentHttpServer(port);using var http=new System.Net.Http.HttpClient{BaseAddress=new Uri(server.Address),Timeout=TimeSpan.FromSeconds(5)};
        var unauthorized=await http.GetAsync("/v1/observation");check(unauthorized.StatusCode==HttpStatusCode.Unauthorized,"Jev API: unauthenticated requests rejected");
        http.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",server.Token);
        async Task<HttpResponseMessage> Request(HttpRequestMessage message,bool paused=false)
        {
            var task=http.SendAsync(message);
            for(int i=0;i<500&&!task.IsCompleted;i++){server.Pump(session,new{state="test"},paused);await Task.Delay(2);}
            return await task;
        }
        using(var response=await Request(new(HttpMethod.Get,"/v1/observation")))
            check(response.IsSuccessStatusCode&&(await response.Content.ReadAsStringAsync()).Contains(session.Id),"Jev API: authenticated observer reads the bound session");
        using(var response=await Request(new(HttpMethod.Post,"/v1/actions"){Content=new StringContent(JsonSerializer.Serialize(new AgentSubmission("http",packet.Snapshot,new[]{"build_PowerPlant"})),Encoding.UTF8,"application/json")},true))
            check(response.StatusCode==HttpStatusCode.Conflict,"Jev API: paused games reject action execution");
        using(var response=await Request(new(HttpMethod.Post,"/v1/actions"){Content=new StringContent(JsonSerializer.Serialize(new AgentSubmission("http",packet.Snapshot,new[]{"build_PowerPlant"})),Encoding.UTF8,"application/json")}))
            check(response.IsSuccessStatusCode&&world.Units.Any(u=>u.Team==0&&u.Kind==Kind.PowerPlant),"Jev API: HTTP action mutates the simulation on its owner thread");
    }
    private sealed class FakeHandler(bool invalid=false):HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellation)
        {
            using var doc=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellation));
            var answers=doc.RootElement.GetProperty("questions").EnumerateObject().ToDictionary(q=>q.Name,q=>
            {string id=invalid?"invalid_action":q.Value.GetProperty("criteria").EnumerateObject().Select(v=>v.Name).FirstOrDefault(v=>v=="build_PowerPlant")??q.Value.GetProperty("criteria").EnumerateObject().First().Name;return new{type="choice",choice=id,confidence=.9,probabilities=new System.Collections.Generic.Dictionary<string,double>{{id,1}}};});
            return new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{model="jev-test",answers,usage=new{input_tokens=100,output_tokens=10}}))};
        }
    }
}
