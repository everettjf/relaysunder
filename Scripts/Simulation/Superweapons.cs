// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Superweapons.cs — manages charge ownership, strike warnings and lightning pulses.
// Read EconomyModels and docs/SUPERWEAPONS.md before the three power-rule files.
// Casts receive world coordinates on the simulation thread and record accepted input.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public sealed record StormStrike(int Team, int Caster, Vector2 Target, float Activates,
    float Ends, float NextPulse, int Pulses);

public sealed partial class Simulation
{
    public const float StormChargeSeconds = 300, StormBuildUp = 3, StormDuration = 6, StormPulseInterval = 1.5f;
    public const float StormRadius = 6, StormUnitDamage = 120, StormBuildingDamage = 60, StormBlackout = 8;
    public readonly List<StormStrike> Storms = new();

    private Unit? PowerBuilding(int team, Kind kind, bool operational = false)
    {
        foreach (var unit in Units)
            if (unit.Team == team && unit.Kind == kind && unit.Alive &&
                (!operational || OperationalPower(unit) != null))
                return unit;
        return null;
    }

    private Unit? OperationalPower(Unit? building) =>
        building is { Ready: true } && building.DisabledUntil <= Time ? building : null;

    public Unit? StormConduit(int team) => PowerBuilding(team, Kind.StormConduit);
    public Unit? PoweredStormConduit(int team) => PowerBuilding(team, Kind.StormConduit, true);
    public float StormCharge(int team) => Teams[team].StormCharge;
    public bool StormReady(int team) => StormCharge(team) >= StormChargeSeconds &&
        PoweredStormConduit(team) != null && Efficiency(team) >= 1;

    private void TickStormCharge(float dt)
    {
        for (int team = 0; team < Teams.Length; team++)
        {
            var e = Teams[team];
            TickPowerCharge(dt, team, PoweredStormConduit(team), ref e.StormCharge,
                ref e.StormConduit, ref e.StormChargedAt, StormChargeSeconds);
        }
    }

    // Owning structure ID survives saves. A replacement starts a fresh cycle even if the
    // old building was lost and the new one completed between two charge updates.
    private void TickPowerCharge(float dt, int team, Unit? building, ref float charge,
        ref int owner, ref float chargedAt, float fullSeconds)
    {
        int current = building?.Id ?? -1;
        if (owner != current || building == null && charge != 0)
        {
            owner = current;
            charge = 0;
            chargedAt = -1;
        }
        if (charge >= fullSeconds || OperationalPower(building) == null || Efficiency(team) < 1)
            return;
        charge = Math.Min(fullSeconds, charge + dt);
        if (charge == fullSeconds) chargedAt = Time;
    }

    private string? PowerRefusal(int team, Unit? caster, Vector2 target, float charge, float maximum,
        string needsBuilding, string needsPower, string charging, string invalidTarget)
    {
        if (Finished || caster == null) return GameText.T(needsBuilding);
        if (Efficiency(team) < 1) return GameText.T(needsPower);
        if (charge < maximum)
            return GameText.F(charging, Math.Floor(charge * 100 / maximum), Math.Ceiling(maximum - charge));
        return VisiblePowerGround(team, target) ? null : GameText.T(invalidTarget);
    }

    private void RecordPower(Unit source, Vector2 target, string action, string reason)
    {
        if (Recording)
            Replay.Add(new(TickIndex, source.Team, action, source.Id, target.X, target.Y, reason, false));
    }

    public bool CastStorm(int team, Vector2 target, out string message)
    {
        var source = PoweredStormConduit(team);
        var e = Teams[team];
        var refusal = PowerRefusal(team, source, target, e.StormCharge, StormChargeSeconds,
            "Requires an operational storm conduit.", "Restore full power before calling the storm.",
            "Storm charge {0}% / ready in {1}s.", "Storm target must be visible terrain.");
        if (refusal != null) { message = refusal; return false; }

        float first = Time + StormBuildUp;
        Storms.Add(new(team, source!.Id, target, first, first + StormDuration, first, 0));
        e.StormCharge = 0;
        e.StormChargedAt = -1;
        RecordPower(source, target, "storm:0", "Storm");
        message = GameText.T("Storm called. The marked area is struck for six seconds.");
        Notice = team == LocalHumanOwner ? message : GameText.T("Enemy lightning storm called.");
        return true;
    }

    private void TickStorms()
    {
        for (int i = 0; i < Storms.Count;)
        {
            var storm = Storms[i];
            if (Get(storm.Caster) == null || Time >= storm.Ends)
            {
                if (Get(storm.Caster) == null) Notice = GameText.T("Storm interrupted: the conduit was destroyed.");
                Storms.RemoveAt(i);
                continue;
            }
            if (Time >= storm.NextPulse)
            {
                StrikeStorm(storm);
                Storms[i] = storm with { Pulses = storm.Pulses + 1, NextPulse = storm.NextPulse + StormPulseInterval };
            }
            i++;
        }
    }

    private void StrikeStorm(StormStrike storm)
    {
        // Keep the combat cue aligned with the renderer's deterministic pulse marker.
        var endpoint = storm.Target + Vector2.FromAngle((storm.Pulses + 1) * 2.399f) * (StormRadius * .45f);
        Shots.Add(new(endpoint + Vector2.Up * 140, endpoint, false, Time, FromAir: true,
            SourceKind: Kind.StormConduit));
        foreach (var unit in Units)
        {
            if (!unit.Alive || unit.Airborne || !AreHostile(storm.Team, unit.Team) ||
                unit.Position.DistanceSquaredTo(storm.Target) > StormRadius * StormRadius) continue;
            ApplyDamage(unit, unit.Building ? StormBuildingDamage : StormUnitDamage, storm.Team);
            if (unit.Kind == Kind.PowerPlant) unit.DisabledUntil = Math.Max(unit.DisabledUntil, Time + StormBlackout);
        }
        DamageOfficesByPower(storm.Target, StormRadius, storm.Team, false);
    }

    private Vector2? BestStrikeCluster(int team, float radius, int minimum, bool includeAir)
    {
        var seen = Units.Where(u => u.Alive && (includeAir || !u.Airborne) &&
            AreHostile(team, u.Team) && CanSee(team, u)).ToArray();
        Vector2? result = null;
        float best = 0;
        foreach (var center in seen)
        {
            if (!Terrain(Cell(center.Position))) continue;
            // The centre's strategic value is counted once. Neighboring structures still
            // contribute a single body apiece when comparing two potential strike points.
            int score = center.Kind == Kind.Base ? (includeAir ? 7 : 5)
                : center.Building && center.Kind != Kind.Wall ? (includeAir ? 3 : 2) : 0;
            foreach (var unit in seen)
                if (unit.Position.DistanceSquaredTo(center.Position) <= radius * radius)
                    score++;
            if (score < minimum || score <= best) continue;
            result = center.Position;
            best = score;
        }
        return result;
    }

    private bool PowerDelayElapsed(float chargedAt) => chargedAt >= 0 && Time >= chargedAt + 5;

    internal Vector2? ComputerStormTarget(int team) =>
        Finished || !StormReady(team) || !PowerDelayElapsed(Teams[team].StormChargedAt)
            ? null : BestStrikeCluster(team, StormRadius, 3, false);

    private void TickComputerStorm(int team = 1)
    {
        if (Teams[team].Faction == Faction.Bastion && ComputerStormTarget(team) is { } target) CastStorm(team, target, out _);
    }

    internal void TickComputerStormForTest() => TickComputerStorm();
    internal void TickStormChargeForTest(float dt) => TickStormCharge(dt);
}
