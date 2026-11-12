// EconomySnapshot.cs — 在经济运行态和独立存档值之间复制资源与生产状态。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：Capture、Restore。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;

/// <summary>在经济运行态和独立存档值之间复制资源与生产状态。</summary>
public sealed class EconomySnapshot
{
    public Faction Faction;
    public float SupportReadyAt=90;
    public float MissileThreatUntil;
    public float StormCharge;
    public int StormConduit=-1;
    public float StormChargedAt=-1;
    public float NukeCharge;
    public int NukeSilo=-1;
    public float NukeChargedAt=-1;
    public float ChronoCharge;
    public int ChronoChamber=-1;
    public float ChronoChargedAt=-1;
    public float FieldCharge;
    public int FieldEmitter=-1;
    public float FieldChargedAt=-1;
    public float Credits = 1200;
    public int Earned;
    // After-action counters (0.13.0); omitted when zero so earlier saves and replay start snapshots are unchanged.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public int Lost;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public int Destroyed;
    public int Spent;
    public int Produced;
    public int DefaultAi = 1;
    // Absent before revision 24 sidebar construction: both lanes restore empty.
    public int[]? LaneKind;
    public float[]? LaneRemaining;

    public static EconomySnapshot Capture(Economy economy) => new()
    {
        Faction=economy.Faction,
        SupportReadyAt=economy.SupportReadyAt,
        MissileThreatUntil=economy.MissileThreatUntil,
        StormCharge=economy.StormCharge,
        StormConduit=economy.StormConduit,
        StormChargedAt=economy.StormChargedAt,
        NukeCharge=economy.NukeCharge,
        NukeSilo=economy.NukeSilo,
        NukeChargedAt=economy.NukeChargedAt,
        ChronoCharge=economy.ChronoCharge,
        ChronoChamber=economy.ChronoChamber,
        ChronoChargedAt=economy.ChronoChargedAt,
        FieldCharge=economy.FieldCharge,
        FieldEmitter=economy.FieldEmitter,
        FieldChargedAt=economy.FieldChargedAt,
        Credits=economy.Credits,
        Earned=economy.Earned,
        Lost=economy.Lost,
        Destroyed=economy.Destroyed,
        Spent=economy.Spent,
        Produced=economy.Produced,
        DefaultAi=economy.DefaultAi,
        LaneKind=(int[])economy.LaneKind.Clone(),
        LaneRemaining=(float[])economy.LaneRemaining.Clone(),
    };

    public Economy Restore() => new()
    {
        Faction=Faction,
        SupportReadyAt=SupportReadyAt,
        MissileThreatUntil=MissileThreatUntil,
        StormCharge=StormCharge,
        StormConduit=StormConduit,
        StormChargedAt=StormChargedAt,
        NukeCharge=NukeCharge,
        NukeSilo=NukeSilo,
        NukeChargedAt=NukeChargedAt,
        ChronoCharge=ChronoCharge,
        ChronoChamber=ChronoChamber,
        ChronoChargedAt=ChronoChargedAt,
        FieldCharge=FieldCharge,
        FieldEmitter=FieldEmitter,
        FieldChargedAt=FieldChargedAt,
        Credits=Credits,
        Earned=Earned,
        Lost=Lost,
        Destroyed=Destroyed,
        Spent=Spent,
        Produced=Produced,
        DefaultAi=DefaultAi,
        LaneKind=LaneKind is {Length:2}?(int[])LaneKind.Clone():new[]{-1,-1},
        LaneRemaining=LaneRemaining is {Length:2}?(float[])LaneRemaining.Clone():new float[2],
    };
}
