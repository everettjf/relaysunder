# Relay communication tower — 2026-09-09

Replaced the relay stick marker with an armored stepped base, faceted communications mast, split ring emitter and team-colored signal strips. Capture progress gets a bounded bar; contested signals use amber. Existing English state text remains, matching the current signal color. Public objective visibility and capture rules are unchanged.

The relay's minimap square formerly drew inside the transformed world pass, where it could appear at the wrong world position and be covered by the later minimap. It now draws in the actual fixed minimap pass. Capture picking covers the tower's visible mast/emitter as well as its base at the current zoom.

Native 4K fixture invokes right-click capture on the emitter at 0.75, 1 and 2.5 zoom, checks manual capture orders, then captures neutral/allied/enemy, half-captured and contested states. This is visual/input coverage, not full human play acceptance. No new raster assets or licenses are introduced.

Final exported app passed the same five-state native rendering and three-zoom capture checks. Independent archive validation passed 614 self-tests, UI, six complete map/faction tutorials including capture, naval training and integrity/signature checks.
