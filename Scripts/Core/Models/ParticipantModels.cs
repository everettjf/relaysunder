using System;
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
public sealed record ModelRequest(string System,string Observation,JsonNode Schema);
public sealed record ModelReply(string Content,string Error,int InputTokens=0,int OutputTokens=0,bool UsageKnown=false);
public interface IParticipantModel : IDisposable
{
    ModelProfile Profile { get; }
    Task<ModelReply> Complete(ModelRequest request,CancellationToken cancellation);
}
