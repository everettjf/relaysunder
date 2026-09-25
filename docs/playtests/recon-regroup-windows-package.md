# Reconnaissance and regroup Windows checkpoint

Updated `dist/Signal Front-Windows-x64-local.zip` from current source, matching the gameplay/visual checkpoint of the Mac refresh: Tactical scout patrol and observed-AA routing/backoff/smoothing, player Tactical missile positioning, computer regroup and defense integration, route previews over fog, settings persistence recovery, shell-warning discovery and English guidance.

Manifest: version 0.1.0, Godot 4.7.2 .NET, Windows x64, bundled .NET 8.0.25, built `2026-09-09T14:23:17.424760+00:00`, unsigned.

SHA256: `7b37c8af1ea25ca7824df97b4467a0c377eea968a7c2d37a0db64f8acf079716`.

`export-windows.command` completed with exit 0. Packaging and independent archive extraction verification passed required files, x64 PE headers, runtime metadata, notices, safe/unique archive members, ZIP CRC, checksum and exact current bundled PowerShell script. The script now requires SETTINGS_SAVE_RECOVERY_OK and AUDIO_VISIBILITY_OK in addition to prior markers. Evidence: `recon-regroup-windows-export.log`.

The executable and PowerShell diagnostic have not run on Windows. Mac tests do not establish native Windows display, input, audio, performance or clean-machine compatibility. This remains a cross-exported development build; the release goal is not achieved.
