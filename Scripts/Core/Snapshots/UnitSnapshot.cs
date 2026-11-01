// UnitSnapshot.cs — 逐字段复制单位及乘员、队列等可变状态，隔离快照与实时世界。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Capture、Restore。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace SignalFront;

// Versioned wire state. Conversion owns every mutable object, including transport cargo.
public sealed class UnitSnapshot
{
    public int Id;
    public int Team;
    public int Revision;
    public int Target = -1;
    public int Decisions;
    public int AiLevel = 1;
    public int Cargo;
    public RetreatPolicy RetreatPolicy;
    public int ServiceBay=-1;
    public int MiningRally=-1;
    public float HarvestRadius = 11;
    public Kind Kind;
    public Faction Faction;
    public float DisabledUntil;
    public float LastDecisionAt=-1;
    public Vector2 Position;
    public Vector2 Goal;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public Vector2? FormationAnchor;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float FormationWait;
    public Vector2 Rally;
    public Vector2 Facing = Vector2.Right;
    public float Deployed;
    public float PhotonCharge;
    public int PrismTarget=-1;
    public float BraceTimer;
    // Revision 31 vehicle throttle; omitted at zero so older archives round-trip byte for byte.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float Throttle;
    public Vector2 BracePosition;
    public float SignalCharge;
    public float PulseUntil;
    public int PulseSource=-1;
    public Vector2 PulseCenter;
    public float Hp;
    public float Cooldown;
    public float LockUntil;
    public float LastRequest = -100;
    public float Construction;
    public float RepathAt;
    public List<UnitSnapshot> Passengers = new();
    public float PassUntil;
    public Vector2 PassHeading = Vector2.Right;
    public bool RepairEnabled;
    public bool ResumeGroundAdvance;
    public float RetreatUntil;
    // Player guard anchors survive a local reaction and save/restore (revision 23).
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float Experience;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool ProductionHeld;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool Guarding;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public Vector2 GuardOrigin;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float AlertUntil;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public Vector2 AlertOrigin;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool AlertReturning;
    public string Action = "hold";
    public string Reason = "Awaiting local AI orders";
    public string Source = "Pending";
    public List<Vector2> Path = new();
    public List<ProductionSnapshot> Queue = new();
    public List<QueuedOrderSnapshot> Orders = new();

    [JsonIgnore] public bool Alive => Hp > 0;
    [JsonIgnore] public bool Airborne => FactionRoster.Get(Faction,Kind).Movement == MovementClass.Air;
    [JsonIgnore] public bool Seaborne => FactionRoster.Get(Faction,Kind).Movement == MovementClass.Sea;

    /// <summary>递归复制单位、乘员和命令队列，避免继续运行的世界修改已经捕获的存档。</summary>
    public static UnitSnapshot Capture(Unit unit) => new()
    {
        Id=unit.Id,
        Team=unit.Team,
        Revision=unit.Revision,
        Target=unit.Target,
        Decisions=unit.Decisions,
        AiLevel=unit.AiLevel,
        Cargo=unit.Cargo,
        RetreatPolicy=unit.RetreatPolicy,
        ServiceBay=unit.ServiceBay,
        MiningRally=unit.MiningRally,
        HarvestRadius=unit.HarvestRadius,
        Kind=unit.Kind,
        Faction=unit.Faction,
        DisabledUntil=unit.DisabledUntil,
        LastDecisionAt=unit.LastDecisionAt,
        Position=unit.Position,
        Goal=unit.Goal,
        FormationAnchor=unit.FormationAnchor,
        FormationWait=unit.FormationWait,
        Rally=unit.Rally,
        Facing=unit.Facing,
        Deployed=unit.Deployed,
        PhotonCharge=unit.PhotonCharge,
        PrismTarget=unit.PrismTarget,
        BraceTimer=unit.BraceTimer,
        Throttle=unit.Throttle,
        BracePosition=unit.BracePosition,
        SignalCharge=unit.SignalCharge,
        PulseUntil=unit.PulseUntil,
        PulseSource=unit.PulseSource,
        PulseCenter=unit.PulseCenter,
        Hp=unit.Hp,
        Cooldown=unit.Cooldown,
        LockUntil=unit.LockUntil,
        LastRequest=unit.LastRequest,
        Construction=unit.Construction,
        RepathAt=unit.RepathAt,
        Passengers=unit.Passengers.Select(Capture).ToList(),
        PassUntil=unit.PassUntil,
        PassHeading=unit.PassHeading,
        RepairEnabled=unit.RepairEnabled,
        ResumeGroundAdvance=unit.ResumeGroundAdvance,
        RetreatUntil=unit.RetreatUntil,
        Experience=unit.Experience,ProductionHeld=unit.ProductionHeld,
        Guarding=unit.Guarding,GuardOrigin=unit.GuardOrigin,
        AlertUntil=unit.AlertUntil,AlertOrigin=unit.AlertOrigin,AlertReturning=unit.AlertReturning,
        Action=unit.Action,
        Reason=unit.Reason,
        Source=unit.Source,
        Path=unit.Path.ToList(),
        Queue=unit.Queue.Select(p => new ProductionSnapshot(p.Kind) { Remaining=p.Remaining }).ToList(),
        Orders=unit.Orders.Select(o => new QueuedOrderSnapshot { Action=o.Action, Target=o.Target, Goal=o.Goal }).ToList(),
    };

    /// <summary>创建新的运行态单位和可变集合；不得把快照中的集合直接交给世界继续修改。</summary>
    public Unit Restore() => new()
    {
        Id=Id,
        Team=Team,
        Revision=Revision,
        Target=Target,
        Decisions=Decisions,
        AiLevel=AiLevel,
        Cargo=Cargo,
        RetreatPolicy=RetreatPolicy,
        ServiceBay=ServiceBay,
        MiningRally=MiningRally,
        HarvestRadius=HarvestRadius,
        Kind=Kind,
        Faction=Faction,
        DisabledUntil=DisabledUntil,
        LastDecisionAt=LastDecisionAt,
        Position=Position,
        Goal=Goal,
        FormationAnchor=FormationAnchor,
        FormationWait=FormationWait,
        Rally=Rally,
        Facing=Facing,
        Deployed=Deployed,
        PhotonCharge=PhotonCharge,
        PrismTarget=PrismTarget,
        BraceTimer=BraceTimer,
        Throttle=Throttle,
        BracePosition=BracePosition,
        SignalCharge=SignalCharge,
        PulseUntil=PulseUntil,
        PulseSource=PulseSource,
        PulseCenter=PulseCenter,
        Hp=Hp,
        Cooldown=Cooldown,
        LockUntil=LockUntil,
        LastRequest=LastRequest,
        Construction=Construction,
        RepathAt=RepathAt,
        Passengers=Passengers.Select(p => p.Restore()).ToList(),
        PassUntil=PassUntil,
        PassHeading=PassHeading,
        RepairEnabled=RepairEnabled,
        ResumeGroundAdvance=ResumeGroundAdvance,
        RetreatUntil=RetreatUntil,
        Experience=Experience,ProductionHeld=ProductionHeld,
        Guarding=Guarding,GuardOrigin=GuardOrigin,
        AlertUntil=AlertUntil,AlertOrigin=AlertOrigin,AlertReturning=AlertReturning,
        Action=Action,
        Reason=Reason,
        Source=Source,
        Path=Path.ToList(),
        Queue=Queue.Select(p => new Production(p.Kind) { Remaining=p.Remaining }).ToList(),
        Orders=Orders.Select(o => new QueuedOrder(o.Action,o.Target,o.Goal)).ToList(),
    };
}

/// <summary>生产条目的独立存档值。</summary>
public sealed class ProductionSnapshot(Kind kind)
{
    public Kind Kind=kind;
    public float Remaining=Content.Get(kind).Seconds;
}

/// <summary>排队命令的独立存档值，恢复时创建新的运行态对象。</summary>
public sealed class QueuedOrderSnapshot
{
    public string Action="hold";
    public int Target=-1;
    public Vector2 Goal;
}
