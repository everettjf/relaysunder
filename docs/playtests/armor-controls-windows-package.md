# Windows armor and controls checkpoint

Cross-exported with local Godot 4.7.2 .NET templates, then packaged and independently extracted/verified. Build completed with zero warnings/errors. The final package includes the 64-unit population cap, water and aircraft rendering work, batched tank armor, producer guidance, mixed producer/troop command routing, and attack-move targeting feedback/cancellation.

Artifact: `dist/Signal Front-Windows-x64-local.zip`. Version 0.1.0, Windows x64, bundled .NET 8.0.25, unsigned. Build manifest timestamp: `2026-09-09T13:20:17.449542+00:00`.

SHA256: `55da8bdd2ca9901b224f57e9a9a9785f27056dd35e62269f11d66b582385a063`.

`export-windows.command` completed successfully. After adding the two recent command audit markers to the bundled PowerShell verifier, `package_windows.py` and `verify_windows_archive.py` were run again; both passed with process exit 0. Checks cover x64 PE headers, required game/runtime files, matching runtime metadata, dependency notices, exact current diagnostic-script bytes, checksum, ZIP CRC, safe archive members and independent extraction.

The diagnostic script now requires `MIXED_PRODUCER_ORDERS_OK` and `ATTACK_MOVE_TARGETING_OK` in addition to existing UI markers. PowerShell and the Windows executable have not been run on Windows. Structural verification does not establish native input, display, audio, performance or full-match behavior. This is a development checkpoint, not a release candidate. The Mac archive remains at its preceding checkpoint.
