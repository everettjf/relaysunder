// RuleCapabilities.cs — 将历史规则 revision 映射到具名能力开关。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：RuleCapabilities、Simulation。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;

// Historical rule gates: never upgrade an archived world while interpreting its inputs.
internal readonly record struct RuleCapabilities(int Revision)
{
    public bool RadialConstruction => Revision >= 1;
    public bool ParticipantDirector => Revision >= 2;
    public bool SignalTechnology => Revision >= 3;
    public bool EarlierNavalPlanning => Revision >= 4;
    public bool EarlyNavalPatrol => Revision >= 5;
    public bool CounterVehicleProduction => Revision >= 6;
    public bool SiegeBudget => Revision >= 7;
    public bool ResonanceFocus => Revision >= 8;
    public bool DefensiveSignalTargeting => Revision >= 9;
    public bool TankSkirmish => Revision >= 10;
    public bool FactionShells => Revision >= 11;
    public bool PrecisionSiege => Revision >= 12;
    public bool ArtilleryPulse => Revision >= 13;
    public bool OrbitFire => Revision >= 14;
    public bool Fragmentation => Revision >= 15;
    public bool AirFocus => Revision >= 16;
    public bool AirFormation => Revision >= 17;
    public bool RepairLinks => Revision >= 18;
    public bool MobileRepair => Revision >= 19;
    public bool EngineeringReset => Revision >= 20;
    public bool ProductionSpacing => Revision >= 21;
    public bool LocalCounterattack => Revision >= 22;
    public bool BattleUsability => Revision >= 23;
    // Units keep their route while a periodic refresh waits for search budget, and refresh timers are spread
    // across the group so a whole army does not re-plan (and stop) on the same tick.
    public bool ResponsiveMovement => Revision >= 24;
    // Structures can be built in the sidebar and placed when ready (the classic flow) besides on-site building.
    public bool ReadyStructures => Revision >= 24;
    // Units gain rank from the value of what they destroy: veteran and elite hit harder and take less damage.
    public bool Veterancy => Revision >= 24;
    // A producer's queue can be put on hold and resumed without losing progress.
    public bool ProductionHold => Revision >= 24;
}

// 本分文件负责：将历史规则 revision 映射到具名能力开关；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal RuleCapabilities Rules => new(ParticipantRulesRevision);
}
