// EconomyModels.cs — 定义矿藏、经济与射击事件的运行态数据。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：OreGrade、Ore、Economy、Shot。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;

namespace SignalFront;

// Three ore grades. Every deposit used to be worth exactly 8,000, so a map held 32,000-64,000 in total while a
// ten-minute two-sided match mines about that much, and nothing on screen told a rich field from a poor one.
public enum OreGrade { Poor, Standard, Rich }
/// <summary>可开采矿藏的运行状态，矿量与位置随存档保存。</summary>
public sealed class Ore(int id, Vector2 position)
{
    // Poor is 6,000 rather than 4,000 and rich 15,000 rather than 14,000, because the ore check requires every
    // map's graded total to be at least what it held when all deposits were 8,000. With a standard deposit fixed
    // at 8,000 (the whole mining baseline is calibrated against it), a poor one worth half of standard would let
    // the eight-deposit map lose ore. Standard stays 8,000 so the home field is unchanged.
    public const int PoorAmount=6000,StandardAmount=8000,RichAmount=15000;
    public int Id=id;
    public Vector2 Position=position;
    public float FieldRadius; // Zero in archived saves: retains the original compact deposit.
    public OreGrade Grade=OreGrade.Standard;
    public int Amount=StandardAmount;
}
/// <summary>一个所属方的可变经济状态，由模拟规则统一更新。</summary>
public sealed class Economy { public Faction Faction; public float SupportReadyAt=90; public float MissileThreatUntil;
    // Superweapon charge, owned by the conduit: StormCharge counts up while it stands powered, StormConduit
    // names the building the charge belongs to, and StormChargedAt is when it last completed (the computer
    // waits a moment after that before it calls the storm).
    public float StormCharge; public int StormConduit=-1; public float StormChargedAt=-1;
    public float NukeCharge; public int NukeSilo=-1; public float NukeChargedAt=-1;
    public float ChronoCharge; public int ChronoChamber=-1; public float ChronoChargedAt=-1;
    public float FieldCharge; public int FieldEmitter=-1; public float FieldChargedAt=-1; public float Credits = 1200; public int Earned, Spent, Produced; public int DefaultAi = 1;
    // After-action counters (0.13.0): units and structures this side lost and destroyed, walls excluded. Observational
    // only: never read by a rule and not part of the world hash. Zero is omitted here and in EconomySnapshot (the two share one wire contract), so older saves are unchanged.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public int Lost;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] public int Destroyed;
    // Revision 24 sidebar construction: lane 0 builds structures, lane 1 defenses. -1 is an empty lane; a lane
    // whose remaining time reaches zero holds a paid, finished structure until it is placed or cancelled.
    public int[] LaneKind = { -1, -1 }; public float[] LaneRemaining = { 0, 0 }; }
/// <summary>一次射击的观察事件，供表现层生成反馈。</summary>
// Office identity and slot are immutable launch facts, not a query of today's crew.
// These short-lived visual events are not combat state or persisted snapshot data.
public sealed record Shot(Vector2 From, Vector2 To, bool Heal, float At, bool FromAir=false, bool ToAir=false, bool Photon=false, bool PhotonLink=false, Kind? SourceKind=null,Faction SourceFaction=Faction.Legacy,int SourceOfficeId=0,int SourceOfficeSlot=0,Faction? TargetFaction=null);
