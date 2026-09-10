# Native system quit protection — 2026-09-10

Actual macOS play exposed that Cmd+Q used the engine's automatic quit path, bypassing the in-game unsaved-progress confirmation and orderly audio shutdown. The prior tests invoked RequestQuit directly and did not cover system close requests.

Setup now disables SceneTree.AutoAcceptQuit and connects the main window CloseRequested signal to the existing confirmation flow. Repeated requests while confirmation is open are ignored so the saved pre-dialog pause state is not overwritten. The callback is disconnected only when it was registered; simulation-only runs exit before UI setup. Export self-test validation now also rejects engine ERROR output even if TESTS_OK was printed.

Actual native UI validation on the first corrected package: macOS application-menu Quit showed the confirmation; separately pressing Cmd+Q in a paused new match showed the unsaved-progress warning. Repeated Cmd+Q followed by Keep playing preserved the paused world. A subsequent Quit game confirmation terminated the process, verified read-only without reopening the app. Some batched CUA startup/quit observations relaunched the app; those ambiguous observations were not counted as passes. The final registration-guard correction is covered by the independent package verifier.

The UI audit now asserts AutoAcceptQuit is false, dispatches the actual window close signal twice, checks warning/modal isolation, and verifies cancellation restores both live and already-paused states. Existing immediate quit/music tests still enforce clean shutdown. The final extracted package passed 846 rules, UI/system-close, music/clean shutdown, immediate quit and all tutorial checks with zero engine errors. Final package evidence: `system-quit-archive.log`. Native UI screenshots/actions remain in conversation.

Official implementation reference: https://github.com/godotengine/godot/blob/4.7.2-stable/platform/macos/godot_application_delegate.mm (applicationShouldTerminate sends the main-window close request). Local GodotSharp 4.7.2 documentation also specifies AutoAcceptQuit and Window.CloseRequested behavior.
