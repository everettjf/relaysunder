# Strike aircraft visibility repair

Dedicated six-aircraft captures exposed a main-render dispatch omission: Skyhammer, Marauder and Lifter were not routed to DrawWisp, which contains their specialized render dispatch. They could participate in simulation without a visible body. Existing draw audits only proved a frame completed, not that each actor produced visible pixels.

Main now routes these three roles to their specialized path. DrawWisp dispatches them before drawing the common drone body, removing inappropriate rotor overlays from Skyhammer/Lifter and duplicate Marauder rendering. No simulation rules changed.

The rotation audit now additionally isolates these three roles, both teams, and captures four headings. It preserves bases needed by the UI. The first fixture attempt removed bases and failed; that setup was repaired before acceptance. Final run exited 0 with 360 headings and 240 critical views, plus four dedicated captures at 1280×800. The zero-heading capture was inspected: all six aircraft bodies appear with distinct silhouettes; fixed-wing and transport aircraft no longer carry the generic drone overlay. Local screenshots: /private/tmp/ra7-air-review-final; not committed. Evidence: `strike-air-visibility.log`.

This fixes a visible gameplay defect, not full artwork acceptance. The prior exported package lacks the repair and must be refreshed. A pixel-presence assertion would strengthen future automated coverage; current dedicated captures require visual review.
