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
public enum ModelService { OpenAI, Compatible, Ollama }
public enum ModelOutputFormat { JsonSchema, JsonObject, Text }
[Flags] public enum ModelRole { None=0, Strategy=1, Tactics=2 }
public sealed record ParticipantModelConfig
{
    public string ProfileId { get; init; }="";
    public ModelRole Roles { get; init; }=ModelRole.None;
    public int RequestsPerMinute { get; init; }=12;
    public int RequestsPerMatch { get; init; }=300;
    public int TokensPerMatch { get; init; }=100000;
    public int TacticsInterval { get; init; }=8;
    public int StrategyInterval { get; init; }=25;
    public bool Valid()=>ProfileId!=null&&ProfileId.Length<=100&&(Roles&~(ModelRole.Strategy|ModelRole.Tactics))==0&&
        (Roles==ModelRole.None||!string.IsNullOrWhiteSpace(ProfileId))&&RequestsPerMinute is >=1 and <=60&&RequestsPerMatch is >=1 and <=10000&&
        TokensPerMatch is >=1000 and <=10000000&&TacticsInterval is >=2 and <=60&&StrategyInterval is >=10 and <=120;
}
// Persist connection metadata and a credential reference, never the credential itself.
public sealed record ModelProfile(string Id,ModelService Service,string BaseUrl,string Model)
{
    public ModelOutputFormat OutputFormat { get; init; }=ModelOutputFormat.JsonSchema;
    public string CredentialRef { get; init; }="";
    public int TimeoutSeconds { get; init; }=10;
    public int MaxOutputTokens { get; init; }=1024;
    public int RequestsPerMinute { get; init; }=30;
    public void Validate()
    {
        if(string.IsNullOrWhiteSpace(BaseUrl)||string.IsNullOrWhiteSpace(Id)||Id.Length>100||string.IsNullOrWhiteSpace(Model)||Model.Length>200||
            !Enum.IsDefined(Service)||!Enum.IsDefined(OutputFormat)||TimeoutSeconds is <1 or >120||MaxOutputTokens is <128 or >8192||
            RequestsPerMinute is <1 or >120||CredentialRef==null||CredentialRef.Length>100)throw new ArgumentException("Invalid model profile.");
        _=RequestUri();
    }
    public Uri RequestUri()
    {
        // Reuse the URL validator: HTTPS or loopback HTTP, no URL credentials/query.
        var chat=OllamaBrain.CompletionUri(BaseUrl);
        if(Service==ModelService.OpenAI)
        {
            if(chat.Host!="api.openai.com"||chat.Scheme!="https"||chat.Port!=443||chat.AbsolutePath!="/v1/chat/completions")
                throw new ArgumentException("Official OpenAI profiles use https://api.openai.com/v1.");
            return new("https://api.openai.com/v1/responses");
        }
        return Service==ModelService.Compatible?chat:new Uri(BaseUrl.TrimEnd('/')+"/api/chat");
    }
}
public sealed record ModelRequest(string System,string Observation,JsonNode Schema);
public sealed record ModelReply(string Content,string Error,int InputTokens=0,int OutputTokens=0,bool UsageKnown=false);
public interface IParticipantModel : IDisposable
{
    ModelProfile Profile { get; }
    Task<ModelReply> Complete(ModelRequest request,CancellationToken cancellation);
}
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
