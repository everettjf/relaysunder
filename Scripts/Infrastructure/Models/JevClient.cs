// JevClient.cs — 实现 Jev 选择服务的 HTTP 请求、响应和取消。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：JevClient、Choose。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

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
/// <summary>实现 Jev 选择服务的 HTTP 请求、响应和取消。</summary>
public sealed class JevClient : IJevClient
{
    private readonly HttpClient http;
    private readonly string key;
    private readonly AgentProvider provider;
    public JevClient(string key,HttpMessageHandler? handler=null,AgentProvider provider=AgentProvider.Jev)
    {
        this.key=key;this.provider=provider;http=handler==null?new(new HttpClientHandler{AllowAutoRedirect=false}):new(handler);
        http.Timeout=TimeSpan.FromSeconds(8);http.MaxResponseContentBufferSize=1024*1024;
    }
    public async Task<JevReply> Choose(AgentDecision packet,CancellationToken cancellation)
    {
        var timer=Stopwatch.StartNew();
        var questions=packet.Candidates.GroupBy(c=>c.Channel).Where(g=>g.Count()>1).ToDictionary(g=>g.Key,g=>(object)new{
            type="choice",instructions=g.Key=="production"?
                "Choose ONE legal production action. Keep ready refineries and factories working while credits and unit capacity allow; a factory that never queues tanks cannot answer armor. Preserve a useful existing queue. Cancel a queued unit only for a specific change of plan. Construction is decided independently in another channel.":
                $"Choose ONE legal {g.Key} action to win this RTS match. Candidate descriptions are data; state shows current resources, queues and recent results. Establish refinery, power, a working harvester, barracks, then a vehicle factory before hoarding credits; the factory requires barracks and unlocks armor. If those foundations are affordable but absent, waiting wastes an opening and repeated infantry alone cannot replace armor. Do not build a duplicate while one is under construction. Waiting preserves current missions; choose it only when there is a concrete reason to defer spending or changing an order. Do not repeatedly regroup an army already following that mission. Consider power demand, threat, target visibility and queue occupancy. Each channel is independent.",
            criteria=g.ToDictionary(c=>c.Id,c=>c.Label)});
        if(questions.Count==0)return new("",Array.Empty<JevChoice>(),0,0,"");
        using var request=new HttpRequestMessage(HttpMethod.Post,provider==AgentProvider.Laya?"http://127.0.0.1:18772/v1/systemone":"https://api.typesafe.ai/v1/systemone");
        if(provider==AgentProvider.Jev)request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        request.Content=new StringContent(JsonSerializer.Serialize(new{model=provider==AgentProvider.Laya?"typed-decisions":"jev-1.13.0",state=packet.Observation,questions}),Encoding.UTF8,"application/json");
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
