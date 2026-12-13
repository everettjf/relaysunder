// SuperweaponPowersUI.cs — 管理时空室与力场发生器的按钮、瞄准输入和战场标记。
// 学习顺序：先看 SuperweaponPowers 的施放规则，再看 MainInput 的事件顺序与 EffectGround 的地表绘制。
// 使用方式：Main 在游戏线程持有瞄准状态；点击经由战斗命令提交，绘制只读取当前模拟时间与观察者可见状态。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;

namespace SignalFront;

public partial class Main
{
    private Button chronoButton = null!;
    private Button fieldButton = null!;
    private bool targetingChrono, targetingField;

    private void SetupChronoFieldButtons()
    {
        chronoButton = ButtonAt(ui, "Chrono chamber [T]", new(205, 207), new(300, 32),
            () => BeginChronoField(BattlePower.Chrono));
        chronoButton.TooltipText = Loc.T("A charged chrono chamber shifts the six nearest ground units to visible terrain after a two-second build-up. The arrival point and every unit that will move are marked first; arrivals are briefly stunned. Costs no credits to fire.");
        chronoButton.Visible = false;

        fieldButton = ButtonAt(ui, "Field emitter [B]", new(205, 241), new(300, 32),
            () => BeginChronoField(BattlePower.Field));
        fieldButton.TooltipText = Loc.T("A charged field emitter raises a dome over four tiles for twelve seconds: friendly units and buildings inside take no damage at all. Costs no credits to fire. The emitter can be destroyed to collapse it early.");
        fieldButton.Visible = false;
    }

    private bool CanShowChronoField => running && tutorial == null && !navalTraining && !drillMode &&
        !IsParticipantSpectator && replayUi.Session == null;

    private void UpdateChronoFieldButtons()
    {
        if (chronoButton == null || fieldButton == null) return;
        chronoButton.Visible = CanShowChronoField && sim.ChronoChamber(LocalOwner) != null;
        fieldButton.Visible = CanShowChronoField && sim.FieldEmitter(LocalOwner) != null;
        if (!chronoButton.Visible) targetingChrono = false;
        if (!fieldButton.Visible) targetingField = false;

        if (chronoButton.Visible)
        {
            bool ready = sim.ChronoReady(LocalOwner);
            chronoButton.Disabled = BattleSuspended || sim.Finished || !ready;
            chronoButton.Text = ready ? Loc.T("Chrono READY [T]") :
                Loc.F("Chrono charging {0}% [T]", ChronoFieldChargePercent(sim.ChronoCharge(LocalOwner), Simulation.ChronoChargeSeconds));
        }
        if (fieldButton.Visible)
        {
            bool ready = sim.FieldReady(LocalOwner);
            fieldButton.Disabled = BattleSuspended || sim.Finished || !ready;
            fieldButton.Text = ready ? Loc.T("Field READY [B]") :
                Loc.F("Field charging {0}% [B]", ChronoFieldChargePercent(sim.FieldCharge(LocalOwner), Simulation.FieldChargeSeconds));
        }
    }

    private static int ChronoFieldChargePercent(float seconds, float required) =>
        Mathf.FloorToInt(100f * Mathf.Clamp(seconds / required, 0, 1));

    private void BeginChronoField(BattlePower power)
    {
        if (!CanShowChronoField || BattleSuspended || sim.Finished) return;
        bool chrono = power == BattlePower.Chrono;
        // Hotkeys can mark a site during charging. The command reports the current refusal on click.
        if ((chrono ? sim.ChronoChamber(LocalOwner) : sim.FieldEmitter(LocalOwner)) == null) return;

        placing = null;
        attackMove = false;
        dragging = false;
        SetBuildingCursorMode(BuildingCursorMode.None);
        targetingSupport = targetingStorm = targetingWarhead = false;
        targetingChrono = chrono;
        targetingField = !chrono;
        lastEvent = Loc.T(chrono ? "Click visible terrain to shift your nearest units there. Esc cancels." :
            "Click visible terrain to raise the dome there. Esc cancels.");
    }

    private bool ChronoFieldBattlePoint(Vector2 screen) =>
        screen.X >= 0 && screen.X < BattleRight && screen.Y > 95 && screen.Y < BattleBottom;

    // The command resolves ownership and visibility at click time. Leave a refused aim active for another click.
    private bool ChronoFieldInput(InputEvent input)
    {
        if (!CanShowChronoField || BattleSuspended || sim.Finished) return false;
        if (input is InputEventKey { Pressed: true, Echo: false } key && key.Keycode is Key.T or Key.B)
        {
            BeginChronoField(key.Keycode == Key.T ? BattlePower.Chrono : BattlePower.Field);
            return true;
        }
        if (!targetingChrono && !targetingField) return false;
        if (input is InputEventMouseMotion motion)
        {
            mouse = motion.Position;
            return true;
        }
        if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            targetingChrono = targetingField = false;
            return true;
        }
        if (input is not InputEventMouseButton { Pressed: true } click) return false;
        if (click.ButtonIndex == MouseButton.Right)
        {
            targetingChrono = targetingField = false;
            CancelRightButtonGesture();
            swallowRightRelease = true;
            return true;
        }
        if (click.ButtonIndex != MouseButton.Left || !ChronoFieldBattlePoint(click.Position)) return false;
        var power = targetingChrono ? BattlePower.Chrono : BattlePower.Field;
        if (battle.Commands.Execute(new PowerCommand(LocalOwner, power, Unproject(click.Position)), out lastEvent))
            targetingChrono = targetingField = false;
        return true;
    }

    private void DrawChronoChamber(Unit unit, Vector2 p, Color owner, Color tint)
    {
        var shell = new Color("534a65") * tint;
        var brass = new Color("e3cb99") * tint;
        var plasma = new Color("cbabff") * tint;
        float charge = Mathf.Clamp(sim.ChronoCharge(unit.Team) / Simulation.ChronoChargeSeconds, 0, 1);
        Diamond(p, 34, 16, shell.Darkened(.42f));
        Diamond(p + new Vector2(0, -6), 34, 16, shell);
        var hub = p + new Vector2(0, -39);
        for (int side = -1; side <= 1; side += 2)
        {
            var foot = p + new Vector2(24 * side, -2);
            var crown = hub + new Vector2(18 * side, 1);
            DrawLine(foot, crown, shell.Darkened(.4f), 9, true);
            DrawLine(foot + Vector2.Up * 3, crown, brass, 3, true);
            DrawCircle(crown, 5, shell.Lightened(.22f));
        }
        var ring = EffectArt.Loop(hub, new(19, -4), new(0, 18), 1, 36);
        DrawPolyline(ring, shell.Darkened(.48f), 7, true);
        DrawPolyline(ring, brass, 2, true);
        var inner = EffectArt.Loop(hub, new(14, -3), new(0, 13), 1, 32);
        DrawPolyline(inner, new Color(plasma, .28f + .72f * charge), 2, true);
        DrawCircle(hub, 2 + charge * 4, plasma);
        DrawSuperweaponCharge(p, charge, owner, plasma);
    }

    private void DrawFieldEmitter(Unit unit, Vector2 p, Color owner, Color tint)
    {
        var metal = new Color("426576") * tint;
        var light = new Color("9ae5ff") * tint;
        float charge = Mathf.Clamp(sim.FieldCharge(unit.Team) / Simulation.FieldChargeSeconds, 0, 1);
        Diamond(p, 29, 15, metal.Darkened(.36f));
        Diamond(p + new Vector2(0, -7), 29, 15, metal);
        var rim = p + new Vector2(0, -19);
        var shell = new Vector2[19];
        for (int i = 0; i < shell.Length; i++)
        {
            float angle = Mathf.Pi * i / (shell.Length - 1);
            shell[i] = rim + new Vector2(23 * Mathf.Cos(angle), -34 * Mathf.Sin(angle));
        }
        DrawColoredPolygon(shell, metal.Lightened(.15f));
        DrawEllipse(rim, new(23, 6), metal.Darkened(.2f));
        DrawPolyline(shell, light, 2, true);
        DrawPolyline(EffectArt.Loop(rim, new(23, 0), new(0, 6), 1, 32), light, 2, true);
        for (int i = 1; i < 4; i++)
        {
            float h = i / 4f;
            float width = 23 * Mathf.Sqrt(1 - h * h);
            var band = EffectArt.Loop(rim + Vector2.Up * (34 * h), new(width, 0), new(0, 3), 1, 30);
            DrawPolyline(band, new Color(light, .25f + .55f * charge), 1.5f, true);
        }
        var tip = rim + new Vector2(0, -42);
        DrawLine(rim + new Vector2(0, -34), tip, light, 2, true);
        DrawCircle(tip, 2 + 2 * charge, light);
        DrawSuperweaponCharge(p, charge, owner, light);
    }

    // EffectBasis anchors the markers to elevated terrain. Resolve travellers for display as the rules do,
    // since the six closest units may change between the warning and arrival.
    private void DrawChronoField()
    {
        if (!running) return;
        foreach (var shift in sim.ChronoShifts)
        {
            float remaining = shift.Activates - sim.Time;
            if (remaining < 0 || !ViewerVisible(shift.Target)) continue;
            var glow = shift.Team == LocalOwner ? new Color("bda6ff") : new Color("ff9a7a");
            EffectBasis(shift.Target, out var center, out var ex, out var ey);
            float fraction = Mathf.Clamp(remaining / Simulation.ChronoBuildUp, 0, 1);
            DrawPolyline(EffectArt.Loop(center, ex, ey, 1 + 2 * fraction, 48), glow, 2.8f, true);
            DrawPolyline(EffectArt.Loop(center, ex, ey, 3, 48), new Color(glow, .58f), 1.6f, true);
            WorldLabel(center + new Vector2(0, -32), Loc.T("CHRONO ARRIVAL") + $" / {remaining:0.0}s", 12, glow, center);
            DrawChronoTravellers(shift.Team, shift.Target, glow);
        }
        foreach (var field in sim.Fields)
        {
            float remaining = field.Until - sim.Time;
            if (sim.Time < field.From || remaining <= 0 || !ViewerVisible(field.Center)) continue;
            var glow = field.Team == LocalOwner ? new Color("8fd0ff") : new Color("ff9a7a");
            EffectBasis(field.Center, out var center, out var ex, out var ey);
            EffectArt.Dome(this, center, ex, ey, Simulation.FieldRadius, glow, Mathf.Clamp(remaining, 0, 1), sim.Time);
            WorldLabel(center - new Vector2(0, ex.Length() * 3.2f), Loc.T("AEGIS FIELD") + $" / {Mathf.CeilToInt(remaining)}s", 12, glow, center);
        }
        if ((!targetingChrono && !targetingField) || !ChronoFieldBattlePoint(mouse)) return;
        var target = Unproject(mouse);
        if (!ViewerVisible(target)) return;
        EffectBasis(target, out var preview, out var x, out var y);
        var color = targetingChrono ? new Color("bda6ff") : new Color("8fd0ff");
        float radius = targetingChrono ? 3 : Simulation.FieldRadius;
        DrawPolyline(EffectArt.Loop(preview, x, y, radius, 48), color, 2, true);
        if (targetingChrono)
        {
            DrawPolyline(EffectArt.Loop(preview, x, y, Simulation.ChronoRange, 80), new Color(color, .29f), 1.2f, true);
            DrawChronoTravellers(LocalOwner, target, color);
        }
        WorldLabel(preview + new Vector2(0, -28), Loc.T(targetingChrono ? "CLICK TO SHIFT / CHRONO" : "CLICK TO RAISE / FIELD"), 12, color, preview);
    }

    private void DrawChronoTravellers(int team, Vector2 target, Color color)
    {
        foreach (var unit in sim.ChronoMovers(team, target))
        {
            if (!CanView(unit)) continue;
            EffectBasis(unit.Position, out var at, out var ex, out var ey);
            DrawPolyline(EffectArt.Loop(at, ex, ey, .64f, 24), color, 2, true);
            DrawLine(at, at + new Vector2(0, -20), new Color(color, .6f), 1.5f, true);
        }
    }
}
