# Offline strike-aircraft missions

Baseline source: `3eca1a5`. The saved Mesa failure contains a healthy Skyhammer and Marauder still on production rally orders. TickHybridAi only supplied a raid mission to Hornets. The computer now assigns these two strike roles an advance mission after rally arrival (including the existing clearance tolerance) or pending idle state. Explicit player/model orders and critical-health recovery remain outside this rule.

Build passes with six existing warnings. Full rules pass: TESTS_OK 1304, including six new mission/player-hold/critical-health checks. The first sandboxed rules attempt could not write its test replay into Godot user data; the authorized rerun completed successfully.

Mesa fortified rules-only difficulty rerun:

| Difficulty | Player faction | Seconds | Finished |
| --- | --- | --- | --- |
| Relaxed | Bastion | 616 | True |
| Relaxed | Veil | 900 | False |
| Standard | Bastion | 415 | True |
| Standard | Veil | 589 | True |
| Veteran | Bastion | 464 | True |
| Veteran | Veil | 421 | True |

The Relaxed/Veil match remains unfinished. Its computer economy now expands and retains a refinery rather than reproducing the prior full-cargo/no-refinery state, but this is not full recovery acceptance. Investigate the remaining force composition, squad thresholds and scouting before claiming a resolved long-match failure. Do not inject funds or force a winner. Raw evidence: `strike-standing-mission-mesa.log` and `strike-standing-mission-rules.log`.
