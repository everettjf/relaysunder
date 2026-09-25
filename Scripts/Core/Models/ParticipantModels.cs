// ParticipantModels.cs — 定义参与者模型配置、预算、请求响应和传输接口。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Valid、Validate、RequestUri。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
/// <summary>模型传输服务的类型标识。</summary>
public enum ModelService { OpenAI, Compatible, Ollama }
/// <summary>约定模型回复的编码格式。</summary>
public enum ModelOutputFormat { JsonSchema, JsonObject, Text }
/// <summary>模型在席位中承担的战略或战术角色。</summary>
[Flags] public enum ModelRole { None=0, Strategy=1, Tactics=2 }
/// <summary>参与者模型配置；凭据通过引用获取，不把密钥写进配置。</summary>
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
        var chat=ModelEndpointPolicy.CompletionUri(BaseUrl);
        if(Service==ModelService.OpenAI)
        {
            if(chat.Host!="api.openai.com"||chat.Scheme!="https"||chat.Port!=443||chat.AbsolutePath!="/v1/chat/completions")
                throw new ArgumentException("Official OpenAI profiles use https://api.openai.com/v1.");
            return new("https://api.openai.com/v1/responses");
        }
        return Service==ModelService.Compatible?chat:new Uri(BaseUrl.TrimEnd('/')+"/api/chat");
    }
}
/// <summary>发送到服务端的已捕获请求数据，不应保留实时世界。</summary>
public sealed record ModelRequest(string System,string Observation,JsonNode Schema);
/// <summary>模型服务的响应内容与用量反馈。</summary>
public sealed record ModelReply(string Content,string Error,int InputTokens=0,int OutputTokens=0,bool UsageKnown=false);
/// <summary>参与者模型的异步传输接口，可由真实客户端或测试替身实现。</summary>
public interface IParticipantModel : IDisposable
{
    ModelProfile Profile { get; }
    Task<ModelReply> Complete(ModelRequest request,CancellationToken cancellation);
}
