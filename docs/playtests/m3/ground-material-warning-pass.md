# Ground support materials and warning clarity

Source changes following ea32f62, committed with this record. Utility vehicle boxes previously always drew the same two local side walls, regardless of heading. They now choose camera-facing walls after rotation. Mining and repair vehicles share a warm metal chassis while retaining a brass hopper versus ivory cabin, repair cross/arm, cargo levels and team markings. Siege armor uses the same warm family with visible turret walls; its barrel and muzzle transform remain unchanged.

Native 3840×2160 utility inspection passed both roles and teams, eight saved headings, empty/half/full cargo, game zoom and a 360-heading rendered sweep. The log contains no engine drawing errors. Screenshots at game and close zoom were inspected locally; screenshots are ignored by repository policy, while logs are tracked.

The siege firing review exposed excessive warning overlap: every shell drew both a large projected perimeter and a large screen-space timer ring plus text. The perimeter now uses a thinner translucent stroke, the timer is a small clock, and ordinary allied shells omit repeated text. Hostile shells and cruise missiles retain labels. Existing visible-tile filtering, destinations, impact time and damage rules are unchanged.

Native launch/flight frames were inspected after the warning change; the eight-shell fixture remains readable with fewer overlapping circles. This is a visual improvement, not a claim that dense late-game effects or complete roster art have passed final acceptance. Evidence: `utility-material-rotation.log`, `crawler-warning-render.log`.
