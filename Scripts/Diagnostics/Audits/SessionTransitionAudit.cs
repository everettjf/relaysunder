// SessionTransitionAudit.cs — 验证切换对局时旧任务和界面状态被清理。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditSessionTransitions。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

// 本分文件负责：验证切换对局时旧任务和界面状态被清理；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditSessionTransitions()
    {
        models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
        StartMatch();
        var saved=sim.Snapshot(RulesOnlyModel);
        var actor=sim.Units.First(u=>u.Team==LocalOwner&&!u.Building);
        selected.Add(actor.Id);groups[1]=new[]{actor.Id};placing=Kind.PowerPlant;
        attackMove=true;dragging=true;accumulator=.05f;
        var obsolete=new TaskCompletionSource<BrainResult>();
        var cancellation=session.Token;
        modelDecisions.Start(new[]{actor},session.Token,_=>obsolete.Task);
        ApplyLoadedGame(saved);
        if(!cancellation.IsCancellationRequested||pending!=null||!paused||selected.Count!=0||groups.Count!=0||
            placing!=null||attackMove||dragging||accumulator!=0)
            throw new Exception("Loaded session retained old inference or interaction state");
        ulong loadedHash=sim.WorldHash();
        obsolete.SetResult(new(new(){new(actor.Id,actor.Revision,"attack",sim.Base(1).Id,"obsolete")},0,""));
        ApplyCompletedDecision();
        if(sim.WorldHash()!=loadedHash)throw new Exception("Detached old-world response mutated loaded world");

        var recorder=new ReplayRecorder(SaveGame.Encode);
        recorder.Start(sim,RulesOnlyModel,true,1,false);
        var log=recorder.Finish(sim,RulesOnlyModel,true,1);
        StartReplayPlayback("session-transition-audit",log);
        if(replayUi.Session==null||battle.Mode!=BattleMode.Replay||paused||!running)
            throw new Exception("Playback did not enter replay mode");
        StartMatch();
        if(replayUi.Session!=null||battle.Mode!=BattleMode.Live||!running||paused)
            throw new Exception("New match retained replay mode");
        ShowMenu();
        if(running||!menu.Visible||sidebar.Visible||replayUi.Session!=null||pending!=null)
            throw new Exception("Menu transition retained a live session");
        GD.Print("SESSION_TRANSITIONS_OK new/load/replay/new/menu; old response cancelled and discarded");
    }
}
