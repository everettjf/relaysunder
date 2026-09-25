# Current player guide in Mac archive

September 9, 2026. Replaced the bundled LOCAL_BUILD/READ_ME historical progress notes with a current English player guide: startup/training, three maps, 64-unit shared population, contextual sidebar, temporary menu suspension, full-width HiDPI layout, combined arms, faction support, previous-save recovery and optional local model setup. Removed incorrect statements that the field manual, quit confirmation, naval training and Metal renderer were absent from the archive. Repository README also corrects the old two-map/24-unit/letterboxing and unimplemented aircraft/missile claims.

The existing verified application was repackaged without rebuilding or changing the game binary. The ZIP's READ_ME.md was compared byte-for-byte with docs/LOCAL_BUILD.md and checked for current map, population, menu, backup and training statements. Independent archive verification passed 601 self-tests, UI/lifecycle checks, all six tutorial cases, checksum/CRC and signature. Evidence: player-guide-archive.log.

Archive packaged 2026-09-09T16:52:34.314862+00:00; SHA256 a353dcee48c8d974a286c2c6097c0f4d3ce95b6680296c480bea68ecbd020d13. Current game code is the prior tutorial-flow build. This is a delivery-documentation correction, not a new gameplay feature or completion of release gates.
