// UnitModels.cs — 定义单位、生产队列和排队指令的可变运行态。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：Kind、RetreatPolicy、Unit、Production。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SignalFront;

/// <summary>单位和建筑的稳定种类标识，目录与存档共同使用。</summary>
public enum Kind { Infantry, Tank, Medic, Base, Harvester, PowerPlant, Refinery, Barracks, Factory, Turret, Rocket, Artillery, DroneBay, Wisp, Sentinel, Hornet, PhotonArray, Kestrel, Atlas, Aegis, Shipyard, Tidebreaker, StormConduit, MissileSilo, ChronoChamber, FieldEmitter, Skyhammer, Marauder, Lifter, SignalSpire, PrismTank, Radar, Engineer, Wall, Corsair }
/// <summary>单位自动撤退策略，属于可持久化的控制设置。</summary>
public enum RetreatPolicy { Balanced, Cautious, Aggressive }
/// <summary>模拟拥有的可变单位状态；界面读数经查询投影，存档通过 UnitSnapshot 深复制。</summary>
public sealed class Unit
{
    [System.Text.Json.Serialization.JsonInclude] public int Id { get; internal set; }
    [System.Text.Json.Serialization.JsonInclude] public int Team { get; internal set; }
    public int Revision, Target = -1, Decisions, AiLevel = 1, Cargo;
    public RetreatPolicy RetreatPolicy;
    public int ServiceBay=-1;
    public int MiningRally=-1;
    public float RetreatThreshold=>RetreatPolicy switch { RetreatPolicy.Cautious=>.45f, RetreatPolicy.Aggressive=>.15f, _=>.25f };
    public float HarvestRadius = 11;
    public Kind Kind;
    public Faction Faction;
    public float DisabledUntil;
    public float LastDecisionAt=-1;
    [System.Text.Json.Serialization.JsonIgnore] public float LastVisualShotAt=float.NegativeInfinity;
    [System.Text.Json.Serialization.JsonIgnore] public float LastVisualRepairAt=float.NegativeInfinity;
    [System.Text.Json.Serialization.JsonIgnore] public float LastVisualHarvestAt=float.NegativeInfinity;
    [System.Text.Json.Serialization.JsonIgnore] public float LastVisualDeliveryAt=float.NegativeInfinity;
    [System.Text.Json.Serialization.JsonIgnore] public float SchedulingStartedAt;
    public Vector2 Position, Goal, Rally, Facing = Vector2.Right;
    // Original player area goal, separate from the assigned slot. Null for old/queued/AI orders.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public Vector2? FormationAnchor;
    // Continuous blocked seconds near the area goal; reset by replacement orders, saved and hashed.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float FormationWait;
    public float Deployed, PhotonCharge;
    // -1 means no target; office revision 7 reserves -(office ID + 1) for scenery charge targets.
    public int PrismTarget=-1;
    public float BraceTimer;
    public Vector2 BracePosition;
    public float SignalCharge;
    public float PulseUntil;
    public int PulseSource=-1;
    public Vector2 PulseCenter;
    public float Hp, Cooldown, LockUntil, LastRequest = -100, Construction, RepathAt;
    // Revision 31: a ground vehicle's share of its full speed, 0 when stopped or turning in place and 1 once it has
    // run up. Saved so a restored drive resumes at the same pace; hashed only under VehicleTurning.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float Throttle;
    // A strike fighter releases on a pass and keeps flying: the heading it will leave on and how long that
    // run lasts. Deterministic (a heading, not a random spread), so a replay agrees.
    // Riders inside a lifter: they are out of `Units`, so nothing in the world can see, target or damage
    // them until they are unloaded.
    public List<Unit> Passengers = new();
    public float PassUntil;
    public Vector2 PassHeading = Vector2.Right;
    public bool RepairEnabled;
    public bool ResumeGroundAdvance;
    // When a fallen-back unit that is waiting to heal has waited long enough. A unit that cannot be
    // healed because the team has no credits, and that never becomes healthy enough to be released,
    // otherwise sits at its own core for the rest of the match: measured over 21 automated matches
    // this froze four of them completely, with every mobile unit of both sides on retreat and no
    // damage, movement or production for over twenty minutes.
    public float RetreatUntil;
    // Player guard anchors survive a local reaction and save/restore (revision 23).
    // Revision 24 veterancy: the build value of everything this unit has destroyed.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float Experience;
    // Revision 24: the producer's current job is paused; progress is kept and nothing is refunded.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool ProductionHeld;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool Guarding;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public Vector2 GuardOrigin;
    // Fixed response origin and expiry survive save/replay; only local-alert rules own them.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    public float AlertUntil;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    public Vector2 AlertOrigin;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    public bool AlertReturning;
    [System.Text.Json.Serialization.JsonIgnore]
    public UnitAction CurrentAction { get; internal set; } = UnitAction.Hold;
    // Wire names remain stable for snapshots, model protocols and historical replays.
    [System.Text.Json.Serialization.JsonInclude] public string Action
    {
        get => UnitActions.ToWire(CurrentAction);
        internal set => CurrentAction = UnitActions.TryParse(value,out var action)
            ? action : throw new System.ArgumentException("Unknown unit action: "+value);
    }
    public string Reason = "Awaiting local AI orders", Source = "Pending";
    public List<Vector2> Path = new();
    public List<Production> Queue = new();
    // Shift-queued player orders, executed in order as each one finishes. Bounded, saved with the unit,
    // and only ever written by the player: local AI and model orders replace the current action instead.
    public List<QueuedOrder> Orders = new();
    /// <summary>Balance era of the world this unit belongs to (0, or FactionRoster.Era35 under revision 35). Not
    /// saved with the unit: Spawn and Restore set it from the world's rules, so a unit can never mix eras.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int BalanceEra;
    [System.Text.Json.Serialization.JsonIgnore] public UnitVariant Variant=>FactionRoster.Get(Faction,Kind,BalanceEra);
    public bool Building => Variant.Movement==MovementClass.Static;
    public CombatLayer Layer => Variant.Economy.Layer;
    public bool Seaborne => Variant.Movement==MovementClass.Sea;
    public bool Airborne => Variant.Movement==MovementClass.Air;
    public bool Armed => Variant.Economy.Targets!=CombatLayer.None;
    public bool Ready => Alive && Construction <= 0;
    public float MaxHp => Variant.Health;
    public float Speed => Variant.Speed;
    public float Range => Variant.Range;
    public float MinRange => Variant.MinRange;
    public bool Alive => Hp > 0;
    public string Name => Factions.UnitName(Kind,Faction);
}
/// <summary>运行中的生产队列条目，由经济更新推进。</summary>
public sealed class Production(Kind kind) { public Kind Kind = kind; public float Remaining = Content.Get(kind).Seconds; }
/// <summary>尚未执行的单位命令，按保存顺序消费。</summary>
public sealed class QueuedOrder(string action,int target,Vector2 goal) { public string Action = action; public int Target = target; public Vector2 Goal = goal; }
