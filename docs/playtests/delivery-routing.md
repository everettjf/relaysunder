# Reachable refinery return routes

Loaded harvesters previously selected the nearest ready refinery by straight-line distance. Although pathfinding could detect that its approaches were sealed, delivery never tried another refinery. This is a source-identified failure; no pre-fix runtime recording is claimed.

Return-route replanning now considers ready allied refineries in distance order and chooses one with a reachable adjacent service position. The existing approach/pathfinding rules determine connectivity. If none is reachable, the worker retains its cargo, stops the failed route and reports an English delivery-route hint. Replanning after 1.2 simulated seconds allows a cleared route or newly available facility to recover automatically. Connectivity searches occur on route replanning rather than every simulation frame. Unit assignments and ownership are preserved.

Four behavioral checks use real movement and cargo accounting: a sealed nearer refinery with a reachable alternative delivers 160; manual ownership/revision survive rerouting; removing the alternative keeps the next 160 cargo aboard without extra income; clearing the obstruction resumes delivery and raises total earned to 320. The full source suite passes 766 checks. Tests use an isolated compact fixture, not a whole-match balance or performance benchmark. Existing full-suite expanded-map and expansion-recovery checks also pass.

Final distribution evidence is recorded in delivery-routing-export.log and delivery-routing-archive.log. Public release acceptance remains incomplete as detailed in RELEASE.md. Automatic ore selection and arbitrary crowd configurations remain separate follow-up areas.
