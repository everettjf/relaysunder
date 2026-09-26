// MapAiCoordinator.cs — 捕获请求版本，异步传输结束后由游戏线程领取并编译地图提案。
// 学习顺序：MapAiPlan.cs → 本文件 → Presentation/MapEditor/MapEditorAi.cs。
// 使用方式：Start/Poll/Apply/Cancel 只能在游戏线程；网络任务只能持有序列化请求，不持有编辑器或模拟。
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SignalFront;

public interface IMapAiClient
{
    Task<string> Complete(MapAiPrompt prompt, CancellationToken cancellation);
}

public sealed class MapAiCoordinator : IDisposable
{
    private CancellationTokenSource? cancellation;
    private Task<string>? task;
    private MapEditorSession? source;
    private CustomMap? baseline;
    private int revision;
    private bool newLayout;
    public MapAiProposal? Proposal { get; private set; }
    public bool Busy => task!=null;

    public void Start(MapEditorSession session, string instruction, bool replaceLayout, IMapAiClient client)
    {
        Cancel();
        var snapshot=session.Export();var prompt=MapAiPlan.CreatePrompt(snapshot,instruction,replaceLayout);
        source=session;baseline=snapshot;revision=session.Revision;newLayout=replaceLayout;
        cancellation=new CancellationTokenSource();
        try{task=client.Complete(prompt,cancellation.Token);}
        catch{Cancel();throw;}
    }
    /// <summary>返回 true 表示本帧领到完整提案；异常交给界面显示，不接触当前草稿。</summary>
    public bool Poll(MapEditorSession current)
    {
        if(task==null||!task.IsCompleted)return false;
        var completed=task;task=null;cancellation?.Dispose();cancellation=null;
        string content=completed.GetAwaiter().GetResult();
        if(!ReferenceEquals(source,current)||revision!=current.Revision)
            throw new InvalidOperationException(GameText.T("The map changed while AI was working. Generate a new proposal."));
        Proposal=MapAiPlan.Compile(baseline!,content,newLayout);return true;
    }
    public bool Apply(MapEditorSession current)
    {
        if(Proposal==null||!ReferenceEquals(source,current)||revision!=current.Revision)return false;
        if(Array.Exists(Proposal.Issues,i=>i.Error))return false;
        bool applied=current.ApplyProposal(Proposal.Candidate,revision);
        if(applied)Cancel();return applied;
    }
    public void Cancel()
    {
        cancellation?.Cancel();cancellation?.Dispose();cancellation=null;
        // Observe a cancelled/late request's exception even when the transport ignored cancellation.
        if(task!=null)_=task.ContinueWith(t=>{_ = t.Exception;},TaskContinuationOptions.OnlyOnFaulted|TaskContinuationOptions.ExecuteSynchronously);
        task=null;source=null;baseline=null;Proposal=null;
    }
    public void Dispose()=>Cancel();
}
