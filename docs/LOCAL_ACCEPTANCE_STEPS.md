# Local candidate: focused desktop checks

Use the exact app and ZIP identified in [PLAYTEST_CANDIDATE.md](PLAYTEST_CANDIDATE.md). These steps address checks the automated desktop could not certify; they do not declare all milestones complete.

## 1. Focus and camera (about two minutes)

1. Open Signal Front.app from Finder on an unlocked Mac desktop. Start a new Rules only skirmish; avoid Continue if you want to preserve your existing session.
2. Click empty battlefield ground. Move the pointer against the left edge, halfway down and below the minimap. The terrain should move right as the camera pans left. Repeat at the right battlefield edge immediately before the sidebar, then at top/bottom.
3. Verify sidebar hovering and minimap interaction do not trigger unwanted edge scrolling. Test right-drag, arrow keys and Home as alternate camera controls.
4. Switch to another app: the background game must not keep edge-scrolling. Return by clicking the game and try again.
5. Report whether scrolling fails only after switching apps, only in fullscreen, or from first launch. Include Mac/macOS and display resolution. A passing mouse click alone does not prove continuous edge input works.

## 2. Short play session

Complete Guided Training, then two matches with different factions, including Tempest Coast. In one match save, quit, reopen and load. Check construction spacing, readable unit selection, aircraft orders after bombing, visible warnings, sound balance and victory/defeat flow. Capture the build, map, faction, difficulty, rules/model mode and reproduction steps for failures.

## 3. Focused dense performance (development checkout)

Only after the focus check succeeds, with other heavy work stopped, run from the repository in Terminal:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --render-performance --full-armies --expanded-theater --strike-air-workload --autonomous-scouts --defense-heavy --runtime-cadence --native-resolution --long-performance > /private/tmp/signal-front-focused-performance.log 2>&1
```

Keep the game focused throughout; do not change resolution or run local inference during this first rules-only sample. Return the log after the window exits. We will verify its actual resolution, focus sample counts, frame-time distribution and errors before accepting it. P95 target is 20 ms on the development Mac; unfocused or low-resolution samples do not satisfy the native target. This short sample is not sustained model-concurrent acceptance; longer testing follows only when the baseline is valid.

The model comparison remains separate: use a small installed model first, and record its exact name. Existing 7B measurements showed rendering contention, so it is not the default performance baseline. No credentials, Steam account or notarization are required for these local checks.
