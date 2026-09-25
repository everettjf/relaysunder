// ParticipantModelRuntime.cs — 为多个参与者安排模型请求、预算、取消与主线程结果应用。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：ParticipantModelRuntime、Disable、Cancel、Tick。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
/// <summary>单席位模型调度的运行状态，包括请求生命周期与预算记录。</summary>
public sealed class ParticipantModelState
{
    public int Owner { get; init; }

    public int Requests, Failures, Rejected, Applied, Tokens;
    public bool Disabled, UsageKnown = true;
    public string Status = "Rules", LastError = "", LastRejection = "";
    public double LastLatency;
    internal double RetryAt, StartedAt;
    internal float NextTactics, NextStrategy;
    internal readonly Queue<double> Calls = new();
    internal Task<(BrainResult? Tactics, ModelReply? Strategy)>? Pending;
    internal CancellationTokenSource? Cancellation;
    internal Dictionary<int, int> Revisions = new();
    internal int RequestTick;
    internal ModelRole Role;
}

// All Tick/application calls belong to the game thread. Only immutable requests
// enter providers; network continuations never read or mutate Simulation.
public sealed class ParticipantModelRuntime : IDisposable
{
    private readonly Simulation sim;
    private readonly IBattleCommands commands;
    private readonly Dictionary<string, IParticipantModel> providers;
    private readonly Dictionary<string, Queue<double>> serviceCalls = new();
    private readonly TacticsRequestOptions tacticsOptions;
    private readonly ParticipantModelState[] states;
    private readonly Func<double> now;
    private readonly int concurrency;
    private int cursor;
    private bool disposed;
    public IReadOnlyList<ParticipantModelState> States => Array.AsReadOnly(states);

    public ParticipantModelRuntime(Simulation sim, IEnumerable<IParticipantModel> providers, int concurrency = 2, Func<double>? clock = null, TacticsRequestOptions? tacticsOptions = null)
    {
        if (sim.Participants == null)
            throw new ArgumentException("Participant configuration required.");
        this.sim = sim;
        commands = new BattleCommands(sim);
        this.providers = providers.ToDictionary(p => p.Profile.Id);
        this.concurrency = Math.Clamp(concurrency, 1, 6);
        now = clock ?? (() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
        states = sim.Participants.Players.Select(p => new ParticipantModelState { Owner = p.Id }).ToArray();
        foreach (var state in states)
            if (sim.ModelUsage.TryGetValue(state.Owner, out var usage))
            {
                state.Requests = usage.Requests;
                state.Tokens = usage.Tokens;
                state.Failures = usage.Failures;
                state.UsageKnown = usage.UsageKnown;
                state.Disabled = usage.Disabled;
            }

        this.tacticsOptions = tacticsOptions ?? new TacticsRequestOptions();
    }

    public void Disable(int owner)
    {
        if (owner < 0 || owner >= states.Length)
            return;
        var state = states[owner];
        state.Disabled = true;
        state.Status = "Rules";
        Cancel(state);
        CaptureUsage();
    }

    private void Cancel(ParticipantModelState state)
    {
        state.Cancellation?.Cancel();
        state.Cancellation?.Dispose();
        state.Cancellation = null;
        if (state.Pending != null)
            _ = state.Pending.ContinueWith(t =>
            {
                _ = t.Exception;
            }, TaskContinuationOptions.OnlyOnFaulted);
        state.Pending = null;
    }

    /// <summary>由游戏线程推进调度和结果应用；服务端只接收已捕获的请求，不能访问实时世界。</summary>
    public void Tick()
    {
        if (disposed)
            return;
        double time = now();
        foreach (var state in states)
        {
            if (sim.Finished || !sim.Lifecycle!.IsActive(state.Owner))
            {
                Cancel(state);
                state.Status = "Eliminated";
                continue;
            }

            if (state.Pending == null)
                continue;
            var config = sim.Participants!.Players[state.Owner].Model;
            var provider = providers[config.ProfileId];
            bool stale = sim.TickIndex - state.RequestTick > (state.Role == ModelRole.Strategy ? 45 : 20) * 30 || state.Role == ModelRole.Tactics && state.Revisions.All(p => sim.Get(p.Key)is not { } u || u.Team != state.Owner || u.Revision != p.Value || sim.Time < u.LockUntil);
            if (stale || time - state.StartedAt >= provider.Profile.TimeoutSeconds)
            {
                Cancel(state);
                state.Status = "Rules";
                if (!stale)
                {
                    state.Failures++;
                    state.LastError = "Timeout";
                    state.RetryAt = time + 5;
                }

                continue;
            }

            if (!state.Pending.IsCompleted)
                continue;
            var reply = state.Pending.GetAwaiter().GetResult();
            state.Pending = null;
            state.Cancellation?.Dispose();
            state.Cancellation = null;
            state.LastLatency = time - state.StartedAt;
            string error = reply.Tactics?.Error ?? reply.Strategy?.Error ?? "Empty response";
            long tokens = reply.Tactics is { } tactical ? (long)tactical.PromptTokens + tactical.OutputTokens : reply.Strategy is { } strategy ? (long)strategy.InputTokens + strategy.OutputTokens : 0;
            state.Tokens = (int)Math.Min(int.MaxValue, (long)state.Tokens + Math.Max(0, tokens));
            state.UsageKnown &= reply.Strategy?.UsageKnown ?? tokens > 0;
            if (error != "")
            {
                state.Failures++;
                state.LastError = error;
                state.RetryAt = time + Math.Min(30, 5 * state.Failures);
                state.Status = "Rules";
                continue;
            }

            state.LastError = "";
            if (reply.Tactics is { } orders)
                foreach (var d in orders.Decisions)
                {
                    // Decoder membership is checked again here for custom/injected providers.
                    string rejection = "Request context changed";
                    if (state.Revisions.TryGetValue(d.Id, out int revision) && revision == d.Revision && sim.Get(d.Id)is { } unit && unit.Team == state.Owner && BattleCommands.TryDecodeAction(d.Action, out var action) && commands.Execute(new ModelUnitOrder(state.Owner, d.Id, d.Revision, action, d.Target, d.Reason), out rejection))
                        state.Applied++;
                    else
                    {
                        state.Rejected++;
                        state.LastRejection = rejection;
                    }
                }
            else if (reply.Strategy is { } plan)
            {
                try
                {
                    using var doc = JsonDocument.Parse(plan.Content);
                    var r = doc.RootElement;
                    if (r.EnumerateObject().Count() != 3 || !commands.Execute(new StrategyCommand(state.Owner, r.GetProperty("enemy").GetInt32(), r.GetProperty("production").GetString()!, r.GetProperty("expand").GetBoolean()), out _))
                    {
                        state.Rejected++;
                        state.LastRejection = "Strategic action no longer legal";
                    }
                    else
                        state.Applied++;
                }
                catch (Exception e)when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
                {
                    state.Rejected++;
                    state.LastRejection = "Invalid strategic reply";
                }
            }

            state.Status = "Hybrid";
        }

        CaptureUsage();
        if (sim.Finished)
            return;
        for (int scanned = 0; scanned < states.Length && states.Count(s => s.Pending != null) < concurrency; scanned++)
        {
            var state = states[cursor];
            cursor = (cursor + 1) % states.Length;
            var config = sim.Participants!.Players[state.Owner].Model;
            if (state.Disabled || config.Roles == ModelRole.None || !sim.Lifecycle!.IsActive(state.Owner) || state.Pending != null || time < state.RetryAt)
                continue;
            if (!providers.TryGetValue(config.ProfileId, out var provider))
            {
                state.Status = "Missing profile / rules";
                continue;
            }

            if (state.Requests >= config.RequestsPerMatch || state.Tokens >= config.TokensPerMatch)
            {
                state.Status = "Budget reached / rules";
                continue;
            }

            var key = provider.Profile.RequestUri().AbsoluteUri;
            if (!serviceCalls.TryGetValue(key, out var calls))
                serviceCalls[key] = calls = new();
            while (calls.TryPeek(out double at) && time - at >= 60)
                calls.Dequeue();
            while (state.Calls.TryPeek(out double calledAt) && time - calledAt >= 60)
                state.Calls.Dequeue();
            if (calls.Count >= provider.Profile.RequestsPerMinute || state.Calls.Count >= config.RequestsPerMinute)
                continue;
            bool strategyDue = config.Roles.HasFlag(ModelRole.Strategy) && sim.Time >= state.NextStrategy;
            bool tacticsDue = config.Roles.HasFlag(ModelRole.Tactics) && sim.Time >= state.NextTactics;
            if (!strategyDue && !tacticsDue)
                continue;
            var eligible = sim.Units.Where(u => u.Team == state.Owner && sim.AiReviewReason(u) != "").OrderByDescending(u => AiScheduling.Priority(u, sim.Time)).ThenBy(u => u.Id).ToArray();
            var batch = eligible.Length == 0 ? Array.Empty<Unit>() : eligible.Where(u => u.Airborne == eligible[0].Airborne && u.Seaborne == eligible[0].Seaborne).Take(4).ToArray();
            if (!strategyDue && batch.Length == 0)
            {
                state.NextTactics = sim.Time + 1;
                continue;
            }

            state.Role = strategyDue ? ModelRole.Strategy : ModelRole.Tactics;
            state.Cancellation = new();
            state.StartedAt = time;
            state.RequestTick = sim.TickIndex;
            state.Revisions = batch.ToDictionary(u => u.Id, u => u.Revision);
            state.Requests++;
            state.Calls.Enqueue(time);
            calls.Enqueue(time);
            state.Status = "Waiting / rules active";
            if (strategyDue)
            {
                state.NextStrategy = sim.Time + config.StrategyInterval;
                state.Pending = RunStrategy(provider, StrategyRequestBuilder.Create(sim, state.Owner), state.Cancellation.Token);
            }
            else
            {
                state.NextTactics = sim.Time + config.TacticsInterval;
                foreach (var unit in batch)
                    sim.BeginAiRequest(unit);
                state.Pending = RunTactics(provider, sim, batch, state.Cancellation.Token);
            }
        }

        CaptureUsage();
    }

    private void CaptureUsage()
    {
        foreach (var state in states)
        {
            var usage = new ParticipantModelUsage(state.Owner, state.Requests, state.Tokens, state.Failures, state.UsageKnown, state.Disabled);
            commands.Execute(new ModelUsageCommand(usage), out _);
        }
    }

    private static async Task<(BrainResult? , ModelReply? )> RunStrategy(IParticipantModel provider, ModelRequest request, CancellationToken token)
    {
        try
        {
            return (null, await provider.Complete(request, token));
        }
        catch (Exception)
        {
            return (null, new("", "Provider failed"));
        }
    }

    private async Task<(BrainResult? , ModelReply? )> RunTactics(IParticipantModel provider, Simulation sim, Unit[] batch, CancellationToken token)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            // Create captures all facts synchronously before the first network await.
            var prepared = TacticsRequestBuilder.Create(sim, batch, true, tacticsOptions with { IncludeReason = false, KeyedOutput = !batch[0].Seaborne, PackedAir = batch[0].Airborne, PackedGround = !batch[0].Airborne && !batch[0].Seaborne });
            var reply = await provider.Complete(prepared.Request, token);
            return (new(reply.Error == "" ? prepared.Decode(reply.Content) : new(), watch.Elapsed.TotalSeconds, reply.Error, reply.InputTokens, reply.OutputTokens), null);
        }
        catch (Exception)
        {
            return (new(new(), watch.Elapsed.TotalSeconds, "Provider failed"), null);
        }
    }

    /// <summary>结束运行器持有的请求与资源；会话切换时应停止旧运行器。</summary>
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        foreach (var state in states)
            Cancel(state);
    // Providers are owned by the profile/connection manager and may be shared.
    }
}
