# Reachable factory rally points and launch exits

The old rally validator checked only destination terrain. A walkable tile completely surrounded by obstacles was accepted; a new regression failed against that implementation. Production also chose the first unoccupied launch tile, even if that tile was isolated while another exit connected to the rally point.

Rally validation now requires a ready production building and a path from at least one suitable exit. Ground units require connected walkable terrain, ships require connected water, and aircraft retain direct flight over ground obstacles. The existing input path preserves the prior rally when validation fails; naval rejection text now explains connected water. Refinery ore assignment continues through its separate mining-specific controls.

When a combat unit completes paid production, it uses the first currently available exit that connects to its rally. If no available exit can reach the destination (for example after a later map obstruction), existing fallback launch behavior is retained rather than silently discarding the completed unit. This is not a guarantee against later dynamic obstruction. Harvesters retain their separately validated ore-production behavior.

Build passed without warnings/errors and all 688 checks passed. Four new rule cases cover isolated walkable destinations, an alternate valid exit, actual paid tank production and arrival through that exit, and connected/disconnected naval rally water. Actual mouse input rejects an isolated destination without changing the old rally, explains the failure, and accepts a connected destination (`PRODUCTION_RALLY_UI_OK`). Existing air, naval, save and production checks also passed.

Six Standard combined-arms scripted matches all ended through core destruction with valid economy/population. Winner and rounded duration match the preceding production-selector build: Ashen Bastion/Veil player wins at 430/533 seconds; Split Bastion/Veil losses at 433/220; Tidal Bastion/Veil losses at 331/422. This demonstrates unchanged results for these normal routes, not general balance or performance acceptance.

Evidence: production-rally-before.log (reproduced failure), production-rally-build.log, production-rally-tests.log, production-rally-ui.log, production-rally-combined.log and production-rally-results.json. Updated Mac packaging and independent extraction are pending at this checkpoint.

The macOS package built at 2026-09-10T01:10:12.243153+00:00 passed independent extraction with 688 standalone checks, actual rally UI/lifecycle checks, six map/faction tutorials, naval training, integrity and signature verification. See production-rally-export.log, production-rally-archive.log and production-rally-archive-ui.log. The package remains an ad-hoc signed development build; broader human play, visual consistency, hybrid latency and release distribution gates remain open.
