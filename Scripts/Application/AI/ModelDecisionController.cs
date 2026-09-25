// ModelDecisionController.cs — 管理一代异步模型请求的版本、取消与结果领取。
// 学习顺序：Scripts/Application/AI/TacticsRequestOptions.cs → TacticsRequestBuilder.cs → ParticipantModelRuntime.cs。
// 使用方式：在游戏线程捕获和应用状态；只把请求数据交给异步传输，结果须再次校验版本与所属方。
// 阅读入口：Start、ObserveDiscarded、CancelObsolete、TryTakeCompleted。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;
// Owns one request generation. Simulation checks and consumption happen on the calling game thread;
// continuations only observe transport completion, never read or mutate the world.
internal sealed class ModelDecisionController : IDisposable
{
    public Task<BrainResult>? Pending { get; private set; }
    public bool Obsolete { get; private set; }

    private CancellationTokenSource? cancellation;
    private Dictionary<int, int> revisions = new();
    private Dictionary<int, int> owners = new();
    /// <summary>只授权本代请求记录的单位版本与所属方；结果应用时仍须经过命令层的当前世界校验。</summary>
    public bool TryAuthorize(int id, int revision, out int owner)
    {
        owner = -1;
        return revisions.TryGetValue(id, out int expected) && expected == revision && owners.TryGetValue(id, out owner);
    }

    /// <summary>记录请求单位版本并链接会话取消令牌；同步传输异常也转成可领取的失败结果。</summary>
    public void Start(Simulation world, IEnumerable<Unit> units, CancellationToken session, Func<CancellationToken, Task<BrainResult>> request)
    {
        var batch = units.ToArray();
        foreach (var unit in batch)
            world.BeginAiRequest(unit);
        Start(batch, session, request);
    }

    /// <summary>记录请求单位版本并链接会话取消令牌；同步传输异常也转成可领取的失败结果。</summary>
    public void Start(IEnumerable<Unit> units, CancellationToken session, Func<CancellationToken, Task<BrainResult>> request)
    {
        Reset();
        var batch = units.ToArray();
        revisions = batch.ToDictionary(u => u.Id, u => u.Revision);
        owners = batch.ToDictionary(u => u.Id, u => u.Team);
        cancellation = CancellationTokenSource.CreateLinkedTokenSource(session);
        try
        {
            Pending = request(cancellation.Token);
        }
        catch (Exception error)
        {
            Pending = Task.FromResult(Failure(error));
        }
    }

    private static async Task ObserveDiscarded(Task<BrainResult> request)
    {
        // A detached generation can still fail after cancellation; observe its exception without
        // publishing its result. Keep the active Task itself so completion is visible immediately.
        try
        {
            await request.ConfigureAwait(false);
        }
        catch (Exception)
        {
        }
    }

    private static BrainResult Failure(Exception error) => new(new(), 0, error is OperationCanceledException ? "Request cancelled" : $"{error.GetType().Name} (model request failed; local rules remain active)");
    public void CancelObsolete(Simulation world)
    {
        if (Pending is { IsCompleted: false } && !Obsolete && AiRequestValidity.AllObsolete(world, revisions))
        {
            Obsolete = true;
            cancellation?.Cancel();
        }
    }

    /// <summary>在游戏线程领取一次已完成结果并释放取消源；未完成时立即返回 false。</summary>
    public bool TryTakeCompleted(out BrainResult response)
    {
        response = null!;
        if (Pending?.IsCompleted != true)
            return false;
        try
        {
            response = Pending.GetAwaiter().GetResult();
        }
        catch (Exception error)
        {
            response = Failure(error);
        }

        Pending = null;
        cancellation?.Dispose();
        cancellation = null;
        return true;
    }

    /// <summary>取消并分离旧请求，观察其后续异常但不再发布结果；换局时必须调用。</summary>
    public void Reset()
    {
        if (Pending != null)
            _ = ObserveDiscarded(Pending);
        cancellation?.Cancel();
        cancellation?.Dispose();
        cancellation = null;
        revisions.Clear();
        owners.Clear();
        Obsolete = false;
        Pending = null;
    }

    public void Dispose() => Reset();
}
