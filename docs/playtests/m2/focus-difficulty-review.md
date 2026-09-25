# Three-map difficulty sweep

Source `d30099f`, fortified scripted player, ordinary resources, local rules, three focus maps × two player factions × Relaxed/Standard/Veteran. The benchmark process completed 18 cases, but only 17 games ended. This is a failure of full match coverage, not 18 passing matches.

Relaxed / Mesa Shelf / Veil reached the 900-second cap with neither core damaged. Opponent miners report full cargo and no refinery, while missile carriers await targets. This suggests an economy/recovery issue but is not yet a complete diagnosis. A second map-specific six-case run reproduced the state and saved the complete snapshot at `tests/fixtures/mesa-relaxed-economy-stall.json`.

Raw sweep: `focus-difficulty-review.log`. The remaining 17 ended through gameplay. Do not infer a human difficulty rating from this scripted policy, or skip the failed Relaxed case because Standard passes. Next action: restore the snapshot and inspect legal refinery rebuilding, available salvage funds and mission recovery. M1/M2 acceptance remains open.
