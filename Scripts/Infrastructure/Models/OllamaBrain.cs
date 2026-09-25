// OllamaBrain.cs — 提供本地模型枚举和战术决策传输的兼容入口。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：Models、Decide。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using static SignalFront.BattleObservation;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
/// <summary>提供本地模型枚举和战术决策传输的兼容入口。</summary>
public sealed partial class OllamaBrain : IDisposable
{
    private readonly HttpClient http;
    public IParticipantModel? Provider { get; set; }

    public const string Endpoint = "http://127.0.0.1:11434";
    public async Task<string[]> Models(CancellationToken ct)
    {
        using var response = await http.GetAsync(Endpoint + "/api/tags", ct);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("models").EnumerateArray().Where(m => !m.GetProperty("name").GetString()!.Contains("embed", StringComparison.OrdinalIgnoreCase) && !m.GetProperty("name").GetString()!.Contains("cloud", StringComparison.OrdinalIgnoreCase)).Select(m => m.GetProperty("name").GetString()!).ToArray();
    }

    public async Task<BrainResult> Decide(string model, Simulation sim, Unit[] batch, bool tactical, CancellationToken ct, bool compact = true, bool compactWorld = true, bool includeReason = true, bool leanFacts = false, bool keyedOutput = false, bool packedAir = false, bool packedGround = false, bool sharedFacts = false)
    {
        PreparedTacticsRequest prepared;
        try
        {
            var options = TacticsRequestOptions.FromArguments(Godot.OS.GetCmdlineUserArgs())with
            {
                Compact = compact,
                CompactWorld = compactWorld,
                IncludeReason = includeReason,
                LeanFacts = leanFacts,
                KeyedOutput = keyedOutput,
                PackedAir = packedAir,
                PackedGround = packedGround,
                SharedFacts = sharedFacts
            };
            prepared = TacticsRequestBuilder.Create(sim, batch, tactical, options);
        }
        catch (ArgumentException error)
        {
            return new(new(), 0, error.Message);
        }

        var payload = prepared.Request;
        var body = new
        {
            model,
            stream = false,
            format = payload.Schema,
            keep_alive = "10m",
            options = new
            {
                temperature = 0,
                num_predict = 450,
                num_ctx = 4096
            },
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = payload.System
                },
                new
                {
                    role = "user",
                    content = payload.Observation
                }
            }
        };
        if (Godot.OS.GetCmdlineUserArgs().Contains("--dump-ai-request"))
            Godot.GD.Print("AI_REQUEST_PAYLOAD " + JsonSerializer.Serialize(body));
        var watch = Stopwatch.StartNew();
        try
        {
            if (Provider != null)
            {
                var reply = await Provider.Complete(payload, ct);
                if (reply.Error != "")
                    return new(new(), watch.Elapsed.TotalSeconds, reply.Error, reply.InputTokens, reply.OutputTokens);
                var decoded = prepared.Decode(reply.Content);
                return new(decoded, watch.Elapsed.TotalSeconds, "", reply.InputTokens, reply.OutputTokens);
            }

            using var request = CreateDecisionRequest(model, body);
            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            using var envelope = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            bool compatible = model.StartsWith(CompatiblePrefix, StringComparison.Ordinal);
            var content = ReplyContent(envelope.RootElement, compatible);
            if (Godot.OS.GetCmdlineUserArgs().Contains("--provider-live"))
                Godot.GD.Print("PROVIDER_LIVE_CONTENT " + content);
            var decisions = prepared.Decode(content);
            double Metric(string name) => envelope.RootElement.TryGetProperty(name, out var value) && value.TryGetDouble(out var number) ? number : 0;
            if (compatible)
                return new(decisions, watch.Elapsed.TotalSeconds, "");
            return new(decisions, watch.Elapsed.TotalSeconds, "", (int)Metric("prompt_eval_count"), (int)Metric("eval_count"), Metric("prompt_eval_duration") / 1e9, Metric("eval_duration") / 1e9);
        }
        catch (Exception e)when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException or ArgumentException or IndexOutOfRangeException)
        {
            return new(new(), watch.Elapsed.TotalSeconds, ct.IsCancellationRequested ? "Cancelled" : e.GetType().Name + " (model request failed; local rules remain active)");
        }
    }

    public void Dispose() => http.Dispose();
}
