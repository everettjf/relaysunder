// SPDX-License-Identifier: GPL-3.0-only
// SuperweaponAudit.cs — exercises targeting keys, charge badges and accepted battle commands.
// Read docs/SUPERWEAPONS.md and the four battle power controls before running --superweapon-audit.
// Native captures show telegraphs; --trailer-frames records the effect sequence for the preview edit.
// Headless runs still exercise input and fixed-step effects.
using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

public partial class Main
{
    private async Task AuditSuperweapon()
    {
        try
        {
            SuperweaponTests.Run(Require);
            ChronoFieldTests.Run(Require);
            WarheadTests.Run(Require);
            var world = new Simulation { ComputerEnabled = false };
            TransitionBattle(world, BattleMode.Live, "Superweapon audit");
            pauseWhenUnfocused = false;
            paused = false;
            world.MutableUnits.RemoveAll(u => !u.Building);
            var target = world.Base(0).Position + new Vector2(5, 0);
            world.Rocks.Clear();
            world.Water.Clear();
            var home = world.Base(0).Position;
            for (int i = 0; i < 12; i++) world.Spawn(0, Kind.PowerPlant, home + new Vector2(i, 6));
            world.Spawn(0, Kind.StormConduit, home + new Vector2(-1, -4));
            world.Spawn(0, Kind.MissileSilo, home + new Vector2(2, -4));
            world.Spawn(0, Kind.FieldEmitter, home + new Vector2(5, -4));
            world.Spawn(0, Kind.ChronoChamber, home + new Vector2(8, -4));
            var traveller = world.Spawn(0, Kind.Infantry, target + new Vector2(4, 4));
            var enemy = world.Spawn(1, Kind.PowerPlant, target);
            world.RefreshVision();
            ApplyResponsiveLayout();
            camera.Offset = Vector2.Zero;
            camera.Offset = battleCenter - Project(target);
            world.Tick(1f / 30);
            var economy = world.Teams[0];
            UpdateStormButton();
            UpdateWarheadButton();
            UpdateChronoFieldButtons();
            var buttons = new[] { stormButton, warheadButton, chronoButton, fieldButton };
            Require(buttons.All(b => b.Visible && b.Disabled), "charging structures must show inactive controls");
            foreach (var (key, isAiming) in new (Key, Func<bool>)[]
            {
                (Key.T, () => targetingChrono), (Key.B, () => targetingField),
                (Key.V, () => targetingStorm), (Key.N, () => targetingWarhead)
            })
            {
                _UnhandledInput(new InputEventKey { Keycode = key, Pressed = true });
                Require(isAiming(), $"charging hotkey {key} must enter targeting");
                string prompt = lastEvent;
                _UnhandledInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = Project(target), Pressed = true });
                Require(isAiming() && lastEvent.Length > 0 && lastEvent != prompt,
                    $"charging hotkey {key} must report a rejected launch and keep targeting");
                _UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
                Require(!isAiming(), $"Escape must cancel charging hotkey {key}");
            }
            economy.StormCharge = Simulation.StormChargeSeconds;
            economy.NukeCharge = Simulation.NukeChargeSeconds;
            economy.ChronoCharge = Simulation.ChronoChargeSeconds;
            economy.FieldCharge = Simulation.FieldChargeSeconds;
            UpdateStormButton();
            UpdateWarheadButton();
            UpdateChronoFieldButtons();
            Require(buttons.All(b => b.Visible && !b.Disabled), "all four charged badges must permit targeting");

            // Exercise both the badge and hotkey. Esc cancels the first targeting operation.
            stormButton.EmitSignal(Button.SignalName.Pressed);
            Require(targetingStorm, "storm badge did not start targeting");
            _UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
            Require(!targetingStorm, "Esc left storm targeting active");
            Aim(Key.T, target);
            Aim(Key.B, target);
            Aim(Key.V, target);
            Aim(Key.N, target);
            var snapshot = world.Snapshot();
            Require(snapshot.ChronoShifts.Count == 1 && snapshot.Fields.Count == 1 &&
                snapshot.Storms.Count == 1 && snapshot.Shells.Any(s => s.Warhead), "pending effects missing from snapshot");
            await PresentAuditFrame("superweapon-telegraph");
            bool recordTrailer = OS.GetCmdlineUserArgs().Contains("--trailer-frames");
            int trailerTick = 0;
            var before = traveller.Position;
            float hp = enemy.Hp;
            for (int i = 0; i < 95; i++)
            {
                world.Tick(1f / 30);
                await CaptureTrailerFrame();
            }
            Require(traveller.Position.DistanceTo(before) > 1 && traveller.LockUntil > world.Time,
                "marked traveller did not arrive with a lock");
            Require(enemy.Hp < hp && enemy.DisabledUntil > world.Time, "storm pulse missed the marked building");
            for (int i = 0; i < 155; i++)
            {
                world.Tick(1f / 30);
                await CaptureTrailerFrame();
            }
            Require(world.Blasts.Any(b => b.Nuclear) && world.Radiation.Count > 0 && traveller.Alive,
                "unintercepted warhead did not leave a blast and radiation beside the protected traveller");
            await PresentAuditFrame("superweapon-impact");
            GD.Print("SUPERWEAPON_AUDIT_OK four charged controls, aimed commands, travelling and persistent effects");
            QuitWithAudio();

            async Task CaptureTrailerFrame()
            {
                trailerTick++;
                if (!recordTrailer || trailerTick % 2 != 0 || DisplayServer.GetName() == "headless") return;
                QueueRedraw();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var frame = GetViewport().GetTexture().GetImage();
                frame.Resize(1920, 1080);
                var option = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture-dir=", StringComparison.Ordinal));
                var directory = option is null ? ProjectSettings.GlobalizePath("res://.build-cache/superweapon-trailer")
                    : Path.GetFullPath(option["--capture-dir=".Length..]);
                Directory.CreateDirectory(directory);
                if (frame.SaveJpg(Path.Combine(directory, $"superweapon-video-{trailerTick / 2:0000}.jpg"), .86f) != Error.Ok)
                    throw new IOException("Could not save superweapon trailer frame");
            }

            void Aim(Key key, Vector2 point)
            {
                _UnhandledInput(new InputEventKey { Keycode = key, Pressed = true });
                _UnhandledInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = Project(point), Pressed = true });
            }
            static void Require(bool condition, string reason)
            {
                if (!condition) throw new InvalidOperationException(reason);
            }
        }
        catch (Exception e) { GD.PrintErr("SUPERWEAPON_AUDIT_FAILED " + e); QuitWithAudio(1); }
    }

    // The renderer is unavailable in headless mode. A native capture waits for the actual
    // viewport draw and checks the image before optionally writing the requested evidence.
    private async Task PresentAuditFrame(string name)
    {
        QueueRedraw();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (DisplayServer.GetName() == "headless") return;
        using var frame = await TerrainShot();
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--capture-dir=", StringComparison.Ordinal)))
            SaveTerrainShot(frame, name);
    }
}
