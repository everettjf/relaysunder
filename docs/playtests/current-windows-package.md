# Current Windows package — 2026-09-09 12:01 UTC

The Windows x64 development archive has been cross-exported from the same gameplay source as the current Mac package. It includes recent AI economy/recovery, tutorial/manual, production feedback, high-resolution display and shipyard interaction changes. macOS-specific Metal settings do not override Windows' Compatibility renderer.

Artifact: `dist/Signal Front-Windows-x64-local.zip`, built 2026-09-09T12:01:11.437368+00:00, version 0.1.0, bundled .NET 8.0.25. SHA256: `75ca4dc1f8ee24a967a01e6863f62986ead83f6f8a2a6bc6cf101f404789ff23`.

Independent extraction passed archive checksum, CRC, safe-member/duplicate checks, required files/notices, x64 PE architecture and runtime metadata consistency. The included PowerShell diagnostic matches current source and now requires shipyard/building picking, field manual and production-feedback markers. Evidence: `current-windows-refresh.log` (`WINDOWS_PACKAGE_STRUCTURE_OK`, `WINDOWS_ARCHIVE_OK`, exit 0).

The export script also creates `dist` before placing its `.gdignore`, fixing first-run failure when that output directory does not exist. Shell syntax validation passed. Prior generated output is still preserved before a fresh export.

No Windows executable or PowerShell script was run here. These are package-structure checks on macOS; Windows native display, input, audio, saves, performance and complete matches remain unverified. The package is unsigned and is not a Steam/public-release build.
