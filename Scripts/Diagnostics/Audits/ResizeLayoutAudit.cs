// SPDX-License-Identifier: GPL-3.0-only
// ResizeLayoutAudit.cs — checks responsive battle controls and map coordinates at multiple aspect ratios.
// Read ResponsiveLayout first. AuditUiLayout awaits this check after attaching the sidebar.
// A native run exercises the window manager. Headless mode checks its single content rectangle.
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

public partial class Main
{
    private async Task AuditResizeLayout()
    {
        var window = GetWindow();
        bool native = DisplayServer.GetName() != "headless";
        var savedSize = window.Size;
        var savedMode = window.Mode;
        var savedContent = ScreenSize;
        var savedPosition = window.Position;
        var shapes = new HashSet<Vector2I>();
        var cases = native ? new Vector2I[] { new(1920, 1080), new(2560, 1080), new(1600, 1200),
            new(1280, 1024), new(1024, 768) } : new[] { savedSize };
        var previousWorld = sim;
        var previousSelection = selected.ToArray();
        var previousOffset = camera.Offset;
        var previousZoom = camera.Zoom;
        bool previousOrders = leftClickOrders, previousPause = paused, previousRunning = running;
        bool previousFocusPolicy = pauseWhenUnfocused;
        var previousEvent = lastEvent;
        try
        {
            // macOS can temporarily remove focus while switching Spaces. Focus-pause has its own
            // audit; these clicks must be accepted as battle commands throughout the resize sweep.
            pauseWhenUnfocused = false;
            running = true;
            sim = new Simulation(expandedMap: false) { ComputerEnabled = false };
            sim.MutableUnits.RemoveAll(u => !u.Building);
            sim.Rocks.Clear();
            sim.Water.Clear();
            var walker = sim.Spawn(LocalOwner, Kind.Infantry, new Vector2(9, 9));
            sim.RefreshVision();
            camera.Zoom = 1;
            leftClickOrders = false;
            paused = false;
            if (native) await WaitForWindowMode(Window.ModeEnum.Windowed);
            foreach (var size in cases)
            {
                if (native)
                {
                    // Native size callbacks can trail a mode change. Read back the actual dimensions.
                    for (int attempt = 0; attempt < 30; attempt++)
                    {
                        if (window.Mode == Window.ModeEnum.Windowed) window.Size = size;
                        await ToSignal(GetTree().CreateTimer(.08), SceneTreeTimer.SignalName.Timeout);
                        if (window.Size == size && window.Mode == Window.ModeEnum.Windowed) break;
                    }
                    if (window.Size != size)
                        throw new InvalidOperationException($"Requested window {size}, measured {window.Size} in {window.Mode} mode");
                }
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                ApplyResponsiveLayout();
                var bounds = new Rect2(Vector2.Zero, ScreenSize).Grow(1);
                foreach (Control control in new Control[] { sidebar, hud, economyHint, readyStructureButton, buildModeButton,
                    trainModeButton, buildTab, trainTab, queueInfo, selectionCaption, selectionHelp,
                    armyControlButton, strategyButton, mapPicker, replayBrowser })
                    Inside(control);
                foreach (var overlay in new[] { fieldManual, mapPicker, replayBrowser })
                {
                    bool visible = overlay.Visible;
                    overlay.Show();
                    try
                    {
                        Inside(overlay);
                        Inside(overlay.GetChildren().OfType<Control>().First());
                    }
                    finally { overlay.Visible = visible; }
                }
                if (bottomHud.Visible) Inside(bottomHud);

                var point = new Vector2(BattleRight * .48f, BattleBottom * .55f);
                if (sidebar.GetGlobalRect().HasPoint(point) || Project(Unproject(point)).DistanceTo(point) > .1f)
                    throw new InvalidOperationException($"Battle click mapping failed at {size} / {ScreenSize}");
                var goal = walker.Position + new Vector2(3, 2);
                camera.Offset = Vector2.Zero;
                camera.Offset = point - Project(goal);
                selected.Clear();
                selected.Add(walker.Id);
                int revision = walker.Revision;
                foreach (bool down in new[] { true, false })
                {
                    using var click = new InputEventMouseButton
                    {
                        ButtonIndex = MouseButton.Right, Position = point, Pressed = down
                    };
                    _UnhandledInput(click);
                }
                if (walker.Revision <= revision || walker.Goal.DistanceTo(goal) > 1.5f)
                    throw new InvalidOperationException($"Resize lost a right-click order at {point}, measured goal {walker.Goal}");
                shapes.Add((Vector2I)ScreenSize);
                GD.Print($"RESIZE_CASE_OK physical={window.Size} canvas={ScreenSize} order={walker.Goal}");

                void Inside(Control control)
                {
                    var rect = control.GetGlobalRect();
                    if (!bounds.Encloses(rect))
                        throw new InvalidOperationException($"{control.Name} bounds {rect} exceed {ScreenSize}");
                }
            }
            if (native && shapes.Count < 3)
                throw new InvalidOperationException($"Only {shapes.Count} different content sizes exercised");
            GD.Print($"RESIZE_LAYOUT_OK {cases.Length} window sizes, {shapes.Count} content sizes, sidebar, dialogs and click mapping");
        }
        finally
        {
            try
            {
                if (native)
                {
                    window.Size = savedSize;
                    if (savedMode == Window.ModeEnum.Windowed) window.Position = savedPosition;
                    await WaitForWindowMode(savedMode);
                    // A restored native size may arrive one frame before Godot's canvas transform.
                    // Keep focus-pause disabled until both agree with the caller's original viewport.
                    for (int attempt = 0; attempt < 30; attempt++)
                    {
                        await ToSignal(GetTree().CreateTimer(.08), SceneTreeTimer.SignalName.Timeout);
                        if (window.Mode == savedMode && window.Size == savedSize && ScreenSize.IsEqualApprox(savedContent)) break;
                    }
                    if (window.Mode != savedMode || window.Size != savedSize || !ScreenSize.IsEqualApprox(savedContent))
                        throw new InvalidOperationException($"Window restore expected {savedMode}/{savedSize}/{savedContent}, measured {window.Mode}/{window.Size}/{ScreenSize}");
                }
            }
            finally
            {
                sim = previousWorld;
                selected.Clear();
                foreach (var id in previousSelection) selected.Add(id);
                camera.Offset = previousOffset;
                camera.Zoom = previousZoom;
                leftClickOrders = previousOrders;
                running = previousRunning;
                lastEvent = previousEvent;
                paused = previousPause;
                pauseWhenUnfocused = previousFocusPolicy;
                ApplyResponsiveLayout();
            }
        }
    }
}
