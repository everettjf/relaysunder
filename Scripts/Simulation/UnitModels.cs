using Godot;
using System.Collections.Generic;

namespace SignalFront;

public enum Kind { Infantry, Tank, Medic, Base, Harvester, PowerPlant, Refinery, Barracks, Factory, Turret, Rocket, Artillery, DroneBay, Wisp, Sentinel, Hornet, PhotonArray, Kestrel, Atlas, Aegis, Shipyard, Tidebreaker, StormConduit, MissileSilo, ChronoChamber, FieldEmitter, Skyhammer, Marauder, Lifter, SignalSpire, PrismTank }
public enum RetreatPolicy { Balanced, Cautious, Aggressive }
public sealed class Unit
{
    [System.Text.Json.Serialization.JsonInclude] public int Id { get; internal set; }
    [System.Text.Json.Serialization.JsonInclude] public int Team { get; internal set; }
    public int Revision, Target = -1, Decisions, AiLevel = 1, Cargo;
    public RetreatPolicy RetreatPolicy;
    public int ServiceBay=-1;
    public int MiningRally=-1;
    public float RetreatThreshold=>RetreatPolicy switch { RetreatPolicy.Cautious=>.45f, RetreatPolicy.Aggressive=>.15f, _=>.25f };
    public float HarvestRadius = 11;
    public Kind Kind;
    public Faction Faction;
    public float DisabledUntil;
    public float LastDecisionAt=-1;
    [System.Text.Json.Serialization.JsonIgnore] public float LastVisualShotAt=float.NegativeInfinity;
    [System.Text.Json.Serialization.JsonIgnore] public float LastVisualRepairAt=float.NegativeInfinity;
    [System.Text.Json.Serialization.JsonIgnore] public float LastVisualHarvestAt=float.NegativeInfinity;
    [System.Text.Json.Serialization.JsonIgnore] public float LastVisualDeliveryAt=float.NegativeInfinity;
    [System.Text.Json.Serialization.JsonIgnore] public float SchedulingStartedAt;
    public Vector2 Position, Goal, Rally, Facing = Vector2.Right;
    public float Deployed, PhotonCharge;
    public int PrismTarget=-1;
    public float BraceTimer;
    public Vector2 BracePosition;
    public float SignalCharge;
    public float PulseUntil;
    public int PulseSource=-1;
    public Vector2 PulseCenter;
    public float Hp, Cooldown, LockUntil, LastRequest = -100, Construction, RepathAt;
    // A strike fighter releases on a pass and keeps flying: the heading it will leave on and how long that
    // run lasts. Deterministic (a heading, not a random spread), so a replay agrees.
    // Riders inside a lifter: they are out of `Units`, so nothing in the world can see, target or damage
    // them until they are unloaded.
    public List<Unit> Passengers = new();
    public float PassUntil;
    public Vector2 PassHeading = Vector2.Right;
    public bool RepairEnabled;
    public bool ResumeGroundAdvance;
    // When a fallen-back unit that is waiting to heal has waited long enough. A unit that cannot be
    // healed because the team has no credits, and that never becomes healthy enough to be released,
    // otherwise sits at its own core for the rest of the match: measured over 21 automated matches
    // this froze four of them completely, with every mobile unit of both sides on retreat and no
    // damage, movement or production for over twenty minutes.
    public float RetreatUntil;
    [System.Text.Json.Serialization.JsonIgnore]
    public UnitAction CurrentAction { get; internal set; } = UnitAction.Hold;
    // Wire names remain stable for snapshots, model protocols and historical replays.
    [System.Text.Json.Serialization.JsonInclude] public string Action
    {
        get => UnitActions.ToWire(CurrentAction);
        internal set => CurrentAction = UnitActions.TryParse(value,out var action)
            ? action : throw new System.ArgumentException("Unknown unit action: "+value);
    }
    public string Reason = "Awaiting local AI orders", Source = "Pending";
    public List<Vector2> Path = new();
    public List<Production> Queue = new();
    // Shift-queued player orders, executed in order as each one finishes. Bounded, saved with the unit,
    // and only ever written by the player: local AI and model orders replace the current action instead.
    public List<QueuedOrder> Orders = new();
    [System.Text.Json.Serialization.JsonIgnore] public UnitVariant Variant=>FactionRoster.Get(Faction,Kind);
    public bool Building => Variant.Movement==MovementClass.Static;
    public CombatLayer Layer => Variant.Economy.Layer;
    public bool Seaborne => Variant.Movement==MovementClass.Sea;
    public bool Airborne => Variant.Movement==MovementClass.Air;
    public bool Armed => Variant.Economy.Targets!=CombatLayer.None;
    public bool Ready => Alive && Construction <= 0;
    public float MaxHp => Variant.Health;
    public float Speed => Variant.Speed;
    public float Range => Variant.Range;
    public float MinRange => Variant.MinRange;
    public bool Alive => Hp > 0;
    public string Name => Factions.UnitName(Kind,Faction);
}
public sealed class Production(Kind kind) { public Kind Kind = kind; public float Remaining = Content.Get(kind).Seconds; }
public sealed class QueuedOrder(string action,int target,Vector2 goal) { public string Action = action; public int Target = target; public Vector2 Goal = goal; }
