using Godot;
using System.Collections.Generic;
namespace SignalFront;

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
    CommandResult Execute(BattleCommand command);
}

