# Current Mac package — 2026-09-09 11:58 UTC

The Mac development app and archive have been refreshed from current source, including native Metal preference, individual rule-AI recovery and naval technology budgeting, ground/naval training, field manual, recruitment/production feedback, building-label routing and shipyard solid-geometry picking.

Artifact: `dist/Signal Front-macOS-local.zip`, version 0.1.0, built 2026-09-09T11:58:41.334342+00:00. SHA256: `439dd9cf57f8a5f49c8de824fe359a383790665925018edbff270d874ad17efc`.

Verification completed:

- Exported standalone application passed 544 simulation checks.
- Final archive was extracted outside the repository. Checksum, ZIP CRC, required files, ad-hoc signature, 544 simulation checks and UI/input/lifecycle audit all passed.
- Archive verification now explicitly requires building/shipyard picking, field manual and production-feedback markers in addition to its existing checks.
- Packaged app launched with its working directory outside the project, reported Metal 4.0 / Forward Mobile / Apple M3 Pro, and exited normally after 30 frames. This is native startup evidence, not a native complete-match or visual inspection.

Evidence: `current-macos-refresh.log`, `current-macos-archive.log`, `current-macos-archive-ui.log`, `current-macos-archive-tests.log`, `current-macos-native-startup.log`.

Both Apple Silicon and Intel runtimes are bundled (.NET 8.0.25), but only Apple Silicon execution was verified. Windows archives remain older. This is still an ad-hoc signed development build; notarization, clean-machine and Windows execution, complete-match balance, consistent visual quality and Steam release gates remain open. Older narrative entries in the bundled LOCAL_BUILD guide are historical rather than descriptions of this package's latest test count.
