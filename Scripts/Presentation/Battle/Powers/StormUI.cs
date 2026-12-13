// StormUI.cs — 布置风暴控制按钮，处理本地选点，并绘制导管与雷暴。
// 学习顺序：Simulation/Superweapons.cs → MainInput.cs → 当前文件 → EffectGround.cs。
// 使用方式：Main 在游戏线程刷新按钮和场景。输入发送世界坐标命令，绘制只读取当前模拟帧。
using Godot;
using System;
using System.Linq;

namespace SignalFront;

public partial class Main
{
    private Button stormButton = null!;
    private bool targetingStorm;
    private const string StormTooltip = "A charged storm conduit can call a lightning storm: mark visible terrain, the area is struck for six seconds, ground units and buildings take damage and power there is knocked out. Aircraft are unaffected. Costs nothing but the five-minute charge.";
    private const string SignalStormTooltip = "Signal storm: 270-second charge, three-second warning, fourteen seconds of surface weapon suppression. Leave the radius or destroy the spire to counter it.";

    private bool SignalStormControl => sim.Teams[LocalOwner].Faction == Faction.Resonance;
    // Signal charge belongs to each spire individually. Show the furthest charged one.
    private Unit? LocalStormSource => SignalStormControl
        ? sim.Units.Where(u => u.Team == LocalOwner && u.Kind == Kind.SignalSpire && u.Alive).MaxBy(u => u.SignalCharge)
        : sim.StormConduit(LocalOwner);
    private bool StormControlReady => SignalStormControl ? sim.ReadySignalSpire(LocalOwner) != null : sim.StormReady(LocalOwner);
    private bool OffensivePowerControlsAvailable => running && !IsParticipantSpectator && replayUi.Session == null &&
        tutorial == null && !drillMode && !navalTraining;
    private bool CanAimOffensivePower => OffensivePowerControlsAvailable && !BattleSuspended && !sim.Finished;

    private void SetupStormButton()
    {
        stormButton = ButtonAt(ui, "Storm conduit [V]", new(205, 139), new(300, 32), BeginStorm);
        stormButton.TooltipText = Loc.T(StormTooltip);
        stormButton.Hide();
    }

    private void UpdateStormButton()
    {
        if (stormButton == null) return;
        var source = OffensivePowerControlsAvailable ? LocalStormSource : null;
        stormButton.Visible = source != null;
        if (source == null)
        {
            targetingStorm = false;
            stormButton.Disabled = true;
            return;
        }
        bool signal = SignalStormControl;
        bool ready = StormControlReady;
        stormButton.Disabled = !CanAimOffensivePower || !ready;
        float fraction = signal ? source.SignalCharge / Simulation.SignalChargeSeconds :
            sim.StormCharge(LocalOwner) / Simulation.StormChargeSeconds;
        stormButton.Text = ready ? Loc.T(signal ? "Signal storm READY [V]" : "Storm READY [V]") :
            Loc.F(signal ? "Signal storm charging {0}% [V]" : "Storm charging {0}% [V]", MathF.Floor(fraction * 100));
        stormButton.TooltipText = Loc.T(signal ? SignalStormTooltip : StormTooltip);
    }

    private void BeginStorm()
    {
        if (!CanAimOffensivePower || LocalStormSource == null) return;
        SelectOffensivePower(BattlePower.Storm);
        lastEvent = Loc.T("Click visible terrain to mark the storm. Esc cancels.");
    }

    private void SelectOffensivePower(BattlePower power)
    {
        placing = null;
        attackMove = false;
        dragging = false;
        SetBuildingCursorMode(BuildingCursorMode.None);
        targetingSupport = targetingField = targetingChrono = false;
        targetingWarhead = power == BattlePower.Warhead;
        targetingStorm = power == BattlePower.Storm;
    }

    private bool StormInput(InputEvent input)
    {
        if (!CanAimOffensivePower) return false;
        if (input is InputEventKey { Keycode: Key.V, Pressed: true, Echo: false })
        {
            BeginStorm();
            return true;
        }
        return targetingStorm && HandleOffensivePowerTarget(input,
            SignalStormControl ? BattlePower.SignalStorm : BattlePower.Storm, ref targetingStorm);
    }

    private bool InOffensivePowerField(Vector2 point) => point.X >= 0 && point.X < BattleRight &&
        point.Y > 95 && point.Y < BattleBottom;

    // A rejected point leaves the cursor armed. The command supplies the localized reason.
    private bool HandleOffensivePowerTarget(InputEvent input, BattlePower power, ref bool armed)
    {
        switch (input)
        {
            case InputEventMouseMotion motion:
                mouse = motion.Position;
                return true;
            case InputEventKey { Keycode: Key.Escape, Pressed: true, Echo: false }:
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }:
                armed = false;
                return true;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click when InOffensivePowerField(click.Position):
                if (battle.Commands.Execute(new PowerCommand(LocalOwner, power, Unproject(click.Position)), out lastEvent))
                {
                    armed = false;
                    if (power == BattlePower.Warhead) UpdateWarheadButton();
                    else UpdateStormButton();
                }
                return true;
            default:
                return false;
        }
    }

    private void DrawStormConduit(Unit unit, Vector2 origin, Color owner, Color tint)
    {
        var energy = new Color("83ceff");
        var coil = origin + (ShapedAnchor(unit.Kind, unit.Faction, "electrode") ?? new Vector2(0, -68));
        if (FactionBuildingTexture(unit.Kind, unit.Faction) != null)
            DrawBuildingBody(unit, origin, tint);
        else
        {
            Diamond(origin, 37, 17, new Color("34434d") * tint);
            Diamond(origin + Vector2.Up * 5, 31, 12, new Color("80949a") * tint);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                DrawLine(origin + new Vector2(sign * 18, -5), coil + new Vector2(sign * 3, 7), new Color("465c68") * tint, 5, true);
                DrawLine(origin + new Vector2(sign * 15, -5), coil + new Vector2(sign * 2, 7), owner * tint, 2, true);
            }
            for (int winding = 0; winding < 4; winding++)
                Diamond(coil + Vector2.Down * (5 + 6 * winding), 9 + winding * 2, 3, new Color("a9b8c2") * tint);
        }
        float fraction = sim.StormCharge(unit.Team) / Simulation.StormChargeSeconds;
        if (unit.Ready && unit.DisabledUntil <= sim.Time && sim.Efficiency(unit.Team) >= 1)
        {
            DrawCircle(coil, 3 + 3 * fraction, new Color(energy, .35f + .5f * fraction));
            if (fraction >= 1)
            {
                DrawArc(coil, 10 + 2 * Mathf.Sin(sim.Time * 3), 0, Mathf.Tau, 32, energy, 1.6f, true);
                EffectArt.Bolt(this, coil + new Vector2(-12, 5), coil + new Vector2(11, -3),
                    energy, Colors.White, (int)(sim.Time * 6) + unit.Id, .65f);
            }
        }
        DrawSuperweaponCharge(origin, fraction, owner, energy);
    }

    private void DrawStorms()
    {
        if (!running) return;
        foreach (var strike in sim.Storms)
        {
            bool warning = sim.Time < strike.Activates;
            if (sim.Time >= strike.Ends) continue;
            EffectBasis(strike.Target, out var center, out var ex, out var ey);
            bool friendly = ViewOwner >= 0 && !sim.AreHostile(ViewOwner, strike.Team);
            var glow = friendly ? new Color("85caff") : new Color("ff9f78");
            var cloud = center + new Vector2(0, -116);
            float strength = Mathf.Clamp(1 - (strike.Activates - sim.Time) / Simulation.StormBuildUp, 0, 1);
            EffectArt.DashedRim(this, center, ex, ey, Simulation.StormRadius, glow, 1.8f, sim.Time * .18f);
            WorldLabel(cloud + Vector2.Up * 13, Loc.T(warning ? "STORM INCOMING" : "LIGHTNING STORM"), 13, glow, center, true);
            EffectArt.Cloud(this, cloud, glow, new Color("242b48"), .38f + .58f * strength, 63);
            if (warning)
            {
                if (sim.Get(strike.Caster) is {} tower && CanView(tower) && ViewerVisible(strike.Target))
                {
                    var coil = SurfacePoint(tower.Position) + (ShapedAnchor(tower.Kind, tower.Faction, "electrode") ?? new Vector2(0, -68));
                    EffectArt.Bolt(this, coil, cloud, glow, Colors.White, (int)(sim.Time * 5) + tower.Id, .7f);
                }
                continue;
            }
            float pulseAge = sim.Time - (strike.NextPulse - Simulation.StormPulseInterval);
            if (strike.Pulses <= 0 || pulseAge < 0 || pulseAge >= .65f) continue;
            // This angle is also used by StrikeStorm and the scorch pass beneath the units.
            var impact = EffectArt.At(center, ex, ey, Simulation.StormRadius * .45f, strike.Pulses * 2.399f);
            if (pulseAge < .24f)
                EffectArt.Bolt(this, cloud, impact, glow, Colors.White, strike.Caster + strike.Pulses, 2.2f);
            EffectArt.Impact(this, impact, ex, ey, 1.5f, glow, pulseAge, .65f);
        }
        if (targetingStorm && CanAimOffensivePower && InOffensivePowerField(mouse))
        {
            var color = SignalStormControl ? new Color("c7a4ff") : new Color("91d8ff");
            string label = SignalStormControl ? "Signal storm READY [V]" : "CLICK TO MARK / LIGHTNING STORM";
            DrawSupportRing(Unproject(mouse), color, Loc.T(label),
                SignalStormControl ? Simulation.SignalStormRadius : Simulation.StormRadius);
        }
    }
}
