// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// ResizeLayoutAudit.cs — 验证窗口缩放后的布局边界。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditResizeLayout。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// The battle layout has to survive every window size a player can create, not just the one the developer
// happened to run at. A hard-coded screen point in an audit already broke the packaged verification once,
// and the sidebar's lower controls are positioned from the bottom edge, so this sweep checks the real
// player-facing panels and the mouse-to-world mapping at several sizes.
public partial class Main
{
    private async System.Threading.Tasks.Task AuditResizeLayout()
    {
        var window=GetWindow();
        bool previousFocusPreference=pauseWhenUnfocused;
        pauseWhenUnfocused=false; // Window resizing is separate from the dedicated focus-pause audit.
        var previousSize=window.Size;var previousMode=window.Mode;
        // Headless runs (the packaged archive verification) have no real window: the mode cannot leave
        // Minimized and sizes do not apply, so those runs verify the panels and the click mapping at the
        // single content size they do have instead of pretending to sweep.
        bool headless=DisplayServer.GetName()=="headless";
        // The project stretches with canvas_items/expand, so the layout lives in *content* coordinates and
        // the content size only changes when the window's aspect ratio differs from the 16:10 base. The
        // sweep therefore spans aspect ratios rather than pixel sizes: 16:9, ultra-wide 21:9, 4:3, 5:4 and a
        // small 4:3 window.
        var sizes=new[]{new Vector2I(1920,1080),new Vector2I(2560,1080),new Vector2I(1600,1200),new Vector2I(1280,1024),new Vector2I(1024,768)};
        try
        {
            // The game starts fullscreen (project setting mode=3) and macOS needs real time to leave the
            // fullscreen space, so windowed mode is established with a timer-backed retry before any size
            // is asserted.
            if(!headless)
            {
                await WaitForWindowMode(Window.ModeEnum.Fullscreen);
                displayModeButton.EmitSignal(Button.SignalName.Pressed);
                var transition=displayModeTransition;
                ToggleFullscreen();
                if(!ReferenceEquals(transition,displayModeTransition))
                    throw new Exception("Repeated fullscreen input started a competing transition");
                await transition;
                if(window.Mode!=Window.ModeEnum.Windowed)
                    throw new Exception("Fullscreen control did not reach windowed mode");
                displayModeButton.EmitSignal(Button.SignalName.Pressed);
                await displayModeTransition;
                if(window.Mode!=Window.ModeEnum.Fullscreen)
                    throw new Exception("Display control did not return to fullscreen");
                displayModeButton.EmitSignal(Button.SignalName.Pressed);
                await displayModeTransition;
                if(window.Mode!=Window.ModeEnum.Windowed||displayModeButton.Disabled)
                    throw new Exception("Display control did not finish its second windowed transition");
                GD.Print("DISPLAY_TRANSITION_OK: actual display control roundtrip, repeated input serialized");
            }
            running=true;paused=false;menu.Visible=false;sidebar.Visible=true;result.Visible=false;
            var applied=new System.Collections.Generic.List<string>();
            foreach(var size in headless?new[]{window.Size}:sizes)
            {
                if(!headless)window.Size=size;
                // A resize only lands after real frames, and the viewport follows it in canvas_items
                // stretch mode. Asserting against an unchanged ScreenSize would make this sweep vacuous.
                for(int settle=0;settle<6;settle++)
                {
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    ApplyResponsiveLayout();UpdateEconomyUI();_Process(0);
                }
                if(!headless&&(Math.Abs(window.Size.X-size.X)>2||Math.Abs(window.Size.Y-size.Y)>2))
                    throw new Exception($"Window refused to resize to {size}; it is {window.Size} in mode {window.Mode}");
                if(ScreenSize.X<640||ScreenSize.Y<400)
                    throw new Exception($"Content area collapsed to {ScreenSize} for a {size} window");
                applied.Add($"{size.X}x{size.Y}->{ScreenSize.X:F0}x{ScreenSize.Y:F0}");
                var viewport=new Rect2(Vector2.Zero,ScreenSize);
                // Every player-facing panel must sit inside the window.
                foreach(var (name,control) in new (string,Control)[]
                    {
                        ("sidebar",sidebar),("bottom HUD",bottomHud),("resource strip",hud),("build tab",buildTab),("train tab",trainTab),
                        ("queue readout",queueInfo),("selection caption",selectionCaption),("selection help",selectionHelp),
                        ("army control",armyControlButton),("AI control",aiControlButton),("hold control",holdControlButton),
                        ("repair control",repairControlButton),("salvage control",salvageControlButton),
                        ("unit AI level",unitAiLevelButton),("retreat policy",retreatPolicyButton),("cancel control",cancelControlButton),
                    })
                {
                    if(control==null)continue;
                    var rect=control.GetGlobalRect();
                    if(rect.Size.X<=0||rect.Size.Y<=0)continue;
                    if(!viewport.Encloses(rect))
                        throw new Exception($"At {size.X}x{size.Y} the {name} leaves the window: rect={rect} viewport={viewport.Size}");
                }
                // The battlefield rectangle must stay usable and the bottom HUD must not cover it.
                if(BattleRight<360||BattleBottom<240)
                    throw new Exception($"At {size.X}x{size.Y} the battlefield collapsed to {BattleRight}x{BattleBottom}");
                if(bottomHud.Visible||Mathf.Abs(BattleBottom-ScreenSize.Y)>.1f)
                    throw new Exception($"At {size.X}x{size.Y} the battlefield is not full-height or the retired bottom HUD is visible");
                // Mouse to world and back must round-trip, and a right click there must still reach the
                // unit: this is the mapping a player actually uses after resizing the window.
                var probe=new Vector2(BattleRight*.5f,80+(BattleBottom-80)*.5f);
                var world=Unproject(probe);var back=Project(world);
                if(back.DistanceTo(probe)>1.5f)
                    throw new Exception($"At {size.X}x{size.Y} projecting {world} gave {back}, expected {probe}");
                var tank=sim.Units.Where(u=>u.Team==0&&u.Ready&&!u.Building).OrderBy(u=>u.Id).First();
                selected.Clear();selected.Add(tank.Id);tank.LockUntil=0;
                var goal=Simulation.Cell(world);var click=Project((Vector2)goal);
                int revision=tank.Revision;
                _UnhandledInput(new InputEventMouseButton{Position=click,ButtonIndex=MouseButton.Right,Pressed=true});
                _UnhandledInput(new InputEventMouseButton{Position=click,ButtonIndex=MouseButton.Right,Pressed=false});
                if(tank.Revision==revision)
                    throw new Exception($"At {size.X}x{size.Y} a right click at {click} (cell {goal}) issued no order");
            }
            // A sweep that never changes the content size would prove nothing.
            var contentSizes=applied.Select(entry=>entry[(entry.IndexOf("->",System.StringComparison.Ordinal)+2)..]).Distinct().Count();
            if(!headless&&contentSizes<3)
                throw new Exception($"Window sweep produced only {contentSizes} distinct content sizes: {string.Join(", ",applied)}");
            // Overlays opened at the smallest size must fit too.
            if(!headless)window.Size=sizes[0];
            for(int settle=0;settle<6;settle++){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);ApplyResponsiveLayout();_Process(0);}
            bool previousPaused=paused;
            ShowMapPicker();
            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(mapPicker.GetChildren().OfType<Control>().First().GetGlobalRect()))
                throw new Exception($"The map picker leaves the content area at {ScreenSize}");
            MapPickerCancel();
            ToggleFieldManual();
            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(fieldManual.GetChildren().OfType<Control>().First().GetGlobalRect()))
                throw new Exception($"The manual panel leaves the content area at {ScreenSize}");
            ToggleFieldManual();
            ShowReplayBrowser();
            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(replayBrowser.GetChildren().OfType<Control>().First().GetGlobalRect()))
                throw new Exception($"The replay browser leaves the content area at {ScreenSize}");
            replayBrowser.Visible=false;
            paused=previousPaused;
            GD.Print($"RESIZE_LAYOUT_OK {(headless?"headless single size":"window sizes")} ({string.Join(", ",applied)}), sidebar/HUD/controls inside the window, battlefield and click mapping intact");
        }
        finally
        {
            pauseWhenUnfocused=previousFocusPreference;
            if(!headless)
            {
                await WaitForWindowMode(previousMode);
                if(previousMode==Window.ModeEnum.Windowed)window.Size=previousSize;
            }
            for(int settle=0;settle<6;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            ApplyResponsiveLayout();
            if(!headless&&previousMode==Window.ModeEnum.Windowed&&
                (Math.Abs(window.Size.X-previousSize.X)>2||Math.Abs(window.Size.Y-previousSize.Y)>2))
                throw new Exception($"Resize audit could not restore the window: {window.Size} instead of {previousSize}");
            GC.KeepAlive(sizes);
        }
    }
}
