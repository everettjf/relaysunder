// AgentHttpServer.cs — 把外部 HTTP 请求排队交给游戏线程，并返回观察与动作回执。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：AgentHttpServer、Accept、Handle、Reply。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;

/// <summary>把外部 HTTP 请求排队交给游戏线程，并返回观察与动作回执。</summary>
public sealed class AgentHttpServer : IDisposable
{
    public string Token { get; }=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public string Address { get; }
    private readonly HttpListener listener=new();
    private readonly CancellationTokenSource stop=new();
    private readonly ConcurrentQueue<(string Method,string Path,string Body,long At,TaskCompletionSource<(int,string)> Reply)> requests=new();
    private int pending;
    private bool disposed;
    public AgentHttpServer(int port=18771)
    {
        if(port is <1024 or >65535)throw new ArgumentException("Invalid agent API port");
        Address=$"http://127.0.0.1:{port}";listener.Prefixes.Add(Address+"/");listener.Start();_ = Accept();
    }
    private async Task Accept()
    {
        while(!stop.IsCancellationRequested)
        {
            try{var context=await listener.GetContextAsync();_ = Handle(context);}
            catch(Exception) when(stop.IsCancellationRequested){break;}
        }
    }
    private async Task Handle(HttpListenerContext context)
    {
        bool counted=false;
        try
        {
            var request=context.Request;
            string supplied=request.Headers["Authorization"]??"";
            if(!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(supplied),Encoding.UTF8.GetBytes("Bearer "+Token)))
            {await Reply(context,401,"{\"error\":\"Unauthorized\"}");return;}
            if(request.Headers["Origin"]!=null||request.ContentLength64>65536)
            {await Reply(context,400,"{\"error\":\"Invalid request\"}");return;}
            counted=true;if(Interlocked.Increment(ref pending)>16){await Reply(context,429,"{\"error\":\"Busy\"}");return;}
            string body="";
            if(request.HttpMethod=="POST")
            {
                if(request.ContentLength64<0){await Reply(context,411,"{}");return;}
                using var reader=new System.IO.StreamReader(request.InputStream,Encoding.UTF8);
                body=await reader.ReadToEndAsync(stop.Token).WaitAsync(TimeSpan.FromSeconds(5));
            }
            var completion=new TaskCompletionSource<(int,string)>(TaskCreationOptions.RunContinuationsAsynchronously);
            requests.Enqueue((request.HttpMethod,request.Url!.AbsolutePath,body,System.Diagnostics.Stopwatch.GetTimestamp(),completion));
            var result=await completion.Task.WaitAsync(TimeSpan.FromSeconds(10),stop.Token);
            await Reply(context,result.Item1,result.Item2);
        }
        catch(Exception) when(!disposed){try{await Reply(context,503,"{\"error\":\"Game unavailable\"}");}catch{}}
        catch(Exception) when(disposed){}
        finally{if(counted)Interlocked.Decrement(ref pending);context.Response.Close();}
    }
    private static async Task Reply(HttpListenerContext context,int status,string body)
    {
        var bytes=Encoding.UTF8.GetBytes(body);context.Response.StatusCode=status;context.Response.ContentType="application/json";
        context.Response.ContentLength64=bytes.Length;await context.Response.OutputStream.WriteAsync(bytes);
    }
    // Dispatch on the Godot thread even while paused; paused actions are rejected explicitly.
    public void Pump(AgentSession session,object status,bool paused)
    {
        for(int i=0;i<16&&requests.TryDequeue(out var request);i++)
        {
            try
            {
                if(System.Diagnostics.Stopwatch.GetElapsedTime(request.At).TotalSeconds>8){request.Reply.TrySetResult((408,"{\"error\":\"Request expired\"}"));continue;}
                object response;int code=200;
                switch((request.Method,request.Path))
                {
                    case ("GET","/v1/observation"):response=session.Observe();break;
                    case ("GET","/v1/candidates"):response=session.Decide();break;
                    case ("GET","/v1/events"):response=session.Events.ToArray();break;
                    case ("GET","/v1/status"):response=status;break;
                    case ("POST","/v1/actions"):
                        if(paused){code=409;response=new{error="Game is paused"};}
                        else response=session.Submit(JsonSerializer.Deserialize<AgentSubmission>(request.Body,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new ArgumentException());break;
                    default:code=404;response=new{error="Unknown endpoint"};break;
                }
                request.Reply.TrySetResult((code,JsonSerializer.Serialize(response)));
            }
            catch(Exception e) when(e is ArgumentException or JsonException or InvalidOperationException)
            {request.Reply.TrySetResult((400,"{\"error\":\"Invalid action request\"}"));}
        }
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;stop.Cancel();listener.Close();
        while(requests.TryDequeue(out var request))request.Reply.TrySetCanceled();
    }
}
