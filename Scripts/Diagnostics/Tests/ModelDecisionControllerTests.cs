// ModelDecisionControllerTests.cs — 回归验证：管理一代异步模型请求的版本、取消与结果领取。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;

/// <summary>回归验证：管理一代异步模型请求的版本、取消与结果领取。</summary>
public static class ModelDecisionControllerTests
{
    /// <summary>回归验证：管理一代异步模型请求的版本、取消与结果领取；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var world=new Simulation();
        var unit=world.Base(0);
        using var controller=new ModelDecisionController();
        using var session=new CancellationTokenSource();
        CancellationToken issued=default;
        var oldRequest=new TaskCompletionSource<BrainResult>();
        controller.Start(new[]{unit},session.Token,token=>{issued=token;return oldRequest.Task;});
        check(!controller.TryTakeCompleted(out _),"model controller leaves incomplete requests pending");
        check(controller.TryAuthorize(unit.Id,unit.Revision,out int owner)&&owner==unit.Team,
            "model generation retains requested owner and revision");
        check(!controller.TryAuthorize(world.Base(1).Id,world.Base(1).Revision,out _)&&
            !controller.TryAuthorize(unit.Id,unit.Revision+1,out _),"model generation rejects unrequested units and revisions");
        unit.Revision++;
        controller.CancelObsolete(world);
        check(controller.Obsolete&&issued.IsCancellationRequested,"model controller cancels obsolete unit revisions");
        var current=new BrainResult(new(),.1,"");
        controller.Start(new[]{unit},session.Token,_=>Task.FromResult(current));
        oldRequest.SetResult(new(new(),0,"stale failure"));
        check(controller.TryTakeCompleted(out var result)&&ReferenceEquals(current,result)&&!controller.Obsolete,
            "late completion cannot replace a newer model request generation");
        check(!controller.TryTakeCompleted(out _),"model controller consumes each completion once");
        controller.Start(new[]{unit},session.Token,_=>throw new InvalidOperationException("private transport details"));
        check(controller.TryTakeCompleted(out var failure)&&failure.Error.Contains("InvalidOperationException")&&
            !failure.Error.Contains("private transport details"),"model controller contains synchronous transport failures");
        var completing=new TaskCompletionSource<BrainResult>();
        controller.Start(new[]{unit},session.Token,_=>completing.Task);
        completing.SetResult(current);
        check(controller.Pending?.IsCompleted==true&&controller.TryTakeCompleted(out _),
            "model completion is visible immediately without an async wrapper delay");
        controller.Start(new[]{unit},session.Token,_=>Task.FromException<BrainResult>(new InvalidOperationException("private fault")));
        check(controller.TryTakeCompleted(out var fault)&&fault.Error.Contains("InvalidOperationException"),
            "faulted asynchronous transports are consumed as failures");
        controller.Start(new[]{unit},session.Token,_=>Task.FromCanceled<BrainResult>(new CancellationToken(true)));
        check(controller.TryTakeCompleted(out var cancelled)&&cancelled.Error=="Request cancelled",
            "cancelled transports do not escape into the game loop");
        var blocked=new TaskCompletionSource<BrainResult>();
        controller.Start(new[]{unit},session.Token,token=>{issued=token;return blocked.Task;});
        controller.Reset();
        check(issued.IsCancellationRequested&&controller.Pending==null,"model reset cancels and detaches pending work");
        check(!controller.TryAuthorize(unit.Id,unit.Revision,out _),"model reset removes prior authorization");
        blocked.SetResult(current);
    }
}
