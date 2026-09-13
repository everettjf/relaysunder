# Native interface review

Source changes following b88cfb6, committed with this review. Both 1280×800 windowed and native 3840×2160 fullscreen coastal construction checks passed. The fullscreen render matched the native window size exactly. The test reconstructs a spaced coastal base, previews a legal port beyond the former home radius, then sends a left-click through the game's actual input handler and verifies the location and 400-credit payment.

Visual inspection found the sidebar construction footer repeated the building name already shown above and crowded its instruction. It now shows only the current placement reason or concise click/cancel instruction. The main menu start summary similarly concatenated settings with long onboarding advice, producing ellipsis. It now separates map/faction/difficulty and AI mode into two lines; onboarding and first-run manual guidance remain in the tooltip and dedicated training/manual controls.

Native quick/advanced menu rendering, tab switching and quit-cancel paths pass. Existing UI layout audit passes, including first-run tooltip lifecycle and control bounds. Strict locale verification passes: 694 entries, zero pending strings, no stale keys or missing glyphs. No simulation changes were made in this review, so the prior 1,298-rule result is not presented as a new run.

Inspected captures: `menu-quick.png` and `coastal-port-preview.png`. The construction layout has breathing space and the left battlefield remains full height. Some procedural units/defenses still differ from detailed building art; these captures do not close the broader M3 asset gate. They also do not establish gameplay performance or final package acceptance.
