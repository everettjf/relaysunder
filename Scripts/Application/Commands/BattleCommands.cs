using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public enum UnitAction { Hold, Move, Attack, Advance, Retreat, Capture, Harvest, Repair, Scout }
public abstract record BattleCommand(int Owner,int UnitId);
public sealed record PlayerUnitOrder(int Owner,int UnitId,UnitAction Action,int Target,Vector2 Goal,string Reason,bool Queued=false):BattleCommand(Owner,UnitId);
public enum PlayerControl { Guard, Scatter, Autonomy }
public sealed record PlayerControlCommand(int Owner,int UnitId,PlayerControl Mode,string Reason=""):BattleCommand(Owner,UnitId);
public sealed record MiningCommand(int Owner,int UnitId,int OreId):BattleCommand(Owner,UnitId);
public sealed record BuildCommand(int Owner,Kind Kind,Vector2 Position):BattleCommand(Owner,-1);
public sealed record RecruitCommand(int Owner,int UnitId,Kind Kind):BattleCommand(Owner,UnitId);
public sealed record AiLevelCommand(int Owner,int UnitId,int Level):BattleCommand(Owner,UnitId);
public sealed record RetreatPolicyCommand(int Owner,int UnitId,RetreatPolicy Policy):BattleCommand(Owner,UnitId);
public sealed record RepairSettingCommand(int Owner,int UnitId,bool Enabled):BattleCommand(Owner,UnitId);
public sealed record RallyCommand(int Owner,int UnitId,Vector2 Position):BattleCommand(Owner,UnitId);
public enum BuildingOperation { CancelConstruction, CancelProduction, Sell }
public sealed record BuildingCommand(int Owner,int UnitId,BuildingOperation Operation):BattleCommand(Owner,UnitId);
public enum BattlePower { Support, Storm, SignalStorm, Warhead, Chrono, Field }
public sealed record PowerCommand(int Owner,BattlePower Power,Vector2 Position):BattleCommand(Owner,-1);
public sealed record LoadTransportCommand(int Owner,int UnitId,IReadOnlyList<int> PassengerIds):BattleCommand(Owner,UnitId);
public sealed record UnloadTransportCommand(int Owner,int UnitId):BattleCommand(Owner,UnitId);
public sealed record SurrenderCommand(int Owner):BattleCommand(Owner,-1);
public sealed record SuperCommand(int Owner,string Text):BattleCommand(Owner,-1);
public sealed record ModelUnitOrder(int Owner,int UnitId,int Revision,UnitAction Action,int Target,string Reason,bool Tactical=true):BattleCommand(Owner,UnitId);
public sealed record StrategyCommand(int Owner,int Enemy,string Production,bool Expand):BattleCommand(Owner,-1);
public sealed record ModelUsageCommand(ParticipantModelUsage Usage):BattleCommand(Usage.Owner,-1);
// Replay compatibility commands are internal: historical wire actions and split guard entries
// must retain their original semantics instead of being reinterpreted as fresh player intent.
internal sealed record RecordedUnitOrder(int Owner,int UnitId,string Action,int Target,Vector2 Goal,string Reason,bool Queued):BattleCommand(Owner,UnitId);
internal sealed record RecordedGuardReaction(int Owner,int UnitId):BattleCommand(Owner,UnitId);
public interface IBattleCommands
{
    bool Execute(BattleCommand command,out string message);
}

// Resolve IDs at execution time: callers cannot pass a stale unit from a replaced world.
// Rule validation and replay recording remain in the simulation's existing operations.
internal sealed class BattleCommands(Simulation world):IBattleCommands
{
    public bool Execute(BattleCommand command,out string message)
    {
        message="Unit unavailable";
        if(command.Owner<0||command.Owner>=world.Teams.Length)return false;
        switch(command)
        {
            case BuildCommand build when Enum.IsDefined(build.Kind)&&build.Position.IsFinite():
                return world.Build(build.Owner,build.Kind,build.Position,out message,external:true);
            case PowerCommand power when power.Position.IsFinite():
                return power.Power switch
                {
                    BattlePower.Support=>world.CastSupport(power.Owner,power.Position,out message),
                    BattlePower.Storm=>world.CastStorm(power.Owner,power.Position,out message),
                    BattlePower.SignalStorm=>world.CastSignalStorm(power.Owner,power.Position,out message),
                    BattlePower.Warhead=>world.CastWarhead(power.Owner,power.Position,out message),
                    BattlePower.Chrono=>world.CastChrono(power.Owner,power.Position,out message),
                    BattlePower.Field=>world.CastField(power.Owner,power.Position,out message),
                    _=>false
                };
            case StrategyCommand strategy:
                return world.ApplyStrategy(strategy.Owner,strategy.Enemy,strategy.Production,strategy.Expand);
            case ModelUsageCommand state:
                var usage=state.Usage;
                if(world.Participants==null||usage.Requests<0||usage.Tokens<0||usage.Failures<0)return false;
                if(world.Recording&&(!world.ModelUsage.TryGetValue(usage.Owner,out var old)||old!=usage))
                    world.Replay.Add(new(world.TickIndex,usage.Owner,"model-usage",-1,0,0,"Model state",false){Owner=usage.Owner,Usage=usage});
                world.ModelUsage[usage.Owner]=usage;
                if(usage.Disabled)world.ModelStrategies.Remove(usage.Owner);
                message="";return true;
            case SurrenderCommand surrender:return world.Surrender(surrender.Owner);
            case SuperCommand cheat:return world.ExecuteSuperCommand(cheat.Text,cheat.Owner);
        }
        var unit=world.Get(command.UnitId);
        if(unit==null||!unit.Alive||unit.Team!=command.Owner)return false;
        switch(command)
        {
            case RecordedUnitOrder recorded:
                return world.Order(unit,recorded.Action,recorded.Target,recorded.Goal,recorded.Reason,true,recorded.Queued);
            case RecordedGuardReaction:
                unit.LockUntil=0;message="";return true;
            case ModelUnitOrder model when Enum.IsDefined(model.Action):
                return world.Apply(unit.Id,model.Revision,WireAction(model.Action),model.Target,model.Reason,model.Tactical,out message);
            case PlayerUnitOrder order:
                if(unit.Building||!Enum.IsDefined(order.Action)||!order.Goal.IsFinite())return false;
                message="Order queue full (8)";
                bool accepted=world.Order(unit,WireAction(order.Action),order.Target,order.Goal,order.Reason,true,order.Queued);
                if(accepted)message="";
                return accepted;
            case RecruitCommand recruit when Enum.IsDefined(recruit.Kind):
                return world.Enqueue(recruit.Owner,recruit.Kind,unit.Id,out message,external:true);
            case AiLevelCommand setting when setting.Level is 0 or 1:
                world.SetPlayerAiLevel(unit,setting.Level);message="";return true;
            case RetreatPolicyCommand setting when Enum.IsDefined(setting.Policy):
                world.SetPlayerRetreatPolicy(unit,setting.Policy);message="";return true;
            case RepairSettingCommand setting when unit.Building:
                world.SetPlayerRepair(unit,setting.Enabled);message="";return true;
            case RallyCommand rally when unit.Building&&rally.Position.IsFinite():
                return world.SetPlayerRally(unit,rally.Position,out message);
            case BuildingCommand building when unit.Building:
                return building.Operation switch
                {
                    BuildingOperation.CancelConstruction=>world.CancelPlayerBuilding(unit,out message),
                    BuildingOperation.CancelProduction=>world.CancelPlayerProduction(unit),
                    BuildingOperation.Sell=>world.SellPlayerBuilding(unit,out message),
                    _=>false
                };
            case LoadTransportCommand load:
                // The original operation accepts the eligible subset of a mixed selection.
                var riders=load.PassengerIds.Select(world.Get).Where(u=>u!=null).Select(u=>u!);
                return world.LoadPlayerTransport(load.Owner,unit,riders,out message);
            case UnloadTransportCommand:
                return world.UnloadPlayerTransport(unit,out message);
            case MiningCommand mining:
                return world.AssignMining(unit,mining.OreId,out message);
            case PlayerControlCommand control:
                switch(control.Mode)
                {
                    case PlayerControl.Guard when !unit.Building:world.GuardPlayerUnit(unit);break;
                    case PlayerControl.Scatter:
                        if(!world.ScatterOrder(unit))return false;
                        break;
                    case PlayerControl.Autonomy:world.ReturnToAutonomy(unit,control.Reason);break;
                    default:return false;
                }
                message="";return true;
            default:return false;
        }
    }

    internal static bool TryDecodeAction(string wire,out UnitAction action)
    {
        UnitAction? decoded=wire switch
        {
            "hold"=>UnitAction.Hold,"move"=>UnitAction.Move,"attack"=>UnitAction.Attack,
            "advance"=>UnitAction.Advance,"retreat"=>UnitAction.Retreat,"capture"=>UnitAction.Capture,
            "harvest"=>UnitAction.Harvest,"repair"=>UnitAction.Repair,"scout"=>UnitAction.Scout,_=>null
        };
        action=decoded??default;return decoded.HasValue;
    }

    internal static string WireAction(UnitAction action)=>action switch
    {
        UnitAction.Hold=>"hold",UnitAction.Move=>"move",UnitAction.Attack=>"attack",
        UnitAction.Advance=>"advance",UnitAction.Retreat=>"retreat",UnitAction.Capture=>"capture",
        UnitAction.Harvest=>"harvest",UnitAction.Repair=>"repair",UnitAction.Scout=>"scout",
        _=>throw new ArgumentOutOfRangeException(nameof(action))
    };
}
