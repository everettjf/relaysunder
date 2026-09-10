# Mac armor and controls checkpoint

Updated `dist/Signal Front.app` and `dist/Signal Front-macOS-local.zip` from current source, including batched tank armor, producer guidance, mixed producer/troop orders, and attack-move targeting feedback/cancellation. The preceding 64-unit cap and sea/air rendering changes are retained.

Manifest: version 0.1.0, Godot 4.7.2 .NET, bundled .NET 8.0.25 for arm64 and x86_64; built `2026-09-09T13:21:39.675567+00:00`. Local ad-hoc signature, not notarized.

SHA256: `5008cdb033bd6835c33363c978691502e03b44875e57cf375cb50edb03d29f42`.

Export completed with zero build warnings/errors and 552 exported-game self-tests. The final ZIP was independently extracted into a temporary directory outside the repository; checksum, ZIP CRC, required distribution files, deep strict signature verification, 552 self-tests and the full headless UI audit passed. The archive verifier now additionally requires `MIXED_PRODUCER_ORDERS_OK` and `ATTACK_MOVE_TARGETING_OK`, both present in this archive's actual runtime output.

Evidence: `armor-controls-macos-export.log`, `armor-controls-macos-archive.log`, `armor-controls-macos-tests.log`, `armor-controls-macos-ui.log`. Both export and verification exited 0. User quicksave was not invoked or overwritten. No new native complete-match, Intel Mac or clean-machine run was performed for this checkpoint; earlier source rendering tests cover the armor visual pass separately. Public distribution, overall polish and remaining release gates are open.
