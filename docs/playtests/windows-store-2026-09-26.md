# Windows x64 and Store packaging checkpoint — 2026-09-26

Source: remote `main` at `6b48d88`, tested in the `codex/windows-store` worktree on Windows 11 build 26200, Godot 4.7.2 .NET, .NET SDK 10.0.302, and an NVIDIA GeForce RTX 4080 SUPER. The Store packaging and diagnostic sharding edits were uncommitted when the tests ran. All tests below ran on Windows; historical Mac results were not counted.

## Results

- `dotnet run --project tests/PureRules/PureRules.csproj`: `PURE_RULES_OK 15`.
- Python tool unit tests: 20 passed. `verify_architecture.py`, `verify_docs.py`, developer flag index, Debug build, ExportRelease build, and semantic architecture checks passed.
- Godot native import passed. Diagnostic scene self-test: `TESTS_OK 5754`. Terrain route, replay benchmark, headless UI layout and visible-window UI layout audits passed.
- Visible-window menu and camera render audits passed on Windows OpenGL; native fullscreen capture reported 3840 × 2160 window and rendered image pixels. The menu and battlefield captures were visually inspected.
- The guided-training audit covered every one of 46 maps and three playable factions: 138 unique `(map, faction)` `TUTORIAL_FLOW_CASE_OK` records, no missing pairs, no error markers. Five disjoint `RA7_TUTORIAL_MAP_RANGE` runs for maps 19:24, 24:29, 29:34, 34:40 and 40:46 each emitted `TUTORIAL_FLOW_OK` and exited 0. The initial full run had already passed maps 0:18 and map 19/Bastion; the retried overlap was counted once. This is complete coverage across the combined logs, not one uninterrupted full-run marker.
- `--skirmish-benchmark --benchmark-map=0` completed both Standard scripted matches on Ashen Crossing. They simulate entire matches without a model or human input.
- Production Windows x64 export, structural ZIP validation, independent ZIP extraction, and production EXE startup/shutdown smoke test passed. An independently extracted ZIP also launched with `DOTNET_ROOT` set to a nonexistent path; .NET 8.0.29 is bundled.
- Windows SDK MakeAppx created the MSIX and independently unpacked it; every staged file matched by SHA256. The staged manifest registered in Developer Mode and Windows AppsFolder activation launched the game. The test registration was removed.

Final artifacts in `dist/` after re-exporting from the tested source:

| File | Bytes | SHA256 |
| --- | ---: | --- |
| `Orbiraze-Windows-x64-local.zip` | 186008197 | `a9328b9b716ebe24cd9cd5c2d8b805a799da1450cbbd5d30238f904df059c5cf` |
| `Orbiraze-Windows-x64-store-candidate.msix` | 187986569 | `483989eaaad93db696898a08237df7fe6e983b99f333dad17bd75619552c1ed2` |

## Remaining limits

The MSIX uses a local placeholder identity and is unsigned. It requires the exact Partner Center package name and publisher before Store submission. A signed MSIX install on a clean machine, Windows App Certification Kit, human input/audio assessment across display scaling levels, sustained match performance, and live model service tests remain open. The Windows App Certification Kit did not finish in this session. The test machine was not a clean machine and had developer tools installed.
