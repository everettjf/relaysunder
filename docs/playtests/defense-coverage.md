# Defense coverage preview

Turret and photon-array placement/selection now show estimated ground coverage: blue clear cell centers, amber terrain-blocked cell centers. Unexplored endpoints and intervening paths are omitted; no enemy-unit facts contribute to this display. The compact legend appears below the minimap. Selected disabled/unfinished defenses use gray potential coverage; photon arrays also gray out under insufficient power. Turrets continue showing usable coverage at low power because they still fire more slowly. Placement describes potential finished coverage. Actual fire still requires target visibility, range and target compatibility.

Geometry is submitted as one colored triangle array. Cell classifications are refreshed on simulation/origin/kind changes or every quarter game second; camera transforms remain current. Deselecting or choosing another building removes the overlay. No damage, cost, health or default computer policy changed.

Four new standalone checks verify ridge exclusion, exact explored-cell agreement with weapon range/line, invariance to hidden-rock changes, and actual turret damage to a clear target while a visible ridge-blocked target remains unharmed. Source passed 699 checks. Final native 3840 × 2160 selected/placement/low-power/deselection states passed and were visually inspected for selected, placement and low power. The first low-power fixture incorrectly still supplied 100 power; it was corrected to disable the generator before asserting inactivity. No gameplay power rule was changed.

Evidence: `defense-coverage-build.log`, `defense-coverage-tests.log`, `defense-coverage-render.log`, the four `defense-coverage-*.png` states. The motivating full-match evidence and limits are in `fortified-player.md`. Broad visual coherence, sustained performance, human balance and public distribution remain open.

The rebuilt macOS package passed independent archive extraction, 699 standalone checks, UI/lifecycle, all six map/faction tutorials, naval training and integrity/signature verification. See `defense-coverage-archive.log` and `defense-coverage-archive-ui.log`. The diagnostic relay objective remains disabled in normal play.
