// MapAiClient.cs — 地图创作专用 Ollama / OpenAI-compatible 传输与无密钥设置。
// 学习顺序：Application/MapEditing/MapAiCoordinator.cs → Core/Models/ModelEndpointPolicy.cs → 本文件。
// 使用方式：只处理请求字符串；不访问 Godot 控件或实时地图。密钥仅驻留内存，不记录响应正文或跟随重定向。
using System;
using System.IO;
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

public enum MapAiProvider { Ollama, OpenAiCompatible }
public sealed record MapAiSettings(MapAiProvider Provider, string BaseUrl, string Model, bool JsonMode=true, int TimeoutSeconds=180)
{
    public static MapAiSettings Default => new(MapAiProvider.Ollama,"http://127.0.0.1:11434","");
}

/// <summary>每次请求拥有独立 HTTP 客户端；不保存或自动加载任何战斗模型凭据。</summary>
public sealed class MapAiClient : IMapAiClient
{
    private readonly MapAiSettings settings;
    private readonly string key;
    private readonly Func<HttpMessageHandler>? handlerFactory;
    private const int MaximumResponseBytes=1_048_576;

    public MapAiClient(MapAiSettings settings, string apiKey, Func<HttpMessageHandler>? handlerFactory=null)
    {
        Validate(settings,false);
        if(apiKey.Length>8192||apiKey.Contains('\r')||apiKey.Contains('\n'))throw new ArgumentException(GameText.T("Invalid API key."));
        this.settings=settings;key=apiKey.Trim();this.handlerFactory=handlerFactory;
    }
    public static string BaseUrl(MapAiSettings settings)
    {
        if(!Enum.IsDefined(settings.Provider))throw new ArgumentException(GameText.T("Unknown AI provider."));
        string value=settings.BaseUrl.Trim().TrimEnd('/');
        string suffix=settings.Provider==MapAiProvider.Ollama?"/api/chat":"/chat/completions";
        if(value.EndsWith(suffix,StringComparison.Ordinal))value=value[..^suffix.Length];
        if(settings.Provider==MapAiProvider.Ollama&&value.EndsWith("/api",StringComparison.Ordinal))value=value[..^4];
        // Reuse the existing HTTPS / loopback HTTP and no embedded credentials policy.
        ModelEndpointPolicy.CompletionUri(value);
        return new Uri(value).AbsoluteUri.TrimEnd('/');
    }
    private static void Validate(MapAiSettings value, bool needsModel)
    {
        if(value.BaseUrl==null||value.BaseUrl.Length>2000||value.Model==null||value.Model.Length>200||value.TimeoutSeconds is <10 or >600||needsModel&&string.IsNullOrWhiteSpace(value.Model))
            throw new ArgumentException(GameText.T("Enter a service URL, model name and timeout between 10 and 600 seconds."));
        _=BaseUrl(value);
    }
    private async Task<JsonDocument> Send(HttpMethod method, string suffix, JsonObject? body, CancellationToken token)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));
        using var client=new HttpClient(handlerFactory?.Invoke()??new HttpClientHandler{AllowAutoRedirect=false}){Timeout=Timeout.InfiniteTimeSpan};
        using var request=new HttpRequestMessage(method,BaseUrl(settings)+suffix);
        if(key.Length>0)request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        if(body!=null)request.Content=new StringContent(body.ToJsonString(),Encoding.UTF8,"application/json");
        try
        {
            using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false);
            if(!response.IsSuccessStatusCode)throw new InvalidOperationException(GameText.F("AI service returned HTTP {0}.",(int)response.StatusCode));
            if(response.Content.Headers.ContentLength>MaximumResponseBytes)throw new InvalidDataException(GameText.T("AI response is too large."));
            using var stream=await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            using var buffer=new MemoryStream();var block=new byte[8192];int count;
            while((count=await stream.ReadAsync(block,timeout.Token).ConfigureAwait(false))>0)
            {
                if(buffer.Length+count>MaximumResponseBytes)throw new InvalidDataException(GameText.T("AI response is too large."));
                buffer.Write(block,0,count);
            }
            return JsonDocument.Parse(buffer.ToArray());
        }
        catch(OperationCanceledException)when(!token.IsCancellationRequested){throw new TimeoutException(GameText.T("AI request timed out. Increase the timeout for a local model."));}
        catch(HttpRequestException){throw new InvalidOperationException(GameText.T("Cannot reach the AI service. Check its address and connection."));}
    }
    public async Task<string[]> Models(CancellationToken cancellation)
    {
        using var json=await Send(HttpMethod.Get,settings.Provider==MapAiProvider.Ollama?"/api/tags":"/models",null,cancellation).ConfigureAwait(false);
        string collection=settings.Provider==MapAiProvider.Ollama?"models":"data",property=settings.Provider==MapAiProvider.Ollama?"name":"id";
        if(json.RootElement.ValueKind!=JsonValueKind.Object||!json.RootElement.TryGetProperty(collection,out var list)||list.ValueKind!=JsonValueKind.Array)throw new InvalidDataException(GameText.T("The service returned an invalid model list."));
        var result=list.EnumerateArray().Select(m=>m.ValueKind==JsonValueKind.Object&&m.TryGetProperty(property,out var id)&&id.ValueKind==JsonValueKind.String?id.GetString():null)
            .Where(s=>!string.IsNullOrWhiteSpace(s)&&s.Length<=200).Select(s=>s!).Distinct().Order().Take(500).ToArray();
        return result;
    }
    public async Task<string> Complete(MapAiPrompt prompt, CancellationToken cancellation)
    {
        Validate(settings,true);
        var body=new JsonObject
        {
            ["model"]=settings.Model.Trim(),["stream"]=false,
            ["messages"]=new JsonArray(new JsonObject{["role"]="system",["content"]=prompt.System},new JsonObject{["role"]="user",["content"]=prompt.User})
        };
        bool ollama=settings.Provider==MapAiProvider.Ollama;
        if(settings.JsonMode)
        {
            if(ollama)body["format"]="json";
            else body["response_format"]=new JsonObject{["type"]="json_object"};
        }
        if(ollama)body["options"]=new JsonObject{["num_predict"]=8192,["num_ctx"]=32768};
        using var json=await Send(HttpMethod.Post,ollama?"/api/chat":"/chat/completions",body,cancellation).ConfigureAwait(false);
        try
        {
            var root=json.RootElement;
            if(ollama&&root.TryGetProperty("done_reason",out var reason)&&reason.GetString()=="length"||
                !ollama&&root.GetProperty("choices")[0].TryGetProperty("finish_reason",out var finish)&&finish.GetString()=="length")
                throw new InvalidDataException(GameText.T("AI output was truncated. Request a smaller change."));
            var message=ollama?root.GetProperty("message"):root.GetProperty("choices")[0].GetProperty("message");
            if(message.TryGetProperty("refusal",out var refusal)&&refusal.ValueKind==JsonValueKind.String&&!string.IsNullOrEmpty(refusal.GetString()))
                throw new InvalidDataException(GameText.T("The model declined this request."));
            string content=message.GetProperty("content").GetString()??"";
            if(content.Length>MapAiPlan.MaximumReplyChars||string.IsNullOrWhiteSpace(content))throw new InvalidDataException(GameText.T("AI reply is empty or too large."));
            return content;
        }
        catch(Exception e)when(e is KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {throw new InvalidDataException(GameText.T("The service did not return a text completion."));}
    }
    /// <summary>磁盘设置明确只含非机密连接选项；不写密钥、提示词、地图或模型回复。</summary>
    public static void SaveSettings(string path, MapAiSettings settings)
    {
        Validate(settings,false);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary=path+".tmp";
        try{File.WriteAllText(temporary,JsonSerializer.Serialize(settings));File.Move(temporary,path,true);}
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
    public static MapAiSettings LoadSettings(string path)
    {
        if(!File.Exists(path))return MapAiSettings.Default;
        if(new FileInfo(path).Length>8192)throw new InvalidDataException(GameText.T("Invalid AI settings file."));
        var settings=JsonSerializer.Deserialize<MapAiSettings>(File.ReadAllText(path))??throw new InvalidDataException(GameText.T("Invalid AI settings file."));
        Validate(settings,false);return settings;
    }
}
