// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SuperweaponPowers.cs — controls the chrono arrival and the protective dome.
// Read Superweapons for the shared charge cycle, then DestructionFeedback for immunity.
// The simulation selects travellers from current world state at the instant of arrival.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public sealed record ChronoShift(int Team, int Caster, Vector2 Target, float Activates);
public sealed record FieldZone(int Team, int Caster, Vector2 Center, float From, float Until);

public sealed partial class Simulation
{
    public const float ChronoChargeSeconds = 240, ChronoBuildUp = 2, ChronoRange = 24;
    public const int ChronoUnits = 6;
    public const float FieldChargeSeconds = 180, FieldRadius = 4, FieldDuration = 12;
    public readonly List<ChronoShift> ChronoShifts = new();
    public readonly List<FieldZone> Fields = new();

    public Unit? ChronoChamber(int team) => PowerBuilding(team, Kind.ChronoChamber);
    public Unit? FieldEmitter(int team) => PowerBuilding(team, Kind.FieldEmitter);
    private Unit? PoweredChamber(int team) => PowerBuilding(team, Kind.ChronoChamber, true);
    private Unit? PoweredEmitter(int team) => PowerBuilding(team, Kind.FieldEmitter, true);
    public float ChronoCharge(int team) => Teams[team].ChronoCharge;
    public float FieldCharge(int team) => Teams[team].FieldCharge;
    public bool ChronoReady(int team) => ChronoCharge(team) >= ChronoChargeSeconds &&
        PoweredChamber(team) != null && Efficiency(team) >= 1;
    public bool FieldReady(int team) => FieldCharge(team) >= FieldChargeSeconds &&
        PoweredEmitter(team) != null && Efficiency(team) >= 1;

    private void TickChronoFieldCharges(float dt)
    {
        for (int team = 0; team < Teams.Length; team++)
        {
            var e = Teams[team];
            TickPowerCharge(dt, team, PoweredChamber(team), ref e.ChronoCharge,
                ref e.ChronoChamber, ref e.ChronoChargedAt, ChronoChargeSeconds);
            TickPowerCharge(dt, team, PoweredEmitter(team), ref e.FieldCharge,
                ref e.FieldEmitter, ref e.FieldChargedAt, FieldChargeSeconds);
        }
    }

    internal Unit[] ChronoMovers(int team, Vector2 target) => Units
        .Where(u => u.Team == team && u.Ready && !u.Airborne && !u.Building &&
                    u.Position.DistanceSquaredTo(target) <= ChronoRange * ChronoRange)
        .OrderBy(u => u.Position.DistanceSquaredTo(target)).ThenBy(u => u.Id).Take(ChronoUnits).ToArray();

    public bool CastChrono(int team, Vector2 target, out string message)
    {
        var chamber = PoweredChamber(team);
        var e = Teams[team];
        var refusal = PowerRefusal(team, chamber, target, e.ChronoCharge, ChronoChargeSeconds,
            "Requires an operational chrono chamber.", "Restore full power before a chrono shift.",
            "Chrono charge {0}% / ready in {1}s.", "Chrono target must be visible terrain.");
        if (refusal != null) { message = refusal; return false; }
        int count = ChronoMovers(team, target).Length;
        if (count == 0) { message = GameText.T("No ground units close enough to shift."); return false; }

        ChronoShifts.Add(new(team, chamber!.Id, target, Time + ChronoBuildUp));
        e.ChronoCharge = 0;
        e.ChronoChargedAt = -1;
        RecordPower(chamber, target, "chrono:0", "Chrono");
        message = GameText.F("Chrono shift called for {0} units. The arrival point is marked.", count);
        Notice = team == LocalHumanOwner ? message : GameText.T("Enemy chrono shift called.");
        return true;
    }

    private void TickChronoShifts()
    {
        for (int i = 0; i < ChronoShifts.Count;)
        {
            var shift = ChronoShifts[i];
            if (Get(shift.Caster) == null)
                Notice = GameText.T("Chrono shift interrupted: the chamber was destroyed.");
            else if (Time < shift.Activates) { i++; continue; }
            else
            {
                var movers = ChronoMovers(shift.Team, shift.Target);
                for (int slot = 0; slot < movers.Length; slot++)
                {
                    var unit = movers[slot];
                    float angle = MathF.Tau * slot / movers.Length;
                    var landing = shift.Target + Vector2.FromAngle(angle) * (1 + .2f * slot);
                    unit.Position = Walkable(Cell(landing)) ? landing : Approach(shift.Target, unit.Position);
                    unit.Goal = unit.Position;
                    unit.Path.Clear();
                    unit.LockUntil = Time + 1.5f;
                    unit.Revision++;
                }
                Notice = GameText.F("Chrono shift complete: {0} units arrived.", movers.Length);
            }
            ChronoShifts.RemoveAt(i);
        }
    }

    public bool CastField(int team, Vector2 target, out string message)
    {
        var emitter = PoweredEmitter(team);
        var e = Teams[team];
        var refusal = PowerRefusal(team, emitter, target, e.FieldCharge, FieldChargeSeconds,
            "Requires an operational field emitter.", "Restore full power before raising the field.",
            "Field charge {0}% / ready in {1}s.", "Field target must be visible terrain.");
        if (refusal != null) { message = refusal; return false; }

        Fields.Add(new(team, emitter!.Id, target, Time, Time + FieldDuration));
        e.FieldCharge = 0;
        e.FieldChargedAt = -1;
        RecordPower(emitter, target, "field:0", "Field");
        message = GameText.F("Aegis field raised for {0} seconds.", FieldDuration);
        Notice = team == LocalHumanOwner ? message : GameText.T("Enemy Aegis field raised.");
        return true;
    }

    private void TickFields()
    {
        for (int i = Fields.Count - 1; i >= 0; i--)
        {
            var zone = Fields[i];
            bool collapsed = Get(zone.Caster) == null;
            if (!collapsed && Time < zone.Until) continue;
            if (collapsed) Notice = GameText.T("Aegis field collapsed: the emitter was destroyed.");
            Fields.RemoveAt(i);
        }
    }

    internal bool Fielded(Unit unit)
    {
        foreach (var zone in Fields)
            if (zone.Team == unit.Team && Time >= zone.From && Time < zone.Until &&
                unit.Position.DistanceSquaredTo(zone.Center) <= FieldRadius * FieldRadius)
                return true;
        return false;
    }

    internal Vector2? ComputerFieldTarget(int team)
    {
        if (Finished || !FieldReady(team) || !PowerDelayElapsed(Teams[team].FieldChargedAt)) return null;
        var defenders = Units.Where(u => u.Ready && u.Team == team && !u.Airborne).ToArray();
        var threats = Units.Where(u => u.Ready && AreHostile(team, u.Team) && CanSee(team, u) && u.Armed).ToArray();
        float best = 0;
        Vector2? point = null;
        foreach (var u in defenders)
        {
            int nearby = threats.Count(e => e.Position.DistanceSquaredTo(u.Position) <= 64);
            if (nearby == 0 || !Terrain(Cell(u.Position))) continue;
            float score = nearby + 1.5f * defenders.Count(d => d.Position.DistanceSquaredTo(u.Position) <= FieldRadius * FieldRadius);
            if (score >= 6 && score > best) { point = u.Position; best = score; }
        }
        return point;
    }

    internal Vector2? ComputerChronoTarget(int team)
    {
        if (Finished || !ChronoReady(team) || !PowerDelayElapsed(Teams[team].ChronoChargedAt)) return null;
        var hurt = Units.Where(u => u.Ready && u.Team == team && !u.Building && !u.Airborne &&
            u.Hp < .5f * u.MaxHp).ToArray();
        if (hurt.Length < 3) return null;
        Vector2 center = Vector2.Zero;
        foreach (var unit in hurt) center += unit.Position;
        var target = Base(team).Position.Lerp(center / hurt.Length, .35f);
        return Terrain(Cell(target)) && IsVisible(team, target) ? target : null;
    }

    private void TickComputerChronoField(int team = 1)
    {
        if (Teams[team].Faction == Faction.Bastion && ComputerFieldTarget(team) is { } shield) CastField(team, shield, out _);
        if (Teams[team].Faction == Faction.Veil && ComputerChronoTarget(team) is { } escape) CastChrono(team, escape, out _);
    }

    internal void TickChronoFieldForTest(float dt)
    {
        Time += dt;
        TickChronoFieldCharges(dt);
        TickChronoShifts();
        TickFields();
    }
}
