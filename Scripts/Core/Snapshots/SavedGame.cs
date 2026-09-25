using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
public sealed class SavedGame
{
    public int Version=4;
    public List<SavedPathRequest>? PathRequests;
    public int PathBudget;
    public ParticipantConfig[]? Participants;
    public List<ParticipantStrategy> ModelStrategies=new();
    public List<ParticipantModelUsage> ModelUsage=new();
    public bool SharedAllianceVision;
    public ParticipantMap Battlefield;
    public int ParticipantRulesRevision; // Missing in archived records means revision 0.
    public float[]? ParticipantDirectorTimes;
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
public sealed record SavedPathRequest(int Id,int? X,int? Y);
public sealed record OreMemory(int Team,int Id,int Amount);
