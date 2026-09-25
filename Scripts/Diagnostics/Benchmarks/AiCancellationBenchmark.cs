// AiCancellationBenchmark.cs — 测量过期 AI 请求的取消行为。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace SignalFront;
/// <summary>测量过期 AI 请求的取消行为。</summary>
public static class AiCancellationBenchmark
{
    public static async Task Run(SceneTree tree)
    {
        try
        {
            using var brain=new OllamaBrain();using var session=new CancellationTokenSource(TimeSpan.FromSeconds(90));
            using var request=CancellationTokenSource.CreateLinkedTokenSource(session.Token);
            var sim=new Simulation{ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);
            var units=Enumerable.Range(0,8).Select(i=>sim.Spawn(0,Kind.Wisp,new(4+i*.2f,8))).ToArray();sim.RefreshVision();
            var revisions=units.ToDictionary(u=>u.Id,u=>u.Revision);
            var pending=brain.Decide("qwen2.5:7b",sim,units,true,request.Token,includeReason:false,keyedOutput:true);
            await tree.ToSignal(tree.CreateTimer(.25),SceneTreeTimer.SignalName.Timeout);
            if(pending.IsCompleted)throw new Exception("Request finished before cancellation; trial inconclusive");
            foreach(var unit in units)sim.Order(unit,"hold",-1,unit.Position,"Player override",true);
            if(!AiRequestValidity.AllObsolete(sim,revisions))throw new Exception("Overridden batch was not obsolete");
            var watch=Stopwatch.StartNew();request.Cancel();var cancelled=await pending;
            double cancellationSeconds=watch.Elapsed.TotalSeconds;
            if(cancelled.Error!="Cancelled"||cancelled.Decisions.Count!=0)throw new Exception("Cancelled request returned applicable decisions");
            var scout=units[0];scout.LockUntil=0;scout.Source="Pending";
            var next=await brain.Decide("qwen2.5:7b",sim,new[]{scout},true,session.Token,includeReason:false,keyedOutput:true);
            bool applied=next.Error==""&&next.Decisions.Count==1&&sim.Apply(next.Decisions[0].Id,next.Decisions[0].Revision,next.Decisions[0].Action,next.Decisions[0].Target,next.Decisions[0].Reason,true);
            GD.Print(JsonSerializer.Serialize(new{metric="AI_CANCEL_RESTART",cancellationSeconds,nextSeconds=next.Seconds,nextError=next.Error,applied,action=scout.Action,sessionStillActive=!session.IsCancellationRequested}));
            if(!applied||scout.Action!="scout"||session.IsCancellationRequested)throw new Exception("Fresh scouting request failed after cancellation");
            tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
}
