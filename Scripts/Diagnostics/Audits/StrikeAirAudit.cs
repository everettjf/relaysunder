// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// StrikeAirAudit.cs — checks aircraft commands, a fighter pass, gunship fire and airlift input.
// Read AirWarfare, TransportUI and the aircraft section of docs/SUPERWEAPONS.md first.
// Run --strike-air-audit in the diagnostic host. Native runs can save selected frames.
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

public partial class Main
{
    private async Task AuditStrikeAir()
    {
        try
        {
            StrikeAircraftTests.Run(Check);
            var world = new Simulation { ComputerEnabled = false };
            TransitionBattle(world, BattleMode.Live, "Strike aircraft audit");
            pauseWhenUnfocused = false;
            paused = false;
            world.MutableUnits.RemoveAll(u => !u.Building);
            world.Rocks.Clear();
            world.Water.Clear();
            var center = world.Base(0).Position + new Vector2(7, 0);
            camera.Offset = Vector2.Zero;
            camera.Offset = battleCenter - Project(center);
            ApplyResponsiveLayout();

            var target = world.Spawn(1, Kind.Refinery, center);
            var jet = world.Spawn(0, Kind.Skyhammer, center + Vector2.Left * 3);
            world.RefreshVision();
            SelectAndAttack(jet, target);
            float full = target.Hp;
            for (int i = 0; i < 100 && jet.PassUntil <= world.Time; i++) world.Tick(1f / 30);
            Check(target.Hp < full && jet.PassUntil > world.Time, "fighter failed to release a bomb on its player attack order");
            await PresentAuditFrame("strike-air-pass");
            var release = jet.Position;
            var heading = jet.PassHeading;
            for (int i = 0; i < 42; i++) world.Tick(1f / 30);
            Check((jet.Position - release).Dot(heading) > 2, "fighter broke off its committed pass early");

            var gunship = world.Spawn(0, Kind.Marauder, center + Vector2.Down * 2);
            world.RefreshVision();
            SelectAndAttack(gunship, target);
            int hits = 0;
            for (int i = 0; i < 80; i++)
            {
                float previous = target.Hp;
                world.Tick(1f / 30);
                if (target.Hp < previous) hits++;
            }
            Check(hits >= 2, "gunship did not sustain fire on its assigned target");
            await PresentAuditFrame("strike-air-gunship");

            var airlift = world.Spawn(0, Kind.Lifter, center + new Vector2(-1, -4));
            var infantry = world.Spawn(0, Kind.Infantry, airlift.Position + Vector2.Left);
            world.RefreshVision();
            selected.Clear();
            selected.Add(infantry.Id);
            RightClick(airlift);
            Check(world.Get(infantry.Id) == null && airlift.Passengers.Contains(infantry) && selected.Contains(airlift.Id),
                "right-clicking the friendly lifter did not board the selected soldier");
            UpdateTransportButton();
            Check(transportButton.Visible && !transportButton.Disabled, "loaded lifter does not expose unload");
            _UnhandledInput(new InputEventKey { Pressed = true, Keycode = Key.U });
            Check(world.Get(infantry.Id) == infantry && airlift.Passengers.Count == 0, "U failed to return the passenger to the roster");
            await PresentAuditFrame("strike-air-landing");
            GD.Print($"STRIKE_AIR_AUDIT_OK fighter pass, {hits} gunship bursts, right-click boarding and U landing");
            QuitWithAudio();

            void SelectAndAttack(Unit aircraft, Unit enemy)
            {
                selected.Clear();
                selected.Add(aircraft.Id);
                RightClick(enemy);
                Check(aircraft.Target == enemy.Id, $"{aircraft.Kind} attack input failed to acquire {enemy.Kind}");
            }
            void RightClick(Unit unit)
            {
                foreach (bool pressed in new[] { true, false })
                    _UnhandledInput(new InputEventMouseButton { Pressed = pressed, ButtonIndex = MouseButton.Right, Position = UnitScreen(unit) });
            }
            static void Check(bool condition, string reason)
            {
                if (!condition) throw new InvalidOperationException(reason);
            }
        }
        catch (Exception e) { GD.PrintErr("STRIKE_AIR_AUDIT_FAILED " + e); QuitWithAudio(1); }
    }
}
