using Godot;

namespace SignalFront;

// Three ore grades. Every deposit used to be worth exactly 8,000, so a map held 32,000-64,000 in total while a
// ten-minute two-sided match mines about that much, and nothing on screen told a rich field from a poor one.
public enum OreGrade { Poor, Standard, Rich }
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
public sealed class Economy { public Faction Faction; public float SupportReadyAt=90; public float MissileThreatUntil;
    // Superweapon charge, owned by the conduit: StormCharge counts up while it stands powered, StormConduit
    // names the building the charge belongs to, and StormChargedAt is when it last completed (the computer
    // waits a moment after that before it calls the storm).
    public float StormCharge; public int StormConduit=-1; public float StormChargedAt=-1;
    public float NukeCharge; public int NukeSilo=-1; public float NukeChargedAt=-1;
    public float ChronoCharge; public int ChronoChamber=-1; public float ChronoChargedAt=-1;
    public float FieldCharge; public int FieldEmitter=-1; public float FieldChargedAt=-1; public float Credits = 1200; public int Earned, Spent, Produced; public int DefaultAi = 1; }
public sealed record Shot(Vector2 From, Vector2 To, bool Heal, float At, bool FromAir=false, bool ToAir=false, bool Photon=false, bool PhotonLink=false, Kind? SourceKind=null,Faction SourceFaction=Faction.Legacy);
