# RelaySunder — Windows x64 build

The Windows build is a self-contained Godot 4.7.2 .NET export. Extract the entire ZIP and run `RelaySunder.exe` with `RelaySunder.pck` and `data_RS_windows_x86_64` beside it. The .NET runtime is included. Rules-only play works offline.

## One-click source launch

Install Godot 4.7.2 **.NET** and .NET SDK 8 or newer, then double-click `run.cmd`. The wrapper runs `run-windows.ps1` without changing machine execution policy. Set `RS_GODOT` or `GODOT_EXE` to the console editor, place the official extracted editor under `tools/godot/`, or add it to PATH. Missing dependencies and build/import failures stop before launching. Logs are saved in `.build-cache`. To pass engine arguments without the interactive error pause, invoke `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./run-windows.ps1 --headless --quit-after 15`.

## Build on Windows

Install the .NET 8 SDK, Godot 4.7.2 .NET editor, its matching Mono export templates, and Python 3. Set `$godot` to the full path of `Godot_v4.7.2-stable_mono_win64_console.exe`, then run from the repository root:

```powershell
$templates = Join-Path $env:APPDATA 'Godot\export_templates\4.7.2.stable.mono'
if ((Get-Content (Join-Path $templates 'version.txt') -Raw).Trim() -ne '4.7.2.stable.mono') { throw 'Wrong templates' }
New-Item -ItemType Directory -Force '.build-cache\windows', 'dist\windows' | Out-Null
Copy-Item (Join-Path $templates 'windows_debug_x86_64.exe') '.build-cache\windows\windows_debug_x86_64.exe'
Copy-Item (Join-Path $templates 'windows_release_x86_64.exe') '.build-cache\windows\windows_release_x86_64.exe'
dotnet build --nologo -c ExportRelease -p:EnableDiagnostics=false
& $godot --headless --path . --editor --import --quit
& $godot --headless --path . --export-release 'Windows Local Test' 'dist/windows/RelaySunder.exe'
python tools/package_windows.py
python tools/verify_windows_archive.py
```

The export directory must exist before calling Godot. The ZIP is `dist/RelaySunder-Windows-x64-local.zip`; `dist/SHA256SUMS-Windows.txt` records its checksum. On macOS, `./export-windows.command` cross-exports the same preset. A structural archive check cannot prove that the game runs on Windows. From an extracted production ZIP, run `verify_windows_runtime.ps1` for a headless startup and shutdown smoke test; its `-Diagnostics` mode is only for a separately built diagnostics-enabled export.

## Windows validation

For a source checkout, run the tests in [CONTRIBUTING.md](../CONTRIBUTING.md), then run Godot's diagnostics on Windows. The self-test scene reports `TESTS_OK`; the UI, route and replay audits report `UI_LAYOUT_OK`, `TERRAIN_ROUTE_AUDIT_OK` and `REPLAY_BENCHMARK_OK`. Run the UI and render audits with a visible window as well as headless. The exported production build excludes diagnostic code; test the exported executable separately.

The full teaching audit runs every map and playable faction. To divide its long Windows run among processes, set `RS_TUTORIAL_MAP_RANGE=start:end` for each process before running Godot with `--tutorial-flow-audit`. The range uses zero-based map indices and an exclusive end; omit the variable for the original full run. Check `TUTORIAL_FLOW_OK` and the exit code for every process, then verify that the combined `TUTORIAL_FLOW_CASE_OK` records cover every map/faction pair. Count retried overlaps only once.

The 2026-09-26 Windows x64 checkpoint from remote commit `6b48d88` passed 5754 Godot self-tests, 15 pure rules, 20 Python tool tests, architecture and documentation checks, native resource import, route/replay/UI audits, visible-window menu and camera captures, native 3840 × 2160 fullscreen pixel checks, the complete 46-map × three-faction guided-training matrix (138 unique cases), two completed scripted Ashen Crossing matches, production build, ZIP extraction and payload verification, and an exported EXE startup/shutdown smoke test. A second smoke test ran the independently extracted ZIP with `DOTNET_ROOT` pointed at a nonexistent directory. The bundled .NET runtime was 8.0.29. See [the Windows checkpoint report](playtests/windows-store-2026-09-26.md) and [Microsoft Store packaging guide](WINDOWS_STORE.md) for evidence and remaining Store gates.

Still required before public release: clean-machine install without development tools, manual fullscreen/window/HiDPI and input checks at multiple scale factors, a full human-played match, sustained frame pacing and audio review, optional model service testing, and Store certification. The local scripts do not sign or upload packages.
