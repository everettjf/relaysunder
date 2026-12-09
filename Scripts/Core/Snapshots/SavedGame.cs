// SavedGame.cs — 定义版本化存档及寻路、矿石记忆等配套数据。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：SavedGame、SavedPathRequest、OreMemory。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
/// <summary>定义版本化存档及寻路、矿石记忆等配套数据。</summary>
public sealed class SavedGame
{
    public int Version=4;
    // Version 10 embeds authored terrain so edited/deleted map files cannot alter a replay.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CustomMap? CustomMap;
    public bool OfficeGarrisonsEnabled;
    public int OfficeRulesRevision=1;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public OfficeVisionSnapshot? OfficeVision;
    public List<OfficeEntry> OfficeAttacks=new();
    public List<OfficeSnapshot> Offices=new();
    public List<OfficeEntry> OfficeEntries=new();
    public List<SavedPathRequest>? PathRequests;
    public int PathBudget;
    // Null in records made before the movement mode was saved: those keep following the viewer's setting.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? EightWayRoutes;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ModernControls;
    // Opt-in movement recovery; older saves omit it and retain their exact routes.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool SurfaceMovementRecovery;
    // Opt-in body spacing for infantry/harvesters/medics; older saves omit it and keep the 0.7 cell rule.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool SoftBodySpacing;
    // Opt-in shaped footprints with lanes between structures (0.11); older saves omit it and keep square footprints.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ShapedFootprints;
    public bool WideVehicleSpacing;
    // Opt-in 0.13.0 rule set (revision 35: infantry crush and later additions); older saves omit it.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool CombinedArms;
    // Rules opponent's territorial opening in a Standard or Relaxed quick match.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool TerritorialOpening;
    // The quick-skirmish computer's personality (RuleSet value); zero (Balanced) is omitted, as in every older save.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int OpponentStyle;
    // Revision 26 tech sites; absent in older records, which never place any.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<SavedTechSite>? TechSites;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool TechSitesPlaced;
    // Revision 27 bonus crates; absent in older records.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<SavedCrate>? Crates;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int CratesSpawned;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int NextCrateTick;
    // Revision 29 bridges and the units ordered to fire on them; absent in older records.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<SavedBridge>? Bridges;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool BridgesPlaced;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<SavedBridgeAttack>? BridgeAttacks;
    // A campaign mission: its full definition and progress, so a save plays on without the mission files.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SavedMission? Mission;
    public ParticipantConfig[]? Participants;
    public List<ParticipantStrategy> ModelStrategies=new();
    public List<ParticipantModelUsage> ModelUsage=new();
    public bool SharedAllianceVision;
    public ParticipantMap Battlefield;
    public int ParticipantRulesRevision; // Missing in archived records means revision 0.
    public float[]? ParticipantDirectorTimes;
    // Absent in versions 1–7: preserve the original authored atlas, including scenery collisions.
    public int AtlasLayoutRevision=1;
    public bool ExpandedMap;
    public bool ExpandingBuildArea;
    public bool WideConstructionArea;
    public bool VehicleFootprints;
    public bool PrismTechnology;
    public bool FastProduction;
    public bool DefensiveSuppressionBudget;
    public bool StationaryArmorEnabled;
    public bool ActualStationaryArmor;
    public bool AdaptiveParticipantLayout;
    public int MapIndex;
    public OpponentDifficulty Difficulty=OpponentDifficulty.Standard;
    public string Model="qwen2.5:7b";
    public bool Tactical=true,ComputerEnabled=true,RelayContested;
    public float Gap=1,Time,DirectorAt,RelayProgress;
    // Absolute simulation times. Restoring between two defense scans must preserve their phase.
    public float NextPlayerDefenseAt,NextBaseDefenseAt;
    public int Applied,RelayOwner=-1,RelayCapturing=-1;
    public List<UnitSnapshot> Units=new();
    public List<Ore> Ores=new();
    public List<Shell> Shells=new();
    public List<SupportStrike> Supports=new();
    public List<StormStrike> Storms=new();
    public List<RadiationZone> Radiation=new();
    public List<ChronoShift> ChronoShifts=new();
    public List<FieldZone> Fields=new();
    public EconomySnapshot[] Teams=Array.Empty<EconomySnapshot>();
    public List<Vector2> Rocks=new();
    public bool[] Explored=Array.Empty<bool>();
    public List<OreMemory> Memory=new();
}
/// <summary>存档中的待处理路径请求，恢复时重建寻路队列。</summary>
// Retained: a revision-24 refresh that keeps walking its current route while it waits.
public sealed record SavedTechSite(int Id,int Kind,float X,float Y,int Owner);
/// <summary>存档中的奖励箱；Kind 为 CrateKind 数值。</summary>
public sealed record SavedCrate(int Id,int Kind,float X,float Y);
/// <summary>存档中的桥：Deck 为桥面格坐标的 x,y 交替序列。</summary>
public sealed record SavedBridge(int Id,int[] Deck,int AX,int AY,int BX,int BY,float MaxHp,float Hp);
/// <summary>存档中受命攻击桥梁的单位。</summary>
public sealed record SavedBridgeAttack(int UnitId,int BridgeId);
/// <summary>存档中的任务：定义、各目标状态（ObjectiveState 数值）、已显示目标、已触发的触发器与标签单位。</summary>
public sealed record SavedMission(MissionDefinition Definition,Dictionary<string,int> States,string[] Revealed,string[] Fired,Dictionary<string,int[]> Tags,float StartedAt);
public sealed record SavedPathRequest(int Id,int? X,int? Y,bool Retained=false);
/// <summary>存档中的已知矿藏信息，用于恢复参与者观察。</summary>
public sealed record OreMemory(int Team,int Id,int Amount);
