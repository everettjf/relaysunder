// ParticipantModelClient.cs — 把不可变参与者模型请求发送到服务并解析回复。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：ParticipantModelClient、CreateRequest、Complete、Parse。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
/// <summary>把不可变参与者模型请求发送到服务并解析回复。</summary>
public sealed class ParticipantModelClient : IParticipantModel
{
    public ModelProfile Profile { get; }
    private readonly HttpClient http;
    private readonly string credential;
    public ParticipantModelClient(ModelProfile profile,string credential="",HttpMessageHandler? handler=null)
    {
        profile.Validate();Profile=profile;this.credential=credential;
        http=handler==null?new(new HttpClientHandler{AllowAutoRedirect=false}):new(handler);
        http.Timeout=TimeSpan.FromSeconds(profile.TimeoutSeconds);http.MaxResponseContentBufferSize=1024*1024;
    }
    internal HttpRequestMessage CreateRequest(ModelRequest input)
    {
        var messages=new JsonArray(new JsonObject{["role"]="system",["content"]=input.System+" Return only a JSON object. Schema: "+input.Schema.ToJsonString()},
            new JsonObject{["role"]="user",["content"]=input.Observation});
        var schema=new JsonObject{["type"]="json_schema",["name"]="game_decision",["strict"]=true,["schema"]=input.Schema.DeepClone()};
        var body=new JsonObject{["model"]=Profile.Model,["stream"]=false};
        if(Profile.Service==ModelService.OpenAI)
        {
            body["input"]=messages;body["store"]=false;body["max_output_tokens"]=Profile.MaxOutputTokens;
            body["text"]=new JsonObject{["format"]=Profile.OutputFormat==ModelOutputFormat.JsonSchema?schema:
                new JsonObject{["type"]=Profile.OutputFormat==ModelOutputFormat.JsonObject?"json_object":"text"}};
        }
        else
        {
            body["messages"]=messages;
            if(Profile.Service==ModelService.Ollama)
            {
                body["options"]=new JsonObject{["temperature"]=0,["num_predict"]=Profile.MaxOutputTokens};
                if(Profile.OutputFormat!=ModelOutputFormat.Text)body["format"]=Profile.OutputFormat==ModelOutputFormat.JsonSchema?input.Schema.DeepClone():JsonValue.Create("json");
            }
            else
            {
                body["max_tokens"]=Profile.MaxOutputTokens;
                if(Profile.OutputFormat==ModelOutputFormat.JsonSchema)
                {
                    schema.Remove("type");body["response_format"]=new JsonObject{["type"]="json_schema",["json_schema"]=schema};
                }
                else if(Profile.OutputFormat==ModelOutputFormat.JsonObject)body["response_format"]=new JsonObject{["type"]="json_object"};
            }
        }
        var request=new HttpRequestMessage(HttpMethod.Post,Profile.RequestUri()) {Content=new StringContent(body.ToJsonString(),Encoding.UTF8,"application/json")};
        if(!string.IsNullOrWhiteSpace(credential))request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",credential);
        return request;
    }
    public async Task<ModelReply> Complete(ModelRequest input,CancellationToken cancellation)
    {
        try
        {
            using var request=CreateRequest(input);
            using var response=await http.SendAsync(request,cancellation).ConfigureAwait(false);
            if(!response.IsSuccessStatusCode)return new("","HTTP "+(int)response.StatusCode);
            using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false));
            return Parse(doc.RootElement);
        }
        catch(Exception e) when(e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or IndexOutOfRangeException)
        {return new("",cancellation.IsCancellationRequested?"Cancelled":"Invalid or unavailable model response");}
    }
    private ModelReply Parse(JsonElement root)
    {
        int ReadInt(JsonElement value,string key)=>value.TryGetProperty(key,out var n)&&n.TryGetInt32(out var result)&&result>=0?result:0;
        var metrics=root.TryGetProperty("usage",out var usage)?usage:root;
        string inputKey=Profile.Service==ModelService.OpenAI?"input_tokens":Profile.Service==ModelService.Compatible?"prompt_tokens":"prompt_eval_count";
        string outputKey=Profile.Service==ModelService.OpenAI?"output_tokens":Profile.Service==ModelService.Compatible?"completion_tokens":"eval_count";
        bool known=metrics.TryGetProperty(inputKey,out var input)&&input.TryGetInt32(out int inputCount)&&inputCount>=0&&
            metrics.TryGetProperty(outputKey,out var output)&&output.TryGetInt32(out int outputCount)&&outputCount>=0;
        ModelReply Result(string text,string error)=>new(text,error,ReadInt(metrics,inputKey),ReadInt(metrics,outputKey),known);
        string content;
        if(Profile.Service==ModelService.OpenAI)
        {
            if(root.GetProperty("status").GetString()!="completed")return Result("","Incomplete model response");
            var messages=root.GetProperty("output").EnumerateArray().Where(i=>i.GetProperty("type").GetString()=="message").ToArray();
            var parts=messages.SelectMany(m=>m.GetProperty("content").EnumerateArray()).ToArray();
            if(parts.Any(p=>p.GetProperty("type").GetString()=="refusal"))return Result("","Model refused");
            content=string.Concat(parts.Where(p=>p.GetProperty("type").GetString()=="output_text").Select(p=>p.GetProperty("text").GetString()));
        }
        else if(Profile.Service==ModelService.Compatible)
        {
            var choice=root.GetProperty("choices")[0];
            if(choice.TryGetProperty("finish_reason",out var finish)&&finish.GetString()!="stop")return Result("","Incomplete model response");
            content=choice.GetProperty("message").GetProperty("content").GetString()??"";
        }
        else
        {
            if(root.TryGetProperty("done",out var done)&&!done.GetBoolean())return Result("","Incomplete model response");
            if(root.TryGetProperty("done_reason",out var reason)&&reason.GetString()=="length")return Result("","Incomplete model response");
            content=root.GetProperty("message").GetProperty("content").GetString()??"";
        }
        if(string.IsNullOrWhiteSpace(content))return Result("","Empty model response");
        return Result(content,"");
    }
    public void Dispose()=>http.Dispose();
}
