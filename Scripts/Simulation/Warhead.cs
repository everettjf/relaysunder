// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Warhead.cs — implements missile-silo charging, ballistic flight and residual damage.
// Read Siege and MissileDefense for the impact and interception phases of a simulation step.
// Only an unintercepted shell reaches DetonateWarhead. Its target is in world tiles.
using Godot;
using System;
using System.Collections.Generic;

namespace SignalFront;

public sealed record RadiationZone(Vector2 Center, float Until, float NextTick);
public sealed record Blast(Vector2 Center, float At, float Radius, bool Nuclear);

public sealed partial class Simulation
{
    public const float NukeChargeSeconds = 420, NukeFlightSeconds = 8, NukeRadius = 7;
    public const float NukeCenterDamage = 600, NukeEdgeDamage = 120, NukeAirFactor = .5f;
    public const float RadiationSeconds = 15, RadiationRadius = 5, RadiationDamagePerSecond = 20;
    public readonly List<RadiationZone> Radiation = new();
    public readonly List<Blast> Blasts = new();

    public Unit? MissileSilo(int team) => PowerBuilding(team, Kind.MissileSilo);
    public Unit? PoweredMissileSilo(int team) => PowerBuilding(team, Kind.MissileSilo, true);
    public float NukeCharge(int team) => Teams[team].NukeCharge;
    public bool NukeReady(int team) => NukeCharge(team) >= NukeChargeSeconds &&
        PoweredMissileSilo(team) != null && Efficiency(team) >= 1;

    private void TickNukeCharge(float dt)
    {
        for (int team = 0; team < Teams.Length; team++)
        {
            var e = Teams[team];
            TickPowerCharge(dt, team, PoweredMissileSilo(team), ref e.NukeCharge, ref e.NukeSilo,
                ref e.NukeChargedAt, NukeChargeSeconds);
        }
    }

    public bool CastWarhead(int team, Vector2 target, out string message)
    {
        var silo = PoweredMissileSilo(team);
        var e = Teams[team];
        var refusal = PowerRefusal(team, silo, target, e.NukeCharge, NukeChargeSeconds,
            "Requires an operational missile silo.", "Restore full power before launching the warhead.",
            "Warhead charge {0}% / ready in {1}s.", "Warhead target must be visible terrain.");
        if (refusal != null) { message = refusal; return false; }

        Shells.Add(new(team, silo!.Position, target, Time, Time + NukeFlightSeconds, true, true));
        e.NukeCharge = 0;
        e.NukeChargedAt = -1;
        RecordPower(silo, target, "nuke:0", "Warhead");
        message = GameText.T("Warhead launched. It is visible and interceptable for eight seconds.");
        Notice = team == LocalHumanOwner ? message : GameText.T("Enemy warhead launched. Intercept it or clear the target area.");
        return true;
    }

    internal void DetonateWarhead(Shell shell)
    {
        Shots.Add(new(shell.To, shell.To, false, Time));
        Blasts.Add(new(shell.To, Time, NukeRadius, true));
        Radiation.Add(new(shell.To, Time + RadiationSeconds, Time));
        foreach (var victim in Units)
        {
            if (!victim.Alive) continue;
            float distance = victim.Position.DistanceTo(shell.To);
            if (distance > NukeRadius) continue;
            float damage = NukeCenterDamage + (NukeEdgeDamage - NukeCenterDamage) * (distance / NukeRadius);
            ApplyDamage(victim, victim.Airborne ? damage * NukeAirFactor : damage, shell.Team);
        }
        DamageOfficesByPower(shell.To, NukeRadius, shell.Team, true);
    }

    private void TickRadiation(float dt)
    {
        Blasts.RemoveAll(b => Time - b.At > 1.2f);
        for (int i = 0; i < Radiation.Count;)
        {
            var zone = Radiation[i];
            if (Time >= zone.Until) { Radiation.RemoveAt(i); continue; }
            if (Time >= zone.NextTick)
            {
                foreach (var u in Units)
                    if (u.Alive && !u.Building && !u.Airborne && u.Position.DistanceSquaredTo(zone.Center) <= RadiationRadius * RadiationRadius)
                        ApplyDamage(u, RadiationDamagePerSecond * .5f);
                Radiation[i] = zone with { NextTick = Time + .5f };
            }
            i++;
        }
    }

    internal Vector2? ComputerWarheadTarget(int team) =>
        Finished || !NukeReady(team) || !PowerDelayElapsed(Teams[team].NukeChargedAt)
            ? null : BestStrikeCluster(team, NukeRadius * .6f, 4, true);

    private void TickComputerWarhead(int team = 1)
    {
        if (Teams[team].Faction == Faction.Veil && ComputerWarheadTarget(team) is { } target) CastWarhead(team, target, out _);
    }

    internal void TickNukeChargeForTest(float dt) => TickNukeCharge(dt);
    internal void TickComputerWarheadForTest() => TickComputerWarhead();
}
