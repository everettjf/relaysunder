namespace SignalFront;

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
    public int Spent;
    public int Produced;
    public int DefaultAi = 1;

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
        Spent=economy.Spent,
        Produced=economy.Produced,
        DefaultAi=economy.DefaultAi,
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
        Spent=Spent,
        Produced=Produced,
        DefaultAi=DefaultAi,
    };
}
