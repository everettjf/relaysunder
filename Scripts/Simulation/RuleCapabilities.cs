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
}

public sealed partial class Simulation
{
    internal RuleCapabilities Rules => new(ParticipantRulesRevision);
}
