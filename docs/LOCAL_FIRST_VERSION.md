# Local macOS first version — active scope

The owner explicitly replaced the Steam-release objective with four local-game deliverables. Steam, store artwork export, public upload, Windows and notarization are outside this completion gate. Source-notice investigation remains paused. Do not wait for Steam account information to finish local development.

1. **Playable match loop:** economy, construction, combined arms, factions, victory/defeat, save/load; resolve reproducible stalled AI behavior and assess obvious balance failures through real match evidence.
2. **Coherent presentation:** warm orange/cream UI, complete menu/dialog states, consistent existing unit/building artwork, battlefield feedback. Do not expand the roster merely to fill this task.
3. **Controls and sound:** selection, groups, transport, superweapons, fullscreen transitions, audible and readable warnings. Agent-operable checks precede the owner's subjective acceptance.
4. **Local delivery:** traceable standalone macOS app and ZIP, appropriate final regression and short player acceptance instructions. Physical hardware unavailable to the agent must be reported honestly.

The earlier automatic evidence remains useful but does not close subjective acceptance or known gameplay gaps. The owner will provide final feel/readability feedback after the implementation pass; it must not substitute for unfinished implementation.

## Current work

- Added ground destruction scars and small debris after the short explosion: limited to 96 marks, fading out by 90 seconds, below units/economy, no aircraft/water scars, and gated by witnessed destruction plus current visibility. Cosmetic marks are not saved and do not change combat rules.
- Compiled successfully; 1,263 rule checks pass, including persistence after smoke, hidden-event visibility and expiry. Build reported six existing C# warnings plus two network vulnerability-feed warnings.
- Native 4K combined-arms render completed 1,800 frames, median/P95/max complete intervals 16.67/17.74/21.61 ms and no interval over 33 ms. This is a short fixture; inspected screenshot is crowded and does not establish isolated scar visual quality. A dedicated visual check remains open.
- Current dist predates scars. Final export is deferred until the implementation pass is complete, to avoid repeatedly delivering partial candidates.

Still open: scar visual/depth inspection, remaining unit-art consistency, unresolved hybrid long-match stalls, broader real-match balance, complete keyboard/controls and subjective sound review, then final local package regression. Existing optional/future content is not automatically a first-version requirement.
