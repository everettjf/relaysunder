# Signal Front — Windows x64 development build

This is an unsigned cross-exported development build. It has not yet been run on a real Windows machine. It is not a Steam or public release.

Extract the entire ZIP, then open `Signal Front.exe`. Keep `Signal Front.pck` and `data_RA7_windows_x86_64` beside the executable. The .NET runtime is included. Select **Rules only (no model)** for offline play. Optional Ollama support connects to `http://127.0.0.1:11434`; no model weights are included.

Fullscreen and native canvas rendering are the defaults. F11 switches display mode; F10 opens settings. Right-click orders units, Q releases them to AI, H holds, Space pauses, F5 saves, F9 loads. Choose Tidal Reach for naval combat: a factory unlocks coastal shipyards, which produce and repair frigates. All game text is English.

For diagnostic headless checks, run `verify_windows_runtime.ps1` in PowerShell. It writes logs to a temporary directory outside the game and checks simulation, UI and match lifecycle markers. The script itself still needs Windows execution validation; passing it would not replace display, audio, input or full-match tests. No machine security setting changes are required by these instructions.

Pending Windows checks: clean-machine launch without an SDK, fullscreen/window/HiDPI and input across scaling levels, audio, save/load, complete tutorial and skirmish, optional Ollama connectivity, frame pacing and shutdown. Signing, Steam integration and final game art/balance are also incomplete.

Rebuild on the current Mac development host with `./export-windows.command [official-templates.tpz]`. Requires Godot 4.7.2 .NET and the matching official .NET templates. Packaging checks binary architecture, runtime files, notices, ZIP integrity and checksum; it does not execute Windows code.

Sources: [Godot 4.7.2 downloads](https://godotengine.org/download/archive/4.7.2-stable/), [Windows export documentation](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_windows.html).
