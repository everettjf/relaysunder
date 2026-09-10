# Ground relay objective: pacing experiment

Status: experimental diagnostic, disabled in normal play. This investigation passed 695 source checks; its code is now included, still disabled, in the later defense-coverage macOS package (699 checks). Native full-match acceptance of the candidate remains incomplete.

## Why investigate

The design targets a central expansion phase followed by combined arms; direct ground strike groups largely bypass relay ownership. Historical current-rule combined-arms runs finished in 220–533 seconds, with some cores falling less than 20 seconds after first damage. This is a scripted-player observation, not proof that human defense is ineffective. The combined-arms player reserves for economy/air/missiles and uses a bounded ground screen; it does not construct ground defense turrets.

## Candidates

The first candidate redirects a ready group with reachable infantry to the public relay. Up to two rifle/rocket troops capture while armor approaches from the home side. On capture all advance to the core. Five of six matches became shorter, so this version was rejected.

The revised candidate retains up to two infantry as a relay garrison; armor continues its offensive. Surviving guards recapture after ownership loss. Explicit model/manual replacements are preserved; lost capture teams release escorts to regroup. No starting resources, damage, health, recruitment prices, opening timer or victory rules changed.

| Map / player faction | Baseline seconds | Relay then rush | Relay with garrison | Garrison winner |
|---|---:|---:|---:|---|
| Ashen Crossing / Bastion | 430 | 621 | 696 | Player |
| Ashen Crossing / Veil | 533 | 385 | 369 | Player |
| Split Basin / Bastion | 433 | 212 | 217 | Computer |
| Split Basin / Veil | 220 | 207 | 230 | Computer |
| Tidal Reach / Bastion | 331 | 302 | 403 | Computer |
| Tidal Reach / Veil | 422 | 220 | 334 | Computer |

All 12 candidate matches completed through core destruction. Garrison changed three durations upward and three downward, with unchanged winners. All six computer sides captured the relay around 162–166 seconds, but none launched a cruise missile. Both Split Basin cases still ended before four minutes; the 12–18-minute design target is unmet. Tidal garrison runs fielded frigates on both sides. These mixed results do not establish a pacing improvement.

## Verification and decision

Source build passed with zero warnings/errors. Seven new checks cover reachable capture/escort orders, stale response rejection, revision stability, actual saved-team travel/capture/armor continuation, ownership-loss response, capturer-loss regroup and explicit model replacement. The full source suite passed 695 checks. The diagnostic enable flag is intentionally not saved; active saved missions can finish, but new assignments after reload use the normal policy unless diagnostics are re-enabled. This candidate has not undergone native full-match or human play acceptance.

Keep `DiagnosticRelayAssault` false. Run the candidate with `--skirmish-benchmark --combined-arms-player --relay-objective`. Do not promote merely because local behavior tests pass. The next useful comparison is ordinary paid defensive investment against this pressure, with computer technology spending traced, before choosing broader balance changes. Changing route choice alone has not delivered the desired progression.

Evidence: `relay-objective-results.json`, `relay-objective-rush-combined.log`, `relay-objective-garrison-combined.log`, `relay-objective-build.log`, `relay-objective-tests.log`. Baseline: `production-rally-combined.log`; intervening shipped changes were visual/UI only.
