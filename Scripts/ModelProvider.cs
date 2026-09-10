using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
namespace SignalFront;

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
    public static Uri CompletionUri(string baseUrl)
    {
        if(!Uri.TryCreate(baseUrl.Trim(),UriKind.Absolute,out var uri)||
            (uri.Scheme!="https"&&!(uri.Scheme=="http"&&uri.IsLoopback))||
            uri.UserInfo!=""||uri.Query!=""||uri.Fragment!="")
            throw new ArgumentException("Use an HTTPS base URL, or HTTP on localhost, without credentials or query parameters.");
        return new Uri(uri.AbsoluteUri.TrimEnd('/')+"/chat/completions");
    }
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
