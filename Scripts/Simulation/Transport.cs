// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Transport.cs — transfers infantry between the world roster and a lifter's passenger list.
// Read UnitCollection, UnitModels and ParticipantReplayControls for ownership and replay.
// Call on the game thread. Failed drops leave the remaining cargo aboard for a later try.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public sealed partial class Simulation
{
    public const int LifterCapacity = 4;
    private static bool CanRide(Unit unit) => unit.Ready && unit.Kind is Kind.Infantry or Kind.Rocket;

    public int PassengerCount(int team) => Units.Where(u => u.Team == team && u.Alive && u.Kind == Kind.Lifter)
        .Sum(u => u.Passengers.Count);

    public bool LoadTransport(int team, Unit transport, IEnumerable<Unit> troops, out string message)
    {
        if (Finished || transport.Team != team || !transport.Ready || transport.Kind != Kind.Lifter ||
            Get(transport.Id) != transport)
        { message = GameText.T("Select a ready lifter to load."); return false; }
        int room = LifterCapacity - transport.Passengers.Count;
        if (room <= 0) { message = GameText.T("The lifter is full."); return false; }

        // Materialize the selection before changing roster membership. ID order is also
        // the order in which seats are awarded if more troops are selected than fit.
        var chosen = troops.Where(u => u.Team == team && Get(u.Id) == u && CanRide(u))
            .DistinctBy(u => u.Id).OrderBy(u => u.Id).ToArray();
        if (chosen.Length == 0) { message = GameText.T("Only infantry and rocket teams can board a lifter."); return false; }
        int boarded = 0;
        foreach (var passenger in chosen.Take(room))
        {
            units.Remove(passenger);
            officeEntries.Remove(passenger.Id);
            officeAttacks.Remove(passenger.Id);
            passenger.Revision++;
            transport.Passengers.Add(passenger);
            boarded++;
        }
        transport.Revision++;
        message = GameText.F("Loaded {0} of {1}. Cargo {2}/{3}.", boarded, chosen.Length, transport.Passengers.Count, LifterCapacity);
        if (transport.Team == LocalHumanOwner) Notice = message;
        return true;
    }

    public bool UnloadTransport(Unit transport, out string message)
    {
        if (Finished || !transport.Ready || transport.Kind != Kind.Lifter || transport.Passengers.Count == 0 ||
            Get(transport.Id) != transport)
        { message = GameText.T("Select a loaded lifter to unload."); return false; }
        int unloaded = 0;
        foreach (var soldier in transport.Passengers.ToArray())
        {
            var landing = LandingSpot(transport.Team, transport.Position, unloaded);
            if (!landing.HasValue) break;
            soldier.Position = landing.Value;
            soldier.Goal = landing.Value;
            soldier.Path.Clear();
            soldier.RepathAt = Time + .5f;
            soldier.Revision++;
            transport.Passengers.Remove(soldier);
            units.Add(soldier);
            unloaded++;
        }
        if (unloaded == 0) { message = GameText.T("No clear ground to unload onto."); return false; }
        transport.Revision++;
        message = GameText.F("Unloaded {0} units.", unloaded);
        if (transport.Team == LocalHumanOwner) Notice = message;
        return true;
    }

    // Probe four radial rings, alternating the starting side for successive passengers.
    // The half-tile offset is the established world-space drop point for a clear cell.
    private Vector2? LandingSpot(int team, Vector2 from, int index)
    {
        for (int radius = 1; radius <= 4; radius++)
        {
            int samples = 8 * radius;
            for (int step = 0; step < samples; step++)
            {
                float angle = MathF.Tau * step / samples + (index % 2) * MathF.PI;
                var cell = Cell(from + Vector2.FromAngle(angle) * radius);
                var point = (Vector2)cell + Vector2.One * .5f;
                if (Walkable(cell) && !Units.Any(u => u.Alive && !u.Airborne && u.Position.DistanceSquaredTo(point) < .64f))
                    return point;
            }
        }
        return null;
    }

    private void TickComputerTransport(int team = 1)
    {
        foreach (var lifter in Units.Where(u => u.Team == team && u.Ready && u.Kind == Kind.Lifter).ToArray())
        {
            if (lifter.Passengers.Count == 0)
            {
                var nearby = Units.Where(u => u.Team == team && CanRide(u) && u.CurrentAction == UnitAction.Hold &&
                    u.Position.DistanceSquaredTo(lifter.Position) <= 16);
                LoadTransport(team, lifter, nearby, out _);
            }
            else if (Units.Any(u => u.Ready && AreHostile(team, u.Team) && CanSee(team, u) &&
                                     u.Position.DistanceSquaredTo(lifter.Position) <= 64))
                UnloadTransport(lifter, out _);
        }
    }

    internal void TickComputerTransportForTest() => TickComputerTransport();
}
