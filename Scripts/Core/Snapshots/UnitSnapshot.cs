using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace SignalFront;

// Versioned wire state. Conversion owns every mutable object, including transport cargo.
public sealed class UnitSnapshot
{
    public int Id;
    public int Team;
    public int Revision;
    public int Target = -1;
    public int Decisions;
    public int AiLevel = 1;
    public int Cargo;
    public RetreatPolicy RetreatPolicy;
    public int ServiceBay=-1;
    public int MiningRally=-1;
    public float HarvestRadius = 11;
    public Kind Kind;
    public Faction Faction;
    public float DisabledUntil;
    public float LastDecisionAt=-1;
    public Vector2 Position;
    public Vector2 Goal;
    public Vector2 Rally;
    public Vector2 Facing = Vector2.Right;
    public float Deployed;
    public float PhotonCharge;
    public int PrismTarget=-1;
    public float BraceTimer;
    public Vector2 BracePosition;
    public float SignalCharge;
    public float PulseUntil;
    public int PulseSource=-1;
    public Vector2 PulseCenter;
    public float Hp;
    public float Cooldown;
    public float LockUntil;
    public float LastRequest = -100;
    public float Construction;
    public float RepathAt;
    public List<UnitSnapshot> Passengers = new();
    public float PassUntil;
    public Vector2 PassHeading = Vector2.Right;
    public bool RepairEnabled;
    public bool ResumeGroundAdvance;
    public float RetreatUntil;
    public string Action = "hold";
    public string Reason = "Awaiting local AI orders";
    public string Source = "Pending";
    public List<Vector2> Path = new();
    public List<ProductionSnapshot> Queue = new();
    public List<QueuedOrderSnapshot> Orders = new();

    [JsonIgnore] public bool Alive => Hp > 0;
    [JsonIgnore] public bool Airborne => FactionRoster.Get(Faction,Kind).Movement == MovementClass.Air;
    [JsonIgnore] public bool Seaborne => FactionRoster.Get(Faction,Kind).Movement == MovementClass.Sea;

    public static UnitSnapshot Capture(Unit unit) => new()
    {
        Id=unit.Id,
        Team=unit.Team,
        Revision=unit.Revision,
        Target=unit.Target,
        Decisions=unit.Decisions,
        AiLevel=unit.AiLevel,
        Cargo=unit.Cargo,
        RetreatPolicy=unit.RetreatPolicy,
        ServiceBay=unit.ServiceBay,
        MiningRally=unit.MiningRally,
        HarvestRadius=unit.HarvestRadius,
        Kind=unit.Kind,
        Faction=unit.Faction,
        DisabledUntil=unit.DisabledUntil,
        LastDecisionAt=unit.LastDecisionAt,
        Position=unit.Position,
        Goal=unit.Goal,
        Rally=unit.Rally,
        Facing=unit.Facing,
        Deployed=unit.Deployed,
        PhotonCharge=unit.PhotonCharge,
        PrismTarget=unit.PrismTarget,
        BraceTimer=unit.BraceTimer,
        BracePosition=unit.BracePosition,
        SignalCharge=unit.SignalCharge,
        PulseUntil=unit.PulseUntil,
        PulseSource=unit.PulseSource,
        PulseCenter=unit.PulseCenter,
        Hp=unit.Hp,
        Cooldown=unit.Cooldown,
        LockUntil=unit.LockUntil,
        LastRequest=unit.LastRequest,
        Construction=unit.Construction,
        RepathAt=unit.RepathAt,
        Passengers=unit.Passengers.Select(Capture).ToList(),
        PassUntil=unit.PassUntil,
        PassHeading=unit.PassHeading,
        RepairEnabled=unit.RepairEnabled,
        ResumeGroundAdvance=unit.ResumeGroundAdvance,
        RetreatUntil=unit.RetreatUntil,
        Action=unit.Action,
        Reason=unit.Reason,
        Source=unit.Source,
        Path=unit.Path.ToList(),
        Queue=unit.Queue.Select(p => new ProductionSnapshot(p.Kind) { Remaining=p.Remaining }).ToList(),
        Orders=unit.Orders.Select(o => new QueuedOrderSnapshot { Action=o.Action, Target=o.Target, Goal=o.Goal }).ToList(),
    };

    public Unit Restore() => new()
    {
        Id=Id,
        Team=Team,
        Revision=Revision,
        Target=Target,
        Decisions=Decisions,
        AiLevel=AiLevel,
        Cargo=Cargo,
        RetreatPolicy=RetreatPolicy,
        ServiceBay=ServiceBay,
        MiningRally=MiningRally,
        HarvestRadius=HarvestRadius,
        Kind=Kind,
        Faction=Faction,
        DisabledUntil=DisabledUntil,
        LastDecisionAt=LastDecisionAt,
        Position=Position,
        Goal=Goal,
        Rally=Rally,
        Facing=Facing,
        Deployed=Deployed,
        PhotonCharge=PhotonCharge,
        PrismTarget=PrismTarget,
        BraceTimer=BraceTimer,
        BracePosition=BracePosition,
        SignalCharge=SignalCharge,
        PulseUntil=PulseUntil,
        PulseSource=PulseSource,
        PulseCenter=PulseCenter,
        Hp=Hp,
        Cooldown=Cooldown,
        LockUntil=LockUntil,
        LastRequest=LastRequest,
        Construction=Construction,
        RepathAt=RepathAt,
        Passengers=Passengers.Select(p => p.Restore()).ToList(),
        PassUntil=PassUntil,
        PassHeading=PassHeading,
        RepairEnabled=RepairEnabled,
        ResumeGroundAdvance=ResumeGroundAdvance,
        RetreatUntil=RetreatUntil,
        Action=Action,
        Reason=Reason,
        Source=Source,
        Path=Path.ToList(),
        Queue=Queue.Select(p => new Production(p.Kind) { Remaining=p.Remaining }).ToList(),
        Orders=Orders.Select(o => new QueuedOrder(o.Action,o.Target,o.Goal)).ToList(),
    };
}

public sealed class ProductionSnapshot(Kind kind)
{
    public Kind Kind=kind;
    public float Remaining=Content.Get(kind).Seconds;
}

public sealed class QueuedOrderSnapshot
{
    public string Action="hold";
    public int Target=-1;
    public Vector2 Goal;
}
