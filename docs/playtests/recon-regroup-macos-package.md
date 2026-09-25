# Reconnaissance and regroup Mac checkpoint

Updated `dist/Signal Front.app` and `dist/Signal Front-macOS-local.zip` with current Tactical scout patrol, observed-AA routing, idle planning backoff, smoothed routes, player Tactical missile positioning, computer reserve regrouping/defense integration, friendly path previews over fog, settings-save recovery, shell-warning discovery and current English guidance.

Manifest: version 0.1.0, Godot 4.7.2 .NET, .NET 8.0.25 arm64/x86_64, built `2026-09-09T14:21:11.260045+00:00`, local ad-hoc signature, not notarized.

ZIP SHA256: `6b8e047073ac7a994284ec2eb14fed8b23f7931a1053a1432be846bb0f854628`.

Export exited 0 with TESTS_OK 570. Final ZIP independently extracted outside the repository and passed checksum, CRC, required files, strict deep signature validation, 570 standalone simulation tests and the full UI audit. The verifier additionally requires SETTINGS_SAVE_RECOVERY_OK and AUDIO_VISIBILITY_OK, both present in actual extracted-app output. Verification exited 0. Evidence: `recon-regroup-macos-export.log`, `recon-regroup-macos-archive.log`, `recon-regroup-macos-tests.log`, `recon-regroup-macos-ui.log`.

No player quicksave was used. This is a development checkpoint, not a release candidate. Native complete-match and Intel/clean-machine validation were not repeated for this archive; source-level native rendering and scripted match evidence remain separate. Windows package still predates these changes. Release balance, cohesive art and public-distribution gates remain open.
