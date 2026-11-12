// BattleCommand.cs — 定义玩家、模型与历史回放可提交的类型化命令契约。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：BattleCommand、PlayerUnitOrder、PlayerControl、PlayerControlCommand。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
namespace SignalFront;

/// <summary>定义玩家、模型与历史回放可提交的类型化命令契约。</summary>
public abstract record BattleCommand(int Owner,int UnitId);
/// <summary>玩家对单位发出的动作、目标和排队意图，执行时重新校验单位归属。</summary>
// FormationAnchor is the original world-space click for an unqueued group Move;
// the optional value is validated, recorded and restored with the order.
public sealed record PlayerUnitOrder(int Owner,int UnitId,UnitAction Action,int Target,Vector2 Goal,string Reason,bool Queued=false,Vector2? FormationAnchor=null):BattleCommand(Owner,UnitId);
/// <summary>巡逻到世界坐标 Goal 并循环往返；Queued 为 true 时追加一个巡逻点。规则层以 wire 动作 "patrol" 录制。</summary>
public sealed record PatrolCommand(int Owner,int UnitId,Vector2 Goal,bool Queued=false):BattleCommand(Owner,UnitId);
/// <summary>玩家对本地自主行为的控制方式。</summary>
public enum PlayerControl { Guard, Scatter, Autonomy }
/// <summary>停止手动锁定或设置守卫、散开等控制意图。</summary>
public sealed record PlayerControlCommand(int Owner,int UnitId,PlayerControl Mode,string Reason=""):BattleCommand(Owner,UnitId);
/// <summary>把指定矿藏作为单位采矿目标的请求。</summary>
public sealed record MiningCommand(int Owner,int UnitId,int OreId):BattleCommand(Owner,UnitId);
/// <summary>在指定世界位置建造指定类型建筑的请求。</summary>
public sealed record BuildCommand(int Owner,Kind Kind,Vector2 Position):BattleCommand(Owner,-1);
/// <summary>在侧栏为指定建筑付费并开始建造（revision 24）；完成后等待放置。</summary>
public sealed record PrepareStructureCommand(int Owner,Kind Kind):BattleCommand(Owner,-1);
/// <summary>把侧栏已就绪的建筑放到世界坐标位置。</summary>
public sealed record PlaceStructureCommand(int Owner,Kind Kind,Vector2 Position):BattleCommand(Owner,-1);
/// <summary>把侧栏已就绪的围墙沿直线从 From 铺到 To（revision 28）；首段已付费，后续每段放置时付费。</summary>
public sealed record PlaceWallLineCommand(int Owner,Vector2 From,Vector2 To):BattleCommand(Owner,-1);
/// <summary>取消侧栏建造通道（0 建筑，1 防御）中的建筑并全额退款。</summary>
public sealed record CancelStructureCommand(int Owner,int Lane):BattleCommand(Owner,-1);
/// <summary>通过指定生产建筑招募单位的请求。</summary>
public sealed record RecruitCommand(int Owner,int UnitId,Kind Kind):BattleCommand(Owner,UnitId);
/// <summary>修改指定单位 AI 层级的请求。</summary>
public sealed record AiLevelCommand(int Owner,int UnitId,int Level):BattleCommand(Owner,UnitId);
/// <summary>修改指定单位撤退策略的请求。</summary>
public sealed record RetreatPolicyCommand(int Owner,int UnitId,RetreatPolicy Policy):BattleCommand(Owner,UnitId);
/// <summary>切换指定建筑维修开关的请求。</summary>
public sealed record RepairSettingCommand(int Owner,int UnitId,bool Enabled):BattleCommand(Owner,UnitId);
/// <summary>暂停或恢复指定生产建筑当前任务的请求（revision 24）。</summary>
public sealed record ProductionHoldCommand(int Owner,int UnitId,bool Held):BattleCommand(Owner,UnitId);
/// <summary>修改指定建筑集结点的请求，坐标采用世界空间。</summary>
public sealed record RallyCommand(int Owner,int UnitId,Vector2 Position):BattleCommand(Owner,UnitId);
/// <summary>建筑管理操作的封闭集合。</summary>
public enum BuildingOperation { CancelConstruction, CancelProduction, Sell }
/// <summary>取消建造、取消生产或出售建筑的请求。</summary>
public sealed record BuildingCommand(int Owner,int UnitId,BuildingOperation Operation):BattleCommand(Owner,UnitId);
/// <summary>可由命令网关提交的支援与超级武器种类。</summary>
public enum BattlePower { Support, Storm, SignalStorm, Warhead, Chrono, Field }
/// <summary>面向世界坐标施放支援或超级武器的请求。</summary>
public sealed record PowerCommand(int Owner,BattlePower Power,Vector2 Position):BattleCommand(Owner,-1);
/// <summary>装载给定乘员 ID 的请求；执行器筛选当前仍合法的单位。</summary>
public sealed record LoadTransportCommand(int Owner,int UnitId,IReadOnlyList<int> PassengerIds):BattleCommand(Owner,UnitId);
/// <summary>让指定运输机卸载乘员的请求。</summary>
public sealed record UnloadTransportCommand(int Owner,int UnitId):BattleCommand(Owner,UnitId);
/// <summary>进入办公楼；OfficeId 与普通单位 ID 分开解析。</summary>
public sealed record EnterOfficeCommand(int Owner,int UnitId,int OfficeId):BattleCommand(Owner,UnitId);
/// <summary>攻击独立办公楼目标；允许明确攻击中立楼，不允许攻击盟友驻军。</summary>
public sealed record AttackOfficeCommand(int Owner,int UnitId,int OfficeId):BattleCommand(Owner,UnitId);
/// <summary>命令单位向一座桥开火直至其断开（revision 29）。</summary>
public sealed record AttackBridgeCommand(int Owner,int UnitId,int BridgeId):BattleCommand(Owner,UnitId);
/// <summary>撤出本方办公楼的全部可撤离乘员。</summary>
public sealed record EvacuateOfficeCommand(int Owner,int OfficeId):BattleCommand(Owner,-1);
/// <summary>指定所属方的投降请求。</summary>
public sealed record SurrenderCommand(int Owner):BattleCommand(Owner,-1);
/// <summary>开发超级命令的文本与所属方，执行仍经过模拟入口。</summary>
public sealed record SuperCommand(int Owner,string Text):BattleCommand(Owner,-1);
/// <summary>携带请求版本的模型动作，版本过期时不得覆盖新的玩家意图。</summary>
public sealed record ModelUnitOrder(int Owner,int UnitId,int Revision,UnitAction Action,int Target,string Reason,bool Tactical=true):BattleCommand(Owner,UnitId);
/// <summary>参与者模型给出的战略偏好，而非直接写入单位状态。</summary>
public sealed record StrategyCommand(int Owner,int Enemy,string Production,bool Expand):BattleCommand(Owner,-1);
/// <summary>把参与者模型用量更新送入统一命令与录制边界。</summary>
public sealed record ModelUsageCommand(ParticipantModelUsage Usage):BattleCommand(Usage.Owner,-1);
// Replay compatibility commands are internal: historical wire actions and split guard entries
// must retain their original semantics instead of being reinterpreted as fresh player intent.
internal sealed record RecordedUnitOrder(int Owner,int UnitId,string Action,int Target,Vector2 Goal,string Reason,bool Queued,Vector2? FormationAnchor=null):BattleCommand(Owner,UnitId);
/// <summary>恢复历史守卫反应语义的内部回放命令。</summary>
internal sealed record RecordedGuardReaction(int Owner,int UnitId):BattleCommand(Owner,UnitId);
/// <summary>外部意图进入模拟的执行接口；结果包含成功状态与拒绝信息。</summary>
public interface IBattleCommands
{
    bool Execute(BattleCommand command,out string message);
    CommandResult Execute(BattleCommand command);
}

