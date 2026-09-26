// MapAiTests.cs — AI 地图提案隔离、版本拒绝、取消及双协议传输回归。
// 学习顺序：MapAiPlan.cs → MapAiCoordinator.cs → MapAiClient.cs。
// 使用方式：自检使用内存 HTTP handler，不连接真实服务或读取凭据。
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
public static class MapAiTests
{
    public const string Reply="""{"summary":"Twin lakes","operations":[{"tool":"water","x":30,"y":10,"width":3,"height":4,"symmetry":"horizontal"}]}""";
    public sealed class FakeClient : IMapAiClient
    {
        public TaskCompletionSource<string> Completion=new();
        public CancellationToken Token;
        public Task<string> Complete(MapAiPrompt p,CancellationToken token){Token=token;return Completion.Task;}
    }
    private sealed class Handler(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> send) : HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>send(request,token); }
    public static async Task Run(Action<bool,string> check)
    {
        var original=CustomMap.Blank();var hash=original.ContentHash();
        var proposal=MapAiPlan.Compile(original,Reply,false);
        check(original.ContentHash()==hash&&proposal.Candidate.Definition.Water!.Length==24,"map AI: symmetric proposal leaves baseline untouched");
        foreach(string invalid in new[]{"{}","null","{\"operations\":null}","{\"operations\":[null]}","{\"operations\":[],\"code\":\"run\"}","{\"operations\":[{\"tool\":\"water\",\"x\":95,\"y\":0,\"width\":2}]}","{\"operations\":[{\"tool\":\"height\",\"x\":1,\"y\":1,\"level\":4}]}","{\"operations\":[{\"tool\":\"spawn\",\"x\":1,\"y\":1,\"slot\":9}]}","{\"operations\":[{\"tool\":\"shell\",\"x\":1,\"y\":1}]}"})
        {bool rejected=false;try{MapAiPlan.Compile(original,invalid,false);}catch(Exception e)when(e is InvalidDataException or IOException or JsonException or ArgumentException){rejected=true;}check(rejected,"map AI: rejects invalid proposal "+invalid);}
        var fresh=MapAiPlan.Compile(proposal.Candidate,"{\"operations\":[]}",true);
        check(fresh.Candidate.Id==original.Id&&fresh.Candidate.Definition.Water!.Length==0&&Array.Exists(fresh.Issues,i=>i.Error),"map AI: new layout clears terrain and missing ore blocks playability");
        var session=new MapEditorSession(original);using var coordinator=new MapAiCoordinator();var fake=new FakeClient();
        coordinator.Start(session,"Create twin lakes",false,fake);fake.Completion.SetResult(Reply);
        check(coordinator.Poll(session)&&session.Document.ContentHash()==hash,"map AI: preview does not apply");
        check(coordinator.Apply(session),"map AI: valid proposal applies");session.Undo();check(session.Document.ContentHash()==hash,"map AI: one undo restores entire proposal");
        fake=new();coordinator.Start(session,"Lakes",false,fake);session.UpdateProperties("Changed","",session.Document.Definition.Style);session.Undo();fake.Completion.SetResult(Reply);
        bool stale=false;try{coordinator.Poll(session);}catch(InvalidOperationException){stale=true;}check(stale,"map AI: edit and undo still invalidate pending reply");
        fake=new();coordinator.Start(session,"Lakes",false,fake);coordinator.Cancel();fake.Completion.SetResult(Reply);check(fake.Token.IsCancellationRequested&&!coordinator.Poll(session),"map AI: late cancelled reply discarded");
        fake=new();coordinator.Start(session,"Lakes",false,fake);fake.Completion.SetResult(Reply);coordinator.Poll(session);session.UpdateProperties("Other","",session.Document.Definition.Style);check(!coordinator.Apply(session),"map AI: stale preview cannot overwrite changes");
        foreach(var provider in Enum.GetValues<MapAiProvider>())foreach(bool jsonMode in new[]{false,true})
        {
            bool native=provider==MapAiProvider.Ollama;var settings=new MapAiSettings(provider,native?"http://localhost:11434/api/chat":"https://example.test/v1/chat/completions","test-model",jsonMode);
            var client=new MapAiClient(settings,"test-secret",()=>new Handler(async(request,token)=>
            {
                check(request.Headers.Authorization?.Parameter=="test-secret","map AI: bearer credential in header");
                if(request.Method==HttpMethod.Get){check(request.RequestUri!.AbsolutePath==(native?"/api/tags":"/v1/models"),"map AI: provider model-list path");return new(HttpStatusCode.OK){Content=new StringContent(native?"{\"models\":[{\"name\":\"local\"}]}":"{\"data\":[{\"id\":\"remote\"}]}")};}
                check(request.RequestUri!.AbsolutePath==(native?"/api/chat":"/v1/chat/completions"),"map AI: provider completion path");
                using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));check(body.RootElement.TryGetProperty(native?"format":"response_format",out _)==jsonMode,"map AI: optional JSON mode");
                check(!body.RootElement.GetProperty("stream").GetBoolean()&&body.RootElement.GetProperty("messages").GetArrayLength()==2,"map AI: nonstreaming messages");
                return new(HttpStatusCode.OK){Content=new StringContent(native?JsonSerializer.Serialize(new{message=new{content=Reply}}):JsonSerializer.Serialize(new{choices=new[]{new{message=new{content=Reply},finish_reason="stop"}}}))};
            }));
            check((await client.Models(default)).Length==1,"map AI: reads models");check(await client.Complete(new("JSON","map"),default)==Reply,"map AI: reads completion");
        }
        foreach(var entry in new[]{(HttpStatusCode.Unauthorized,"secret body"),(HttpStatusCode.OK,"{\"choices\":[]}"),(HttpStatusCode.OK,new string('x',1_048_577))})
        {var client=new MapAiClient(new(MapAiProvider.OpenAiCompatible,"https://example.test/v1","model"),"secret",()=>new Handler((_,_)=>Task.FromResult(new HttpResponseMessage(entry.Item1){Content=new StringContent(entry.Item2)})));bool safe=false;try{await client.Complete(new("JSON","map"),default);}catch(Exception e)when(e is InvalidDataException or IOException or InvalidOperationException){safe=!e.Message.Contains("secret");}check(safe,"map AI: invalid service response rejected without response body");}
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");try{MapAiClient.SaveSettings(path,MapAiSettings.Default);check(MapAiClient.LoadSettings(path)==MapAiSettings.Default&&!File.ReadAllText(path).Contains("secret"),"map AI: nonsecret settings roundtrip");}finally{File.Delete(path);}
    }
}
