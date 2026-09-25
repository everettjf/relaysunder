// BattleCommandTests.cs — 回归验证：定义玩家、模型与历史回放可提交的类型化命令契约。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

/// <summary>回归验证：定义玩家、模型与历史回放可提交的类型化命令契约。</summary>
public static class BattleCommandTests
{
    /// <summary>回归验证：定义玩家、模型与历史回放可提交的类型化命令契约；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var world=new Simulation { ComputerEnabled=false,Recording=true };
        var session=new BattleSession { World=world };
        var invalidOwner=session.Commands.Execute(new SurrenderCommand(-1));
        check(!invalidOwner.Accepted&&invalidOwner.Failure==CommandFailure.InvalidOwner,"command result identifies invalid owner");
        foreach(var action in Enum.GetValues<UnitAction>())
            check(UnitActions.TryParse(UnitActions.ToWire(action),out var decoded)&&decoded==action,"domain action wire round trip: "+action);
        var unit=world.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
        var goal=unit.Position+new Vector2(2,0);
        int revision=unit.Revision,entries=world.Replay.Count;
        check(!session.Commands.Execute(new PlayerUnitOrder(1,unit.Id,UnitAction.Move,-1,goal,"invalid owner"),out _)&&
            unit.Revision==revision&&world.Replay.Count==entries,"command rejects another player's unit without mutating or recording");
        check(!session.Commands.Execute(new PlayerUnitOrder(0,unit.Id,UnitAction.Move,-1,new Vector2(float.NaN,0),"invalid position"),out _)&&
            unit.Revision==revision,"command rejects non-finite coordinates before mutation");
        check(session.Commands.Execute(new PlayerUnitOrder(0,unit.Id,UnitAction.Move,-1,goal,"player move"),out _)&&
            unit.Action=="move"&&float.IsPositiveInfinity(unit.LockUntil)&&world.Replay.Count==entries+1,
            "typed player order retains manual lock and replay recording");
        var recorded=world.Replay.Last();
        check(recorded.Action=="move"&&recorded.UnitId==unit.Id&&recorded.Reason=="player move","command preserves replay wire action and identity");
        check(session.Commands.Execute(new PlayerUnitOrder(0,unit.Id,UnitAction.Hold,-1,unit.Position,"queued hold",true),out _)&&unit.Orders.Count==1,
            "typed queued order keeps current mission and queues the next");
        check(session.Commands.Execute(new PlayerControlCommand(0,unit.Id,PlayerControl.Guard),out _)&&
            unit.Action=="hold"&&unit.LockUntil==0&&unit.Orders.Count==0,"guard clears pending mission and enables local reactions");
        var selection=new System.Collections.Generic.HashSet<int>{unit.Id,world.Base(1).Id};
        var selectedStatus=session.Queries.SelectedUnits(0,selection);
        var core=world.Base(0);
        var condition=session.Queries.Building(core.Id);
        core.DisabledUntil=world.Time+5;
        check(condition.BlackoutRemaining==0&&session.Queries.Building(core.Id).BlackoutRemaining==5,"building query isolates operational state from live mutation");
        core.DisabledUntil=0;
        var guard=session.Commands.Execute(new PlayerControlCommand(0,unit.Id,PlayerControl.Guard));
        check(guard.Accepted&&guard.Failure==CommandFailure.None&&guard.Message=="","successful command result never carries stale rejection text");
        check(selectedStatus.Length==1&&selectedStatus[0].Id==unit.Id,"selection query excludes foreign units");
        float oldHp=unit.Hp;unit.Hp-=1;
        check(selectedStatus[0].Hp==oldHp&&session.Queries.SelectedUnits(0,selection)[0].Hp==oldHp-1,
            "unit query values stay isolated from subsequent simulation changes");
        var economy=session.Queries.Economy(0);
        world.Teams[0].Credits+=100;
        check(session.Queries.Economy(0).Credits==economy.Credits+100,"query returns a value snapshot independent of later world mutation");
        var commands=session.Commands;var queries=session.Queries;
        session.World=new Simulation { ComputerEnabled=false };
        check(!ReferenceEquals(commands,session.Commands)&&!ReferenceEquals(queries,session.Queries),"replacing world refreshes command and query bindings");
        var replacement=session.World.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
        revision=unit.Revision;
        check(session.Commands.Execute(new PlayerUnitOrder(0,replacement.Id,UnitAction.Hold,-1,replacement.Position,"new world"),out _)&&
            unit.Revision==revision&&replacement.Reason=="new world","session command mutates only the replacement world");
        var modelWorld=new Simulation{ComputerEnabled=false,Recording=true};
        IBattleCommands modelInput=new BattleCommands(modelWorld);
        var actor=modelWorld.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
        revision=actor.Revision;entries=modelWorld.Replay.Count;
        check(!modelInput.Execute(new ModelUnitOrder(1,actor.Id,revision,UnitAction.Hold,-1,"foreign"),out _)&&
            actor.Revision==revision&&modelWorld.Replay.Count==entries,"model command rejects foreign owner without mutation");
        check(!modelInput.Execute(new ModelUnitOrder(0,actor.Id,revision+1,UnitAction.Hold,-1,"stale"),out var rejected)&&
            rejected=="Order revision changed","model command retains revision validation");
        actor.LockUntil=float.PositiveInfinity;
        check(!modelInput.Execute(new ModelUnitOrder(0,actor.Id,revision,UnitAction.Hold,-1,"locked"),out rejected)&&
            rejected=="Player control active","model command retains manual control priority");
        actor.LockUntil=0;
        check(modelInput.Execute(new ModelUnitOrder(0,actor.Id,revision,UnitAction.Hold,-1,"model hold"),out _)&&
            actor.Decisions==1&&actor.Revision==revision+1,"model command uses model counters and revision semantics");
        check(!BattleCommands.TryDecodeAction("Hold",out _)&&!BattleCommands.TryDecodeAction("0",out _),
            "wire decoder accepts only canonical action names");
        foreach(bool participants in new[]{false,true})
        {
            Simulation Create()
            {
                var economyWorld=new Simulation(participants:participants?MatchParticipants.FreeForAll(2):null){ComputerEnabled=false};
                economyWorld.Teams[0].Credits=10000;
                economyWorld.Spawn(0,Kind.Barracks,economyWorld.Base(0).Position+new Vector2(0,3));
                return economyWorld;
            }
            var (log,report)=ReplayRunner.RecordAndVerify("typed-economy-commands",Create,90,(live,tick)=>
            {
                if(tick!=0)return;
                IBattleCommands input=new BattleCommands(live);
                var producer=live.Units.First(u=>u.Team==0&&u.Kind==Kind.Barracks);
                int count=live.Replay.Count;float credits=live.Teams[0].Credits;
                check(!input.Execute(new RecruitCommand(1,producer.Id,Kind.Infantry),out _)&&live.Teams[0].Credits==credits&&live.Replay.Count==count,
                    "recruit rejects foreign producer without debit or replay entry");
                check(input.Execute(new RecruitCommand(0,producer.Id,Kind.Infantry),out _),"typed recruit accepts owned producer");
                var site=Enumerable.Range(0,live.Width).SelectMany(x=>Enumerable.Range(0,live.Height).Select(y=>new Vector2(x,y)))
                    .First(point=>live.CanBuild(0,Kind.PowerPlant,point)=="");
                check(input.Execute(new BuildCommand(0,Kind.PowerPlant,site),out _),"typed construction accepts legal placement");
                if(participants)
                {
                    var soldier=live.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);
                    check(input.Execute(new AiLevelCommand(0,soldier.Id,0),out _)&&
                        input.Execute(new RetreatPolicyCommand(0,soldier.Id,RetreatPolicy.Cautious),out _),"typed unit settings accepted");
                    check(!input.Execute(new AiLevelCommand(0,soldier.Id,7),out _)&&soldier.AiLevel==0,"invalid AI level rejected without changing setting");
                }
            },_=>{},hybridRuleLayer:false);
            check(log.Entries.Any(e=>e.Action.StartsWith("build:"))&&log.Entries.Any(e=>e.Action.StartsWith("enqueue:")),
                "external economy commands are included in replay for version "+log.Version);
            check(report.Contains("REPLAY_MATCH_OK"),"typed economy and settings replay exactly: "+report);
        }
    }
}
