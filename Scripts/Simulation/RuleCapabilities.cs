// RuleCapabilities.cs — 将历史规则 revision 映射到具名能力开关。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：RuleCapabilities、Simulation。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

namespace SignalFront;

// Historical rule gates: never upgrade an archived world while interpreting its inputs.
// ModernControls opts a quick skirmish (which predates participant revisions) into the player-facing rules added
// since revision 21 (controls, movement, construction, veterancy, radar, ore regrowth, focused attacks, vehicle
// turning and structure footprints); the computer's AI,
// economy-planning and technology revisions keep the world's own number.
internal readonly record struct RuleCapabilities(int Revision,bool ModernControls=false,bool SurfaceMovementRecovery=false,bool SoftBodySpacing=false,bool ShapedFootprintLanes=false,bool WideVehicleSpacingOptIn=false,bool CombinedArmsOptIn=false)
{
    // Rectangular and L-shaped footprints with a lane between structures (StructureFootprints.cs); an opt-in persisted
    // with the world like SoftBodySpacing, and only meaningful on top of StructureFootprints.
    public bool ShapedFootprints => ShapedFootprintLanes && StructureFootprints;
    // An independently persisted opt-in keeps pre-existing ModernControls replays unchanged.
    public bool SurfaceRecovery => SurfaceMovementRecovery;
    // Production skirmishes and campaigns share the improved ground traffic. The earlier participant
    // revision still runs the original recovery fixtures with their historical waypoint and yield rules.
    public bool GroundTraffic => SurfaceRecovery && (Revision >= 35 || ModernControls);
    // Infantry, harvesters and medics keep most of their body clear of vehicles (see Crowding.SoftSpacing).
    public bool BodySpacing => SoftBodySpacing;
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
    public bool ProductionSpacing => Revision >= 21 || ModernControls;
    public bool LocalCounterattack => Revision >= 22 || ModernControls;
    public bool BattleUsability => Revision >= 23 || ModernControls;
    // Units keep their route while a periodic refresh waits for search budget, and refresh timers are spread
    // across the group so a whole army does not re-plan (and stop) on the same tick.
    public bool ResponsiveMovement => Revision >= 24 || ModernControls;
    // Structures can be built in the sidebar and placed when ready (the classic flow) besides on-site building.
    public bool ReadyStructures => Revision >= 24 || ModernControls;
    // Units gain rank from the value of what they destroy: veteran and elite hit harder and take less damage.
    public bool Veterancy => Revision >= 24 || ModernControls;
    // A producer's queue can be put on hold and resumed without losing progress.
    public bool ProductionHold => Revision >= 24 || ModernControls;
    // Revision 25: a powered radar station is needed for the player's battlefield map, and ore regrows.
    public bool RadarStation => Revision >= 25 || ModernControls;
    public bool OreRegrowth => Revision >= 25 || ModernControls;
    // Revision 26: engineers capture structures and the map's neutral tech sites (oil derrick, field hospital).
    public bool Engineers => Revision >= 26 || ModernControls;
    // Revision 27: bonus crates drop on open ground and pay out to the first ground unit that reaches them.
    public bool BonusCrates => Revision >= 27 || ModernControls;
    // Revision 28: wall segments block ground movement; computer forces breach walls that block their route.
    public bool Walls => Revision >= 28 || ModernControls;
    // Revision 29: destructible bridges over narrow water channels, repaired by engineers.
    public bool Bridges => Revision >= 29 || ModernControls;
    // Revision 30 (the classic command feel). A player's explicit attack order stays on its target: the unit keeps
    // closing in and only shoots other enemies in passing, and Ctrl/Cmd lets it fire on own or allied units and
    // lets siege units shell a point on the ground (UnitAction.AttackGround).
    public bool FocusedAttack => Revision >= 30 || ModernControls;
    // Placing a structure re-plans only the routes that run through its cells; everyone else keeps walking.
    public bool LocalPlacementRepath => Revision >= 30 || ModernControls;
    // A Shift-queued order follows an attack-move once it reaches its destination with no enemy in range.
    public bool QueuedAdvance => Revision >= 30 || ModernControls;
    // Revision 31 (the classic movement feel). Ground vehicles turn at a limited rate, turning in place before a
    // sharp change of heading, and run up to speed over a short ramp; infantry still turns on the spot.
    public bool VehicleTurning => Revision >= 31 || ModernControls;
    // A route planned around parked hulls is straightened like any other, so a player's vehicles drive diagonals
    // instead of staircases.
    public bool StraightRoutes => Revision >= 31 || ModernControls;
    // Ground speed is the same in every direction: a diagonal leg is no longer slowed to the time of its staircase.
    public bool EuclideanSpeed => Revision >= 31 || ModernControls;
    // Structures block every cell of their footprint (Content.Footprint) rather than their centre cell only; exits,
    // deliveries and placement are measured from the footprint's edge.
    public bool StructureFootprints => Revision >= 31 || ModernControls;
    // Revision 32: the per-tick path budget grows with the queue (SimulationPathfinding.TickRepathBudget), so a
    // large army re-planning on the move is served in a few ticks instead of waiting up to a second and a half
    // behind a fixed eight. The budget is a function of world state alone, so replays stay deterministic.
    public bool ScaledRepathBudget => Revision >= 32 || ModernControls;
    // Revision 33: once relay overtime starts no core can be repaired (Relay.cs). Self-repair at 10 per second plus a
    // repair vehicle outran the 16-per-second bombardment, so a side with credits could hold a stalemate to the cap.
    // Quick skirmishes carry no participant revision; the shaped-footprint opt-in marks worlds started from the same
    // release (0.11.0), so it doubles as their era marker and earlier saves and replays keep repairing.
    public bool OvertimeRepairLock => Revision >= 33 || ShapedFootprintLanes;
    // Revision 34: stopped ground combat vehicles keep 2.1 cells between centres (Crowding.BodyRadius). Quick skirmishes and
    // campaign missions carry no participant revision, so the world's own persisted opt-in marks them, as with
    // ShapedFootprints; saves and replays from before 0.12.0 load without it and keep 1.7 cells.
    public bool WideVehicleSpacing => Revision >= 34 || WideVehicleSpacingOptIn;
    // Revision 35 (0.13.0): tanks, prism tanks and harvesters crush hostile infantry they drive over (Crush.cs).
    // Quick skirmishes and campaign missions carry no participant revision, so the world's persisted CombinedArms
    // opt-in marks them; saves and replays from before 0.13.0 load without it and infantry is never crushed.
    public bool InfantryCrush => Revision >= 35 || CombinedArmsOptIn;
    // Revision 35: the per-side unit limit grows when fewer sides share the battlefield (Difficulty.cs, ArmyCap):
    // 96 for two sides, 80 for three, 72 for four, 64 for five and six, so the busiest match stays at 384 units,
    // the workload the performance gate measures.
    public bool LargerArmies => Revision >= 35 || CombinedArmsOptIn;
    // Revision 35: a driving harvester squeezes past stopped friendly vehicles instead of being held off them
    // (Crowding.HarvesterPassing); earlier worlds keep the soft spacing that could wedge it in a two-cell lane.
    public bool HarvesterRightOfWay => Revision >= 35 || CombinedArmsOptIn;
    // Revision 35: faction numbers come from the era-35 roster (FactionRoster.Get); units carry the era they spawn in.
    // Revision 35: the Corsair gunboat, a second ship class, can be built at a shipyard.
    public bool Gunboats => Revision >= 35 || CombinedArmsOptIn;
    // Revision 35: equally near construction sites are taken rear-first (SimulationDirector.ComputerBuildCandidates).
    public bool MirroredBuildSites => Revision >= 35 || CombinedArmsOptIn;
    public int BalanceEra => Revision >= 35 || CombinedArmsOptIn ? FactionRoster.Era35 : 0;
}

// 本分文件负责：将历史规则 revision 映射到具名能力开关；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal RuleCapabilities Rules => new(ParticipantRulesRevision,ModernControls,SurfaceMovementRecovery,SoftBodySpacing,ShapedFootprints,WideVehicleSpacing,CombinedArms);
    /// <summary>Quick skirmishes started from this version use the current control and movement rules
    /// (production spacing through revision 24) without adopting the participant AI revisions. Saved and replayed.</summary>
    public bool ModernControls { get; set; }
    /// <summary>Opt-in persisted with the world (saves, replays, hash): the 0.13.0 rule set (revision 35) for worlds
    /// that carry no participant revision. See RuleCapabilities for the capabilities it enables.</summary>
    public bool CombinedArms { get=>combinedArms; set { combinedArms=value; ApplyBalanceEra(); } }
    private bool combinedArms;
    /// <summary>Stamps every unit, passengers included, with the world's balance era. Called after a restore and
    /// by fixtures that switch the rule set of a world that already has units.</summary>
    internal void ApplyBalanceEra()
    {
        int era=Rules.BalanceEra;
        foreach(var unit in Units){unit.BalanceEra=era;foreach(var passenger in unit.Passengers)passenger.BalanceEra=era;}
    }
}
