// BattleSessionTests.cs — 回归验证：持有当前世界、命令查询入口及固定步长时钟，统一会话模式切换。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

/// <summary>回归验证：持有当前世界、命令查询入口及固定步长时钟，统一会话模式切换。</summary>
public static class BattleSessionTests
{
    /// <summary>回归验证：持有当前世界、命令查询入口及固定步长时钟，统一会话模式切换；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        foreach(bool participants in new[]{false,true})
        {
            var world=new Simulation(participants:participants?MatchParticipants.FreeForAll(2):null) { ComputerEnabled=false };
            var session=new BattleSession { World=world,Running=true };
            var recorder=new ReplayRecorder(SaveGame.Encode);
            recorder.Start(world,"Rules only (no model)",true,1,false);
            var unit=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
            world.Order(unit,"move",-1,unit.Position+new Vector2(2,0),"session replay test",true);
            for(int frame=0;frame<90;frame++)
            {
                session.AddFrameTime(BattleSession.StepSeconds);
                session.Advance(false,recorder,static ()=>false);
            }
            check(world.TickIndex==90&&recorder.HashCount>0,$"battle session advances and samples recording, participants={participants}");
            var log=recorder.Finish(world,"Rules only (no model)",true,1);
            check(!recorder.Active&&!world.Recording&&log.Entries.Count>0,$"recorder finishes independently of a view, participants={participants}");
            var replay=new ReplaySession(log);
            int guard=0;
            while(!replay.Finished&&guard++<1000)replay.Step();
            check(replay.Finished&&replay.Verified,$"session recording preserves tick/hash boundaries, participants={participants}: {replay.Status}");
        }
        var paused=new BattleSession();
        var idleRecorder=new ReplayRecorder(SaveGame.Encode);
        paused.AddFrameTime(1);
        check(Math.Abs(paused.Accumulator-.1f)<.0001f,"session bounds a stalled frame to 100 ms");
        paused.Advance(false,idleRecorder,static ()=>true);
        check(paused.Paused&&paused.World.TickIndex==1&&paused.Accumulator==0,"session pause stops after one complete tick");
        var previousCommands=paused.Commands;
        foreach(var mode in new[]{BattleMode.Live,BattleMode.Loaded,BattleMode.Replay,BattleMode.Menu})
        {
            paused.Accumulator=.05f;
            var next=mode==BattleMode.Menu?null:new Simulation {ComputerEnabled=false};
            paused.Transition(next,mode);
            check(paused.Mode==mode&&paused.Running==(mode!=BattleMode.Menu)&&paused.Paused==(mode==BattleMode.Loaded)&&paused.Accumulator==0,
                "session transition resets clock and run state: "+mode);
            if(next!=null)check(paused.World==next&&!ReferenceEquals(previousCommands,paused.Commands),"session transition rebinds command gateway: "+mode);
            previousCommands=paused.Commands;
        }
    }
}
