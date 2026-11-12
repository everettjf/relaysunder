// BattleCommands.cs — 在执行时解析单位 ID 并校验所属方，将外部意图送入模拟规则。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：Execute、ExecuteCore。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;
// Resolve IDs at execution time: callers cannot pass a stale unit from a replaced world.
// Rule validation and replay recording remain in the simulation's existing operations.
internal sealed class BattleCommands(Simulation world) : IBattleCommands
{
    /// <summary>校验命令所属方并返回统一结果；成功时只带回模拟给出的成功说明（如“风暴已召唤”），不带回旧的拒绝原因。</summary>
    public CommandResult Execute(BattleCommand command)
    {
        if (command.Owner < 0 || command.Owner >= world.Teams.Length)
            return new(false, CommandFailure.InvalidOwner, "Unit unavailable");
        bool accepted = ExecuteCore(command, out var message);
        // ExecuteCore starts from the rejection text; an accepted branch that never wrote a message must not
        // report it. Branches that did (a power's "Storm called", a recruit's "Queued ...") keep their words,
        // which the feed used to lose: the success result always came back empty.
        if (accepted)
            return message == "Unit unavailable" || message.Length == 0 ? CommandResult.Success : new(true, CommandFailure.None, message);
        return new(false, CommandFailure.Rejected, message);
    }

    /// <summary>校验命令所属方并返回统一结果；成功时清空旧错误文本，避免界面显示上一次拒绝原因。</summary>
    public bool Execute(BattleCommand command, out string message)
    {
        var result = Execute(command);
        message = result.Message;
        return result.Accepted;
    }

    /// <summary>先处理无需单位的命令，再按当前世界解析并校验单位归属；历史回放命令保留原始语义。</summary>
    private bool ExecuteCore(BattleCommand command, out string message)
    {
        message = "Unit unavailable";
        if (command.Owner < 0 || command.Owner >= world.Teams.Length)
            return false;
        switch (command)
        {
            case BuildCommand build when Enum.IsDefined(build.Kind) && build.Position.IsFinite():
                return world.Build(build.Owner, build.Kind, build.Position, out message, external: true);
            case PrepareStructureCommand prepare when Enum.IsDefined(prepare.Kind):
                return world.PrepareStructure(prepare.Owner, prepare.Kind, out message);
            case PlaceStructureCommand place when Enum.IsDefined(place.Kind) && place.Position.IsFinite():
                return world.PlaceStructure(place.Owner, place.Kind, place.Position, out message);
            case PlaceWallLineCommand wall when wall.From.IsFinite() && wall.To.IsFinite():
                return world.PlaceWallLine(wall.Owner, wall.From, wall.To, out message);
            case CancelStructureCommand cancel:
                return world.CancelPreparedStructure(cancel.Owner, cancel.Lane, out message);
            case PowerCommand power when power.Position.IsFinite():
                return power.Power switch
                {
                    BattlePower.Support => world.CastSupport(power.Owner, power.Position, out message),
                    BattlePower.Storm => world.CastStorm(power.Owner, power.Position, out message),
                    BattlePower.SignalStorm => world.CastSignalStorm(power.Owner, power.Position, out message),
                    BattlePower.Warhead => world.CastWarhead(power.Owner, power.Position, out message),
                    BattlePower.Chrono => world.CastChrono(power.Owner, power.Position, out message),
                    BattlePower.Field => world.CastField(power.Owner, power.Position, out message),
                    _ => false
                };
            case StrategyCommand strategy:
                return world.ApplyStrategy(strategy.Owner, strategy.Enemy, strategy.Production, strategy.Expand);
            case ModelUsageCommand state:
                var usage = state.Usage;
                if (world.Participants == null || usage.Requests < 0 || usage.Tokens < 0 || usage.Failures < 0)
                    return false;
                if (world.Recording && (!world.ModelUsage.TryGetValue(usage.Owner, out var old) || old != usage))
                    world.Replay.Add(new(world.TickIndex, usage.Owner, "model-usage", -1, 0, 0, "Model state", false) { Owner = usage.Owner, Usage = usage });
                world.ModelUsage[usage.Owner] = usage;
                if (usage.Disabled)
                    world.ModelStrategies.Remove(usage.Owner);
                message = "";
                return true;
            case EvacuateOfficeCommand office:
                return world.EvacuateOffice(office.Owner,office.OfficeId,out message);
            case SurrenderCommand surrender:
                return world.Surrender(surrender.Owner);
            case SuperCommand cheat:
                return world.ExecuteSuperCommand(cheat.Text, cheat.Owner);
        }

        var unit = world.Get(command.UnitId);
        if (unit == null || !unit.Alive || unit.Team != command.Owner)
            return false;
        switch (command)
        {
            case AttackOfficeCommand office:
                return world.AttackOffice(unit,office.OfficeId,out message);
            case AttackBridgeCommand bridge:
                return world.AttackBridge(unit,bridge.BridgeId,out message);
            case EnterOfficeCommand office:
                return world.EnterOffice(unit,office.OfficeId,out message);
            case RecordedUnitOrder recorded:
                return world.Order(unit, recorded.Action, recorded.Target, recorded.Goal, recorded.Reason, true, recorded.Queued, formationAnchor:recorded.FormationAnchor);
            case RecordedGuardReaction:
                world.EnableGuardReaction(unit);
                message = "";
                return true;
            case ModelUnitOrder model when Enum.IsDefined(model.Action):
                return world.Apply(unit.Id, model.Revision, WireAction(model.Action), model.Target, model.Reason, model.Tactical, out message);
            case PatrolCommand patrol:
                if (!patrol.Goal.IsFinite())
                    return false;
                message = world.CanPatrol(unit) ? "Patrol refused" : "This unit cannot patrol";
                bool patrolling = world.Order(unit, Simulation.PatrolAction, -1, patrol.Goal, "Patrolling", true, patrol.Queued);
                if (patrolling)
                    message = "";
                return patrolling;
            case PlayerUnitOrder order:
                if (unit.Building || !Enum.IsDefined(order.Action) || !order.Goal.IsFinite() || order.FormationAnchor is {} anchor && (!anchor.IsFinite()||anchor.X<0||anchor.Y<0||anchor.X>=world.Width||anchor.Y>=world.Height))
                    return false;
                message = "Order queue full (8)";
                bool accepted = world.Order(unit, WireAction(order.Action), order.Target, order.Goal, order.Reason, true, order.Queued, formationAnchor:order.FormationAnchor);
                if (accepted)
                    message = "";
                return accepted;
            case RecruitCommand recruit when Enum.IsDefined(recruit.Kind):
                return world.Enqueue(recruit.Owner, recruit.Kind, unit.Id, out message, external: true);
            case AiLevelCommand setting when setting.Level is 0 or 1:
                world.SetPlayerAiLevel(unit, setting.Level);
                message = "";
                return true;
            case RetreatPolicyCommand setting when Enum.IsDefined(setting.Policy):
                world.SetPlayerRetreatPolicy(unit, setting.Policy);
                message = "";
                return true;
            case RepairSettingCommand setting when unit.Building:
                world.SetPlayerRepair(unit, setting.Enabled);
                message = "";
                return true;
            case ProductionHoldCommand hold when unit.Building:
                return world.SetPlayerProductionHold(unit, hold.Held, out message);
            case RallyCommand rally when unit.Building && rally.Position.IsFinite():
                return world.SetPlayerRally(unit, rally.Position, out message);
            case BuildingCommand building when unit.Building:
                return building.Operation switch
                {
                    BuildingOperation.CancelConstruction => world.CancelPlayerBuilding(unit, out message),
                    BuildingOperation.CancelProduction => world.CancelPlayerProduction(unit),
                    BuildingOperation.Sell => world.SellPlayerBuilding(unit, out message),
                    _ => false
                };
            case LoadTransportCommand load:
                // The original operation accepts the eligible subset of a mixed selection.
                var riders = load.PassengerIds.Select(world.Get).Where(u => u != null).Select(u => u!);
                return world.LoadPlayerTransport(load.Owner, unit, riders, out message);
            case UnloadTransportCommand:
                return world.UnloadPlayerTransport(unit, out message);
            case MiningCommand mining:
                return world.AssignMining(unit, mining.OreId, out message);
            case PlayerControlCommand control:
                switch (control.Mode)
                {
                    case PlayerControl.Guard when !unit.Building:
                        world.GuardPlayerUnit(unit);
                        break;
                    case PlayerControl.Scatter:
                        if (!world.ScatterOrder(unit))
                            return false;
                        break;
                    case PlayerControl.Autonomy:
                        world.ReturnToAutonomy(unit, control.Reason);
                        break;
                    default:
                        return false;
                }

                message = "";
                return true;
            default:
                return false;
        }
    }

    internal static bool TryDecodeAction(string wire, out UnitAction action) => UnitActions.TryParse(wire, out action);
    internal static string WireAction(UnitAction action) => UnitActions.ToWire(action);
}
