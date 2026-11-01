// ReplayEntry.cs — 定义带 tick、单位、动作与目标的外部输入记录。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：ReplayEntry。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;

namespace SignalFront;

// One external input, stamped with the tick it arrived on and enough information to replay it.
public sealed record ReplayEntry(int Tick,int UnitId,string Action,int Target,float GoalX,float GoalY,string Reason,bool Queued)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Vector2? FormationAnchor {get;init;}
    public int Owner {get;init;}=-1;
    public bool ModelOrder {get;init;}
    public int Revision {get;init;}=-1;
    public ParticipantStrategy? Strategy {get;init;}
    public ParticipantModelUsage? Usage {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int[]? PassengerIds {get;init;}
}
