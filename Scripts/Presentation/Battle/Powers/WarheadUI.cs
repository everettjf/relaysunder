// WarheadUI.cs — 管理战术弹头的按钮、选点、发射井和战场警示。
// 学习顺序：Simulation/Warhead.cs → StormUI.cs 的共享选点流程 → 当前文件 → NukeSpectacle.cs。
// 使用方式：主场景在游戏线程分派 N 键和鼠标事件，绘制通道使用飞行、爆炸与辐射记录的模拟时间。
using Godot;
using System;

namespace SignalFront;

public partial class Main
{
    private Button warheadButton = null!;
    private bool targetingWarhead;
    private const string WarheadTooltip = "A charged missile silo launches a tactical warhead at visible terrain. The missile flies for eight seconds, is visible to both sides and can be shot down by Aegis or Sentinel fire. The blast damages everything in seven tiles, aircraft included at half, and leaves radiation for fifteen seconds. Needs no credits to fire.";

    private void SetupWarheadButton()
    {
        warheadButton = ButtonAt(ui, "Missile silo [N]", new(205, 173), new(300, 32), BeginWarhead);
        warheadButton.TooltipText = Loc.T(WarheadTooltip);
        warheadButton.Hide();
    }

    private void UpdateWarheadButton()
    {
        if (warheadButton == null) return;
        warheadButton.Visible = OffensivePowerControlsAvailable && sim.MissileSilo(LocalOwner) != null;
        if (!warheadButton.Visible)
        {
            targetingWarhead = false;
            warheadButton.Disabled = true;
            return;
        }
        bool ready = sim.NukeReady(LocalOwner);
        warheadButton.Disabled = !CanAimOffensivePower || !ready;
        warheadButton.Text = ready ? Loc.T("Warhead READY [N]") :
            Loc.F("Warhead charging {0}% [N]", MathF.Floor(sim.NukeCharge(LocalOwner) * 100 / Simulation.NukeChargeSeconds));
        warheadButton.TooltipText = Loc.T(WarheadTooltip);
    }

    private void BeginWarhead()
    {
        if (!CanAimOffensivePower || sim.MissileSilo(LocalOwner) == null) return;
        SelectOffensivePower(BattlePower.Warhead);
        lastEvent = Loc.T("Click visible terrain to target the warhead. Esc cancels.");
    }

    private bool WarheadInput(InputEvent input)
    {
        if (!CanAimOffensivePower) return false;
        if (input is InputEventKey { Keycode: Key.N, Pressed: true, Echo: false })
        {
            BeginWarhead();
            return true;
        }
        return targetingWarhead && HandleOffensivePowerTarget(input, BattlePower.Warhead, ref targetingWarhead);
    }

    private void DrawMissileSilo(Unit unit, Vector2 origin, Color owner, Color tint)
    {
        var well = origin + (ShapedAnchor(unit.Kind, unit.Faction, "well") ?? new Vector2(0, -20));
        var lamp = new Color("ffc883");
        if (FactionBuildingTexture(unit.Kind, unit.Faction) != null)
            DrawBuildingBody(unit, origin, tint);
        else
        {
            Diamond(origin, 39, 18, new Color("354453") * tint);
            Diamond(origin + Vector2.Up * 7, 37, 15, new Color("81909e") * tint);
            Diamond(well, 24, 10, new Color("26303d") * tint);
            for (int rail = -1; rail <= 1; rail += 2)
            {
                var start = well + new Vector2(rail * 20, 0);
                DrawLine(start, start + new Vector2(4, -35), new Color("586774") * tint, 5, true);
                DrawLine(start + new Vector2(4, -35), start + new Vector2(6, -34), owner * tint, 3, true);
                for (int rib = 0; rib < 3; rib++)
                    DrawLine(well + new Vector2(rail * (3 + rib * 5), -5),
                        well + new Vector2(rail * (7 + rib * 5), 3), new Color("a4acaf") * tint, 2, true);
            }
        }
        float fraction = sim.NukeCharge(unit.Team) / Simulation.NukeChargeSeconds;
        if (unit.Ready && unit.DisabledUntil <= sim.Time && sim.Efficiency(unit.Team) >= 1)
        {
            float brightness = fraction >= 1 ? .7f + .3f * Mathf.Sin(4 * sim.Time) : .25f + .35f * fraction;
            DrawCircle(well, 3, new Color(lamp, brightness));
            if (fraction >= 1)
                DrawPolyline(EffectArt.Loop(well, new Vector2(14, 0), new Vector2(0, 6), 1, 26),
                    new Color(lamp, brightness), 2, true);
        }
        DrawSuperweaponCharge(origin, fraction, owner, lamp);
    }

    // The flight track and launch plume survive loss of the silo. Interception beams use the same
    // stored trajectory in DrawInterceptions, called separately by Main before this overlay.
    private void DrawWarheads()
    {
        if (!running) return;
        DrawNukeAir();
        foreach (var missile in sim.Shells)
        {
            if (!missile.Warhead || sim.Time < missile.Fired || sim.Time >= missile.Impact) continue;
            float flightLeft = Mathf.Clamp((missile.Impact - sim.Time) / Simulation.NukeFlightSeconds, 0, 1);
            EffectBasis(missile.To, out var center, out var ex, out var ey);
            var alert = ViewOwner >= 0 && !sim.AreHostile(ViewOwner, missile.Team) ? new Color("ffd887") : new Color("ff7c66");
            EffectArt.DashedRim(this, center, ex, ey, Simulation.NukeRadius, alert, 2, -sim.Time * .23f);
            DrawPolyline(EffectArt.Loop(center, ex, ey, Simulation.NukeRadius * (.18f + .82f * flightLeft), 42),
                new Color(alert, .6f), 1.5f, true);
            DrawLine(center + Vector2.Left * 10, center + Vector2.Right * 10, alert, 1.6f, true);
            DrawLine(center + Vector2.Up * 7, center + Vector2.Down * 7, alert, 1.6f, true);
            WorldLabel(center + Vector2.Up * 42, Loc.T("WARHEAD INBOUND"), 14, alert, center, true);
        }

        foreach (var zone in sim.Radiation)
        {
            if (zone.Until <= sim.Time || !ViewerVisible(zone.Center)) continue;
            EffectBasis(zone.Center, out var center, out var ex, out var ey);
            float alpha = Mathf.Clamp((zone.Until - sim.Time) / 2, 0, 1);
            var hazard = new Color(new Color("b2e670"), .8f * alpha);
            EffectArt.DashedRim(this, center, ex, ey, Simulation.RadiationRadius, hazard, 1.5f, .04f * sim.Time, 24, .63f);
            WorldLabel(center + Vector2.Up * 23, Loc.T("RADIATION"), 11, hazard, center);
        }
        foreach (var blast in sim.Blasts)
        {
            float age = sim.Time - blast.At;
            if (age < 0 || age >= 1.2f || !ViewerVisible(blast.Center)) continue;
            EffectBasis(blast.Center, out var center, out var ex, out var ey);
            float fade = 1 - age / 1.2f;
            var fire = blast.Nuclear ? new Color("fff2ad") : new Color("ffaf60");
            // Stroke the terrain-aligned front over the units so it remains legible through the cloud.
            float front = blast.Radius * (.48f + 1.34f * age / 1.2f);
            var rim = EffectArt.Loop(center, ex, ey, front, 64);
            DrawPolyline(rim, new Color(.35f, .23f, .13f, .55f * fade), 3 + 4 * fade, true);
            DrawPolyline(rim, new Color(fire, .95f * fade), 1.5f + 2 * fade, true);
            if (blast.Nuclear && mushroomFlipbook != null) continue;

            float size = (ex.Length() + ey.Length()) * .5f * blast.Radius;
            if (explosionFlipbook is {} film && age < film.Duration)
                DrawExplosionFrame(film, center, age, size * 1.8f);
            else if (explosionFlipbook == null)
            {
                var rising = center + Vector2.Up * (age * size * .58f);
                float radius = MathF.Max(2, size * (.14f + .27f * age));
                DrawCircle(rising, radius, new Color(fire, fade * .65f));
                DrawCircle(rising + Vector2.Up * radius * .3f, radius * .55f, new Color(Colors.White, fade * fade));
                EffectArt.Cloud(this, rising + Vector2.Up * radius, fire, new Color("625f5b"), fade * .7f, radius);
            }
        }

        if (targetingWarhead && CanAimOffensivePower && InOffensivePowerField(mouse))
            DrawSupportRing(Unproject(mouse), new Color("ffbf83"), Loc.T("CLICK TO TARGET / WARHEAD"), Simulation.NukeRadius);
    }
}
