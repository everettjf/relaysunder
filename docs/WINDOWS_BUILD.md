# Signal Front — Windows x64 development build

This is an unsigned cross-exported development build. It has not yet been run on a real Windows machine. It is not a Steam or public release.

Extract the entire ZIP, then open `Signal Front.exe`. Keep `Signal Front.pck` and `data_RA7_windows_x86_64` beside the executable. The .NET runtime is included. Select **Rules only (no model)** for offline play. Optional Ollama support connects to `http://127.0.0.1:11434`; no model weights are included.

Fullscreen and native canvas rendering are the defaults. F11 switches display mode; F10 opens settings. Right-click orders units, Q releases them to AI, H holds, Space pauses, F5 saves, F9 loads. Choose Tidal Reach for naval combat: a factory unlocks coastal shipyards, which produce and repair frigates. All game text is English.

For diagnostic headless checks, run `verify_windows_runtime.ps1` in PowerShell. It writes logs to a temporary directory outside the game and checks simulation, UI and match lifecycle markers. The script itself still needs Windows execution validation; passing it would not replace display, audio, input or full-match tests. No machine security setting changes are required by these instructions.

Pending Windows checks: clean-machine launch without an SDK, fullscreen/window/HiDPI and input across scaling levels, audio, save/load, complete tutorial and skirmish, optional Ollama connectivity, frame pacing and shutdown. Signing, Steam integration and final game art/balance are also incomplete.

## Rebuilding it

On the Mac development host, from the repository root:

```
./export-windows.command .build-cache/godot-templates.tpz
```

The argument is the official `Godot_v4.7.2-stable_mono_export_templates.tpz`; it is checked for the exact
version (`4.7.2.stable.mono`) and its Windows x86_64 templates are unpacked into `.build-cache/windows/`, which
is where `export_presets.cfg` points. The script then imports, exports into a fresh `dist/windows/`, packages
the archive and verifies it, printing:

```
WINDOWS_PACKAGE_STRUCTURE_OK: x64 PE, game data, .NET 8.0.25, notices, ZIP CRC and SHA256; native Windows execution NOT tested
WINDOWS_ARCHIVE_OK: independent extraction, checksum, CRC, safe members, x64 PE, runtime metadata and notices; Windows execution NOT tested
```

To export by hand instead, create the output directory first — **Godot's exporter does not create it** and fails
with `Prepare Template: The given export path doesn't exist`:

```
mkdir -p dist/windows
godot --headless --path . --export-release "Windows Local Test" "dist/windows/Signal Front.exe"
python3 tools/package_windows.py
python3 tools/verify_windows_archive.py
```

The archive is unsigned and native Windows execution remains untested; the packaging checks cover binary
architecture, runtime files and notices, ZIP integrity and checksum, and never execute Windows code. The
current archive was rebuilt from this session's source (91.5 MB, `dist/windows/BUILD.json` records
`version 0.1.0`, `signing unsigned`, `cross-exported development build; Windows runtime unverified`).

Sources: [Godot 4.7.2 downloads](https://godotengine.org/download/archive/4.7.2-stable/), [Windows export documentation](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_windows.html).
