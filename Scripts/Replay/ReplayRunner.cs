// ReplayRunner.cs — 重建录制世界并按历史协议应用输入，验证确定性。
// 学习顺序：Scripts/Core/Replay/ReplayLog.cs → Scripts/Replay/ReplayRunner.cs → ReplaySession.cs。
// 使用方式：从起始快照和外部输入理解重放；保留协议版本、采样边界和首次分歧上下文。
// 阅读入口：ValidateVersion、CreateWorld、ApplyEntry、RecordAndVerify。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
namespace SignalFront;
/// <summary>重建录制世界并按历史协议应用输入，验证确定性。</summary>
public static class ReplayRunner
{
    public const int TickStep=30;
    /// <summary>验证受支持协议及参与者时间线；不把旧录制自动升级到当前规则。</summary>
    public static void ValidateVersion(ReplayLog log)
    {
        if(log.Version is not (1 or 2))throw new InvalidDataException("Unsupported replay version.");
        if(log.Version==2&&(log.RulesVersion!=RuleSets.Version||string.IsNullOrEmpty(log.InitialSnapshot)||SaveGame.Decode(log.InitialSnapshot).Participants==null))
            throw new InvalidDataException("This participant replay requires its original rules and starting snapshot.");
        if(log.Version==2)
        {
            if(log.Hashes.Count==0||log.Hashes[^1].Tick!=log.FinalTicks||log.Hashes.Any(h=>h.Tick<0)||
                log.Hashes.Zip(log.Hashes.Skip(1)).Any(pair=>pair.First.Tick>=pair.Second.Tick)||
                log.Entries.Any(e=>e.Tick<0||e.Tick>log.FinalTicks)||log.Entries.Zip(log.Entries.Skip(1)).Any(pair=>pair.First.Tick>pair.Second.Tick))
                throw new InvalidDataException("Invalid participant replay timeline.");
        }
    }
    /// <summary>优先恢复录制起始快照，并撤销正常读档的请求版本递增，以重现原始输入版本。</summary>
    public static Simulation CreateWorld(ReplayLog log)
    {
        if(!string.IsNullOrEmpty(log.InitialSnapshot))
        {
            var restored=Simulation.Restore(SaveGame.Decode(log.InitialSnapshot));
            // Save restore bumps revisions to invalidate live pending requests. Playback
            // has no providers and needs the recorded revision values exactly.
            if(log.Version==2)foreach(var unit in restored.Units)unit.Revision--;
            restored.ResetPathPlanning();
            return restored;
        }
        return new Simulation(log.MapIndex,(Faction)log.PlayerFaction,(Faction)log.EnemyFaction,atlasLayoutRevision:1){Difficulty=log.Difficulty,ExpandingBuildArea=false,WideConstructionArea=false,VehicleFootprints=false,PrismTechnology=false};
    }
    /// <summary>按记录协议解释一条外部输入；非法所属方、参数或无法应用的历史操作应使验证失败。</summary>
    public static void ApplyEntry(Simulation sim,ReplayEntry entry)
    {
        IBattleCommands commands=new BattleCommands(sim);
        if(entry.Action is "office-enter" or "office-exit" or "office-attack")
        {
            BattleCommand command=entry.Action=="office-attack"?new AttackOfficeCommand(entry.Owner,entry.UnitId,entry.Target):entry.Action=="office-enter"?new EnterOfficeCommand(entry.Owner,entry.UnitId,entry.Target):new EvacuateOfficeCommand(entry.Owner,entry.Target);
            if(!commands.Execute(command,out _))throw new InvalidDataException("Invalid office replay command.");
            return;
        }
        if(entry.Action=="bridge-attack")
        {
            if(!commands.Execute(new AttackBridgeCommand(entry.Owner,entry.UnitId,entry.Target),out _))throw new InvalidDataException("Invalid bridge replay command.");
            return;
        }
        if(entry.Action=="cheat-fast")
        {
            if(entry.Owner!=entry.UnitId||entry.Target!=(sim.FastProduction?0:1)||!commands.Execute(new SuperCommand(entry.Owner,"/fast"),out _))
                throw new InvalidDataException("Invalid recorded fast command.");
            return;
        }
        if(entry.Action=="cheat-money")
        {
            if(entry.Owner!=entry.UnitId||entry.Target!=Simulation.MoneyCommandAmount||!commands.Execute(new SuperCommand(entry.Owner,"/money"),out _))
                throw new InvalidDataException("Invalid recorded money command.");
            return;
        }
        if(entry.Action=="guard-reactions")
        {
            if(sim.Participants==null&&!sim.ModernControls||sim.Get(entry.UnitId) is not {} guard||!guard.Alive||guard.Team!=entry.Owner)
                throw new InvalidDataException("Invalid recorded guard owner.");
            commands.Execute(new RecordedGuardReaction(entry.Owner,guard.Id),out _);return;
        }
        if(entry.Action is "transport-load" or "transport-unload")
        {
            if(sim.Participants==null&&!sim.ModernControls||sim.Get(entry.UnitId) is not {} carrier||carrier.Team!=entry.Owner)
                throw new InvalidDataException("Invalid recorded transport owner.");
            bool accepted;
            if(entry.Action=="transport-load")
            {
                var ids=entry.PassengerIds;
                if(ids==null||ids.Length is <1 or >Simulation.LifterCapacity||ids.Distinct().Count()!=ids.Length||
                    ids.Any(id=>sim.Get(id) is not {} rider||!rider.Alive||rider.Team!=entry.Owner||!Content.IsInfantry(rider.Kind))||carrier.Passengers.Count+ids.Length>Simulation.LifterCapacity)
                    throw new InvalidDataException("Invalid recorded transport passengers.");
                accepted=commands.Execute(new LoadTransportCommand(entry.Owner,carrier.Id,ids),out _);
            }
            else accepted=commands.Execute(new UnloadTransportCommand(entry.Owner,carrier.Id),out _);
            if(!accepted)throw new InvalidDataException("Recorded transport command could not be applied.");
            return;
        }
        if(entry.Action is "ai-level" or "retreat-policy" or "repair-setting" or "hold-production" or "rally" or "cancel-building" or "cancel-production" or "sell-building")
        {
            if(sim.Participants==null&&!sim.ModernControls||sim.Get(entry.UnitId) is not {} settingUnit||settingUnit.Team!=entry.Owner)throw new InvalidDataException("Invalid recorded player setting owner.");
            bool accepted=true;
            switch(entry.Action)
            {
                case "ai-level":accepted=commands.Execute(new AiLevelCommand(entry.Owner,settingUnit.Id,entry.Target),out _);break;
                case "retreat-policy":accepted=commands.Execute(new RetreatPolicyCommand(entry.Owner,settingUnit.Id,(RetreatPolicy)entry.Target),out _);break;
                case "repair-setting":accepted=commands.Execute(new RepairSettingCommand(entry.Owner,settingUnit.Id,entry.Target==1),out _);break;
                case "hold-production":accepted=commands.Execute(new ProductionHoldCommand(entry.Owner,settingUnit.Id,entry.Target==1),out _);break;
                case "rally":accepted=commands.Execute(new RallyCommand(entry.Owner,settingUnit.Id,new(entry.GoalX,entry.GoalY)),out _);break;
                case "cancel-building":accepted=commands.Execute(new BuildingCommand(entry.Owner,settingUnit.Id,BuildingOperation.CancelConstruction),out _);break;
                case "cancel-production":accepted=commands.Execute(new BuildingCommand(entry.Owner,settingUnit.Id,BuildingOperation.CancelProduction),out _);break;
                case "sell-building":accepted=commands.Execute(new BuildingCommand(entry.Owner,settingUnit.Id,BuildingOperation.Sell),out _);break;
            }
            if(!accepted)throw new InvalidDataException("Recorded player setting could not be applied.");
            return;
        }
        if(entry.Action=="release-control")
        {
            if(sim.Get(entry.UnitId) is not {} controlled||controlled.Team!=entry.Owner)throw new InvalidDataException("Invalid recorded control release.");
            commands.Execute(new PlayerControlCommand(entry.Owner,controlled.Id,PlayerControl.Autonomy,entry.Reason),out _);return;
        }
        if(entry.Action=="surrender")
        {
            if(sim.Participants==null||entry.Owner!=entry.UnitId||!commands.Execute(new SurrenderCommand(entry.Owner),out _))throw new InvalidDataException("Invalid recorded surrender.");
            return;
        }
        if(entry.Action=="model-strategy")
        {
            var plan=entry.Strategy;
            if(plan==null||plan.Owner!=entry.Owner||!commands.Execute(new StrategyCommand(plan.Owner,plan.Enemy,plan.Production,plan.Expand),out _)||sim.ModelStrategies[plan.Owner].Until!=plan.Until)
                throw new InvalidDataException("Invalid recorded strategic decision.");
            return;
        }
        if(entry.Action=="model-usage")
        {
            var usage=entry.Usage;
            if(sim.Participants==null||usage==null||usage.Owner!=entry.Owner||usage.Owner<0||usage.Owner>=sim.Teams.Length||usage.Requests<0||usage.Tokens<0||usage.Failures<0)
                throw new InvalidDataException("Invalid recorded model state.");
            if(!commands.Execute(new ModelUsageCommand(usage),out _))throw new InvalidDataException("Invalid recorded model state.");
            return;
        }
        if(entry.ModelOrder)
        {
            if(sim.Participants==null||sim.Get(entry.UnitId) is not {} actor||actor.Team!=entry.Owner||
                !BattleCommands.TryDecodeAction(entry.Action,out var action)||
                !commands.Execute(new ModelUnitOrder(entry.Owner,entry.UnitId,entry.Revision,action,entry.Target,entry.Reason),out _))
                throw new InvalidDataException("Invalid recorded model order.");
            return;
        }
        if(entry.Action.StartsWith("build:",StringComparison.Ordinal))
        {
            commands.Execute(new BuildCommand(entry.UnitId,(Kind)int.Parse(entry.Action["build:".Length..]),new(entry.GoalX,entry.GoalY)),out _);
            return;
        }
        // Revision 24 sidebar construction. A refused input means the recording and the rules disagree.
        if(entry.Action.StartsWith("prepare:",StringComparison.Ordinal))
        {
            if(!commands.Execute(new PrepareStructureCommand(entry.UnitId,(Kind)int.Parse(entry.Action["prepare:".Length..])),out _))
                throw new InvalidDataException("Recorded structure preparation could not be applied.");
            return;
        }
        if(entry.Action.StartsWith("place:",StringComparison.Ordinal))
        {
            if(!commands.Execute(new PlaceStructureCommand(entry.UnitId,(Kind)int.Parse(entry.Action["place:".Length..]),new(entry.GoalX,entry.GoalY)),out _))
                throw new InvalidDataException("Recorded structure placement could not be applied.");
            return;
        }
        if(entry.Action=="place-wall")
        {
            if(!commands.Execute(new PlaceWallLineCommand(entry.UnitId,new(entry.GoalX,entry.GoalY),new(entry.Target%sim.Width,entry.Target/sim.Width)),out _))
                throw new InvalidDataException("Recorded wall placement could not be applied.");
            return;
        }
        if(entry.Action.StartsWith("cancel-structure:",StringComparison.Ordinal))
        {
            if(!commands.Execute(new CancelStructureCommand(entry.UnitId,int.Parse(entry.Action["cancel-structure:".Length..])),out _))
                throw new InvalidDataException("Recorded structure cancellation could not be applied.");
            return;
        }
        if(entry.Action.StartsWith("support:",StringComparison.Ordinal))
        {
            commands.Execute(new PowerCommand(entry.UnitId,BattlePower.Support,new(entry.GoalX,entry.GoalY)),out _);
            return;
        }
        if(entry.Action=="signal-storm:0")
        {commands.Execute(new PowerCommand(entry.UnitId,BattlePower.SignalStorm,new(entry.GoalX,entry.GoalY)),out _);return;}
        if(entry.Action.StartsWith("storm:",StringComparison.Ordinal))
        {
            commands.Execute(new PowerCommand(entry.UnitId,BattlePower.Storm,new(entry.GoalX,entry.GoalY)),out _);
            return;
        }
        if(entry.Action.StartsWith("nuke:",StringComparison.Ordinal))
        {
            commands.Execute(new PowerCommand(entry.UnitId,BattlePower.Warhead,new(entry.GoalX,entry.GoalY)),out _);
            return;
        }
        if(entry.Action.StartsWith("chrono:",StringComparison.Ordinal))
        {
            commands.Execute(new PowerCommand(entry.UnitId,BattlePower.Chrono,new(entry.GoalX,entry.GoalY)),out _);
            return;
        }
        if(entry.Action.StartsWith("field:",StringComparison.Ordinal))
        {
            commands.Execute(new PowerCommand(entry.UnitId,BattlePower.Field,new(entry.GoalX,entry.GoalY)),out _);
            return;
        }
        if(entry.Action.StartsWith("enqueue:",StringComparison.Ordinal))
        {
            commands.Execute(new RecruitCommand(entry.UnitId,entry.Target,(Kind)int.Parse(entry.Action["enqueue:".Length..])),out _);
            return;
        }
        var unit=sim.Get(entry.UnitId);
        if(unit==null||!unit.Alive)return;
        if(entry.Owner>=0&&unit.Team!=entry.Owner)throw new InvalidDataException("Recorded order has the wrong owner.");
        commands.Execute(new RecordedUnitOrder(unit.Team,unit.Id,entry.Action,entry.Target,new(entry.GoalX,entry.GoalY),entry.Reason,entry.Queued,entry.FormationAnchor),out _);
    }
    // Runs a match while recording, then replays it and reports the first divergent tick.
    public static (ReplayLog Log,string Report) RecordAndVerify(string name,Func<Simulation> create,int ticks,Action<Simulation,int> script,Action<Simulation> perTick,bool hybridRuleLayer=true)
    {
        var log=new ReplayLog();
        var live=create();
        log.Version=live.Participants==null?1:2;
        // Match ReplayRecorder.Start: every recording begins from a world with fresh path planning,
        // which is also the world ReplayRunner.CreateWorld rebuilds. Without this a fixture whose setup spent
        // search budget replays orders against a larger budget than it recorded them with.
        live.ResetPathPlanning();
        log.InitialSnapshot=SaveGame.Encode(live.Snapshot());
        live.Recording=true;
        var hashes=new List<(int Tick,ulong Hash)>();
        for(int tick=0;tick<ticks&&(log.Version==1||!live.Finished);tick++)
        {
            script(live,tick);
            if(log.Version==2&&live.TickIndex%TickStep==0&&(hashes.Count==0||hashes[^1].Tick!=live.TickIndex))hashes.Add((live.TickIndex,live.WorldHash()));
            perTick(live);
            live.Tick(1f/30);
            if(log.Version==1&&tick%TickStep==TickStep-1)hashes.Add((live.TickIndex,live.WorldHash()));
        }
        if(log.Version==2)
        {
            if(hashes.Count>0&&hashes[^1].Tick==live.TickIndex)hashes.RemoveAt(hashes.Count-1);
            hashes.Add((live.TickIndex,live.WorldHash()));
        }
        log.CreatedUtc=DateTime.UtcNow.ToString("O");
        log.HybridRuleLayer=hybridRuleLayer;
        log.MatchFinished=live.Finished;log.Winner=live.Winner;log.EndReason=live.EndReason;log.FinalTicks=live.TickIndex;
        log.MapIndex=live.MapIndex;log.PlayerFaction=(int)live.Teams[0].Faction;log.EnemyFaction=(int)live.Teams[1].Faction;
        log.Difficulty=live.Difficulty;log.Entries=live.Replay.ToList();log.Hashes=hashes;
        var report=Verify(log,create,ticks,perTick);
        return (log,$"{name}: entries={log.Entries.Count} hashes={log.Hashes.Count} {report}");
    }
    // Replays a log against a freshly built world. orderOffset can be used by tests to inject a
    // deliberate divergence, and dropOrder removes a recorded input so the report can be checked.
    public static string Verify(ReplayLog log,Func<Simulation> create,int ticks,Action<Simulation> perTick,int orderOffset=0,bool dropOneOrder=false)
    {
        // The verifier drives the same session the game plays back, so the only difference is where the
        // world comes from: here the caller's factory, in the game the recorded snapshot.
        if(create!=null&&log.InitialSnapshot==null)
        {
            // Fixtures that build their world through a factory verify against that world.
            return VerifyWith(log,create(),ticks,perTick,orderOffset,dropOneOrder);
        }
        var session=new ReplaySession(log){SkipEntries=orderOffset,DropFirstEntry=dropOneOrder};
        session.Step(ticks+(log.Version==2?1:0));
        return session.Status.Length>0?session.Status:$"REPLAY_MATCH_OK ticks={session.Sim.TickIndex} hashes={log.Hashes.Count}";
    }
    // Verification against an explicitly supplied world, used by the fixture checks.
    private static string VerifyWith(ReplayLog log,Simulation sim,int ticks,Action<Simulation> perTick,int orderOffset,bool dropOneOrder)
    {
        int applied=0,expected=0,entryCursor=0;bool dropped=false;
        while(sim.TickIndex<ticks)
        {
            int tick=sim.TickIndex;
            while(entryCursor<log.Entries.Count&&log.Entries[entryCursor].Tick<=tick)
            {
                var entry=log.Entries[entryCursor++];
                if(entry.Tick<tick)continue;
                if(dropOneOrder&&!dropped){dropped=true;continue;}
                ApplyEntry(sim,entry);applied++;
            }
            perTick(sim);
            sim.Tick(1f/30);
            if(expected<log.Hashes.Count&&sim.TickIndex>=log.Hashes[expected].Tick)
            {
                var recorded=log.Hashes[expected++];
                ulong actual=sim.WorldHash();
                if(actual!=recorded.Hash)
                    return $"REPLAY_DIVERGED tick={recorded.Tick} expected={recorded.Hash:x16} actual={actual:x16} appliedOrders={applied}";
            }
        }
        return $"REPLAY_MATCH_OK ticks={sim.TickIndex} hashes={expected} appliedOrders={applied}";
    }
}

// Headless benchmark: record a real scripted skirmish slice, replay it and compare the hash streams,
// then prove that a deliberately dropped input is reported as a divergence at a tick instead of as a
// silent mismatch. Run with `--replay-benchmark`.
