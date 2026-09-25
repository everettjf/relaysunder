# Mac package: Sentinel and scout lifecycle

Built 2026-09-09T14:41:39.787559+00:00, version 0.1.0, Godot 4.7.2 .NET. `dist/Signal Front.app` and `dist/Signal Front-macOS-local.zip` now include scout repair lifecycle coverage, hold-order path clearing, the Sentinel architecture and geometry picking, and relay/Sentinel label clearance.

Archive SHA-256: `9a01a9c6895fadfd943651f71e4bf8ba02c63e141a782cc1b69ef5544c41f3b2`.

Exported application self-tests passed (573). Independent extraction outside the repository passed checksum, CRC, archive member safety, required distribution files, deep strict ad-hoc signature verification, 573 standalone self-tests and the full required UI lifecycle markers. Both export and archive verification exited 0. Logs: `sentinel-macos-export.log`, `sentinel-macos-archive.log`, `sentinel-macos-tests.log`, `sentinel-macos-ui.log`.

Includes .NET 8.0.25 for arm64 and x86_64; runtime execution here covers Apple Silicon only. This remains a local development build, not notarized. Windows archive remains on the earlier regroup checkpoint. Current evidence does not establish clean-machine compatibility, native Windows/Intel execution, full-match balance, or completion of the remaining visual work.
