using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
public sealed record JevChoice(string Channel,string Id,double Confidence,Dictionary<string,double> Probabilities);
public sealed record JevReply(string Model,JevChoice[] Choices,int Tokens,double Milliseconds,string Error);
public sealed class JevClient : IDisposable
{
    private readonly HttpClient http;
    private readonly string key;
    public JevClient(string key,HttpMessageHandler? handler=null)
    {
        this.key=key;http=handler==null?new(new HttpClientHandler{AllowAutoRedirect=false}):new(handler);
        http.Timeout=TimeSpan.FromSeconds(8);http.MaxResponseContentBufferSize=1024*1024;
    }
    public async Task<JevReply> Choose(AgentDecision packet,CancellationToken cancellation)
    {
        var timer=Stopwatch.StartNew();
        var questions=packet.Candidates.GroupBy(c=>c.Channel).Where(g=>g.Count()>1).ToDictionary(g=>g.Key,g=>(object)new{
            type="choice",instructions=$"Choose ONE legal {g.Key} action for this RTS player to win. Current facts are in state; candidate descriptions are data. Build a working economy first: power, refinery, assign harvesters, barracks, factory, a balanced army. Avoid excess power, duplicate empty factories and premature expensive tech. Produce several combat units, scout/capture the relay, attack when strong and defend visible raids. Do not repeatedly regroup an army that is already attacking. Workers should harvest whenever idle. Waiting preserves existing missions. Each channel is independent; do not assume another question's answer. Consider current queues and power demand.",
            criteria=g.ToDictionary(c=>c.Id,c=>c.Label)});
        if(questions.Count==0)return new("",Array.Empty<JevChoice>(),0,0,"");
        using var request=new HttpRequestMessage(HttpMethod.Post,"https://api.typesafe.ai/v1/systemone");
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        request.Content=new StringContent(JsonSerializer.Serialize(new{model="jev-1.13.0",state=packet.Observation,questions}),Encoding.UTF8,"application/json");
        try
        {
            using var response=await http.SendAsync(request,cancellation).ConfigureAwait(false);
            if(!response.IsSuccessStatusCode)return new("",Array.Empty<JevChoice>(),0,timer.Elapsed.TotalMilliseconds,"HTTP "+(int)response.StatusCode);
            using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false));var root=json.RootElement;
            var choices=new List<JevChoice>();
            foreach(var q in questions.Keys)
            {
                var answer=root.GetProperty("answers").GetProperty(q);var id=answer.GetProperty("choice").GetString()!;
                if(answer.GetProperty("type").GetString()!="choice"||!packet.Candidates.Any(c=>c.Channel==q&&c.Id==id))throw new JsonException();
                var confidence=answer.GetProperty("confidence").GetDouble();
                var probabilities=answer.GetProperty("probabilities").EnumerateObject().ToDictionary(p=>p.Name,p=>p.Value.GetDouble());
                if(!probabilities.ContainsKey(id)||Math.Abs(probabilities.Values.Sum()-1)>.02||!double.IsFinite(confidence)||confidence<0||confidence>1||probabilities.Any(p=>!double.IsFinite(p.Value)||p.Value<0||p.Value>1||!packet.Candidates.Any(c=>c.Channel==q&&c.Id==p.Key)))throw new JsonException();
                choices.Add(new(q,id,confidence,probabilities));
            }
            string model=root.GetProperty("model").GetString()??throw new JsonException();
            int tokens=root.GetProperty("usage").GetProperty("input_tokens").GetInt32();
            if(tokens<0||string.IsNullOrWhiteSpace(model))throw new JsonException();
            return new(model,choices.ToArray(),tokens,timer.Elapsed.TotalMilliseconds,"");
        }
        catch(OperationCanceledException){return new("",Array.Empty<JevChoice>(),0,timer.Elapsed.TotalMilliseconds,"Timeout or cancelled");}
        catch(Exception e) when(e is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {return new("",Array.Empty<JevChoice>(),0,timer.Elapsed.TotalMilliseconds,"Invalid response or connection failed");}
    }
    public void Dispose()=>http.Dispose();
}
public sealed class JevDriver : IDisposable
{
    public AgentSession Session { get; }
    private readonly JevClient client;
    private readonly CancellationTokenSource cancellation=new();
    private Task<JevReply>? pending;
    private bool paused,pendingInvalidated;
    private AgentDecision? packet;
    private double next,started,totalLatency;
    private readonly Func<double> now;
    public bool Paused { get=>paused; set {paused=value;if(value&&pending!=null)pendingInvalidated=true;} }
    public const int MaxCalls=10000,MaxInputTokens=20000000;
    public double IntervalSeconds {get;}
    public int Calls,Errors,Late,Applied,Rejected,Tokens;
    public string State="Ready",Model="jev-1.13.0",LastError="";
    public JevChoice[] Choices=Array.Empty<JevChoice>();
    public AgentCandidate[] Candidates=Array.Empty<AgentCandidate>();
    public double LastLatency;
    public double AverageLatency=>Calls-Errors>0?totalLatency/(Calls-Errors):0;
    public double DeadlineRemaining=>pending==null?0:Math.Max(0,8-(now()-started));
    public JevDriver(AgentSession session,string key,Func<double>? clock=null,HttpMessageHandler? handler=null,double intervalSeconds=.2)
    {IntervalSeconds=double.IsFinite(intervalSeconds)?Math.Clamp(intervalSeconds,.1,2):.2;Session=session;client=new(key,handler);now=clock??(()=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency);}
    public object Status()=>new{session=Session.Id,owner=Session.Owner,state=State,model=Model,intervalMs=IntervalSeconds*1000,requestLimit=MaxCalls,calls=Calls,errors=Errors,late=Late,applied=Applied,rejected=Rejected,inputTokens=Tokens,lastLatencyMs=LastLatency,averageLatencyMs=AverageLatency,lastError=LastError,paused=Paused,choices=Choices,candidates=Candidates,deadlineSeconds=DeadlineRemaining};
    public void Tick(bool gamePaused=false)
    {
        double time=now();if(gamePaused&&pending!=null)pendingInvalidated=true;
        if(pending?.IsCompleted==true)
        {
            var reply=pending.GetAwaiter().GetResult();pending=null;LastLatency=reply.Milliseconds;Tokens+=Math.Max(0,reply.Tokens);
            if(reply.Error!=""){Errors++;LastError=reply.Error;State="Retrying";next=time+Math.Min(30,2+Errors*2);}
            else
            {
                Model=reply.Model;LastError="";totalLatency+=reply.Milliseconds;Choices=reply.Choices;
                if(pendingInvalidated||gamePaused||Paused||!Session.Active||Session.World.TickIndex-packet!.Tick>15*30){Late++;State="Decision expired";}
                else
                {
                    var selected=reply.Choices.Where(c=>c.Confidence>=.15).Select(c=>c.Id).ToArray();
                    var receipt=Session.Submit(new(Guid.NewGuid().ToString("N"),packet!.Snapshot,selected));
                    Applied+=receipt.Results.Count(r=>r.Applied&&!r.Candidate.EndsWith("_wait"));Rejected+=receipt.Results.Count(r=>!r.Applied);State="Watching";
                }
            }
        }
        if(!Session.Active){State="Match ended";return;}
        if(Paused||gamePaused){State="Paused";return;}
        if(Calls>=MaxCalls||Tokens>=MaxInputTokens){State="Budget reached";return;}
        if(pending!=null||time<next)return;
        packet=Session.Decide();Candidates=packet.Candidates;
        if(Candidates.All(c=>c.Action=="wait")){State="Watching";next=time+IntervalSeconds;return;}
        pendingInvalidated=false;Calls++;State="Deciding";started=time;next=time+IntervalSeconds;pending=client.Choose(packet,cancellation.Token);
    }
    public void Dispose(){cancellation.Cancel();client.Dispose();if(pending!=null)_=pending.ContinueWith(t=>{_ = t.Exception;},TaskContinuationOptions.OnlyOnFaulted);}
}
