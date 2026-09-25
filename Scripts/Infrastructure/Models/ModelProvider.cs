// ModelProvider.cs — 组装聊天补全请求并提取供应商响应内容。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：OllamaBrain、CreateDecisionRequest、ReplyContent。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace SignalFront;

/// <summary>模型客户端的供应商协议分区，复用同一实例的请求配置。</summary>
public sealed partial class OllamaBrain
{
    public const string CompatiblePrefix="API / ";
    public string CompatibleBaseUrl { get; set; }="http://127.0.0.1:1234/v1";
    public bool CompatibleJsonMode { get; set; }=true;
    public string CompatibleApiKey { get; set; }="";
    public OllamaBrain(HttpMessageHandler? handler=null)
    {
        http=handler==null?new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}):new HttpClient(handler);
        http.Timeout=TimeSpan.FromSeconds(45);
    }
    public static Uri CompletionUri(string baseUrl)=>ModelEndpointPolicy.CompletionUri(baseUrl);
    internal HttpRequestMessage CreateDecisionRequest(string model,object ollamaBody)
    {
        bool compatible=model.StartsWith(CompatiblePrefix,StringComparison.Ordinal);
        var body=JsonNode.Parse(JsonSerializer.Serialize(ollamaBody))!.AsObject();
        var request=new HttpRequestMessage(HttpMethod.Post,compatible?CompletionUri(CompatibleBaseUrl):new Uri(Endpoint+"/api/chat"));
        if(compatible)
        {
            var messages=body["messages"]!.DeepClone();
            messages[0]!["content"]=messages[0]!["content"]!.GetValue<string>()+" Return only a JSON object matching this schema, with no markdown or explanation: "+body["format"]!.ToJsonString();
            body=new JsonObject{
                ["model"]=model[CompatiblePrefix.Length..], ["stream"]=false,
                ["messages"]=messages
            };
            if(CompatibleJsonMode)body["response_format"]=new JsonObject{["type"]="json_object"};
            // JSON mode can be disabled for servers supporting only basic chat messages.
            // replies still pass strict decoding and current-world validation before application.
            if(!string.IsNullOrWhiteSpace(CompatibleApiKey))request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",CompatibleApiKey.Trim());
        }
        request.Content=new StringContent(body.ToJsonString(),Encoding.UTF8,"application/json");
        return request;
    }
    internal static string ReplyContent(JsonElement root,bool compatible)=>compatible?
        root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()??throw new JsonException("Empty model content"):
        root.GetProperty("message").GetProperty("content").GetString()??throw new JsonException("Empty model content");
}
