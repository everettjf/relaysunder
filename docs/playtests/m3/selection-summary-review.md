# Mixed selection composition

Baseline `0219c43`. The selection caption tooltip previously described only the first living unit even for mixed selections. It now lists each selected friendly mobile kind and count, using its existing localized unit name; single-unit details remain unchanged. The caption already reports the total count, so no new persistent battlefield panel is added.

The native sidebar audit verifies a Hornet/Kestrel selection reports both groups and removes a dead member from the detail. It passes placement, production and idle contexts. An initial run stopped at a stale assertion about the removed bottom HUD; the assertion now enforces the current full-height battlefield and hidden bottom HUD, matching ResizeLayoutAudit. Final run exits 0: RESPONSIVE_SIDEBAR_OK. Build passes with six existing warnings. Text content is asserted; this is not a native hover-tooltip screenshot or full dense-aircraft usability acceptance.

Evidence: `selection-summary-render.log`. Existing package predates this tooltip and relay-label change; re-export at final candidate freeze.
