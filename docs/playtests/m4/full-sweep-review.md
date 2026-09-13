# Complete local release sweep

Source `993538b`, exported binary source `23410bd` (intervening commit updates candidate documentation). Command: `python3 -u tools/verify_release.py --native --determinism`. The run terminated with exit 1: 21/22 gates passed.

Passed: asset inventory, sprite files, localization, documentation/flag index, 1298 rules, replay benchmark, superweapons, strike aircraft, terrain, camera render, menus/overlays, review panels, debrief, manual, 22-case tutorial flow, naval training, music, quit, extracted native archive and determinism (87 scripted result lines identical across two completed runs).

Failed: native UI layout audit, specifically `AuditRa2Controls`: “Left edge did not scroll left”. `EdgeScrollAt` deliberately returns when the window lacks focus. Recent native performance runs also received zero focused frames, so focus is a plausible cause, but this run did not record focus at the failing assertion. It is not proven to be solely environmental, and the gate remains failed. Do not bypass the production focus condition to manufacture a pass. A focused reproduction or assertion-time state is needed.

The other UI tests and screenshots do not override this failure. Similarly, this sweep does not cover subjective art/balance acceptance or the pending focused dense aircraft/model performance gate. Raw evidence: `full-sweep-993538b.log`. Earlier progress updates listing only recent passing gates missed this earlier failure; the final sweep status here is authoritative.
