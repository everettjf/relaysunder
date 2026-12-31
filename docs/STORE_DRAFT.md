# RelaySunder — store and submission draft

Prepared 2026-09-12; branding revised 2026-09-23. **Internal draft, not published or submitted.** This describes implemented gameplay;
it is not a claim that the build has passed release acceptance. App ID, publisher identity, price, release
date, minimum hardware and distribution permissions remain unset.

## Short description

Fight the ground wars of a fractured planetary frontier. Build a base and command armor, aircraft,
drones and naval forces in a single-player RTS across eleven battlefields.
Choose from three rival interplanetary powers and configure unit tactics.
Optional model-driven decisions work alongside local rules.

## About the game

Across contested worlds, command a battlefield where every unit has a role. Secure ore, keep the power running and expand your
production while protecting the command core that keeps your army in the fight.

**Build a combined-arms force.** Armor holds ground, scouts reveal threats, drones support raids and
repairs, and aircraft and ships open new approaches. Carry infantry over obstacles with a Lifter transport,
then contest the central relay to extend your foothold.

**Choose your technology.** Bastion fields the Storm Conduit and protective Field Emitter. Veil deploys
the Missile Silo and Chrono Chamber. Resonance disrupts enemy weapon cycles with the Signal Spire. Charge your faction's powers, protect their infrastructure and watch
for the opponent's warnings before a strike arrives.

**Decide how your units fight.** Configure basic or tactical behavior, adjust retreat thresholds and take
direct control when timing matters. Local rules run the match on their own. For experimentation, connect
an optional local model or compatible API provider to supply additional tactical decisions. Availability,
latency and quality depend on the model and machine; the model is not required to play.

**Review and return.** Learn the opening through guided training, save an ongoing skirmish and use
recordings to inspect orders and battle outcomes.

## Facts to carry into the store form

- Single-player local skirmishes against the computer; macOS is the first delivery target.
- Eleven selectable maps, three factions, configurable unit tactics and faction-owned superweapons.
- English and Simplified Chinese UI and all six manual chapters exist. Remaining dynamic display coverage
  and user readability must be reviewed before claiming full Chinese support on the final page.
- Keyboard/mouse controls. Trackpad support has checks, but user comfort still needs playtesting.
- Do not list multiplayer, campaign missions, Steam achievements, Steam Cloud, controller support,
  a Windows release or Condor bombers as shipped features.
- Minimum/recommended hardware must come from actual release measurements, not guessed engine requirements.

## Artwork and capture brief

Use the new red-and-gold drone and visible neighboring planet as the visual basis for capsule artwork,
with the RelaySunder title readable at small sizes. The in-game menu background is key art, not a gameplay screenshot. Prepare separate compositions
for the store and library slots rather than stretching the square app icon.

Proposed gameplay capture set: a developed base with active production; combined armor and drone combat;
a naval approach; a strike-aircraft pass; a telegraphed faction superweapon; a clear command/HUD view.
Capture these from the accepted build at 1920×1080 or higher. Developer fixtures, debug labels and staged
UI-audit results are verification artifacts and are not the final marketing capture set.

Use the current [Steamworks asset overview](https://partner.steamgames.com/doc/store/assets) and
[graphical asset rules](https://partner.steamgames.com/doc/store/assets/rules) when preparing each slot.
The base capsule should focus on game artwork and its title; avoid review badges and promotional clutter.
The exact slot requirements must be checked in the submission UI before export.

## AI disclosure preparation

Steam's [Content Survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey?l=english)
distinguishes content generated during development from content generated while the game runs. Runtime
generation also requires a description of safeguards. These are separate questions for this project;
disclosing generated artwork alone does not settle the optional model feature.

Draft development-content statement: selected building artwork, app branding and menu artwork were
created with generative image tools and integrated into the game. Retained prompts, source files and hashes
are listed in `docs/licenses/ASSET_INVENTORY.json` and adjacent provenance files. Hand-authored and
procedural assets are separately recorded there.

Draft runtime-feature description: an optional model receives battle observations and proposes structured
unit actions. The simulation validates orders and continues local rules when the model is unavailable.
Players configure the provider; a remote compatible endpoint receives observations when enabled. Before
submission, audit any model-supplied explanation text, logging and UI display paths and document the
actual safeguards. Order validation is not, by itself, a content-moderation claim. No guarantee of universal
model behavior or content safety is made in this draft.

## Still required before publishing

- A frozen, accepted build and final screenshots, trailer and capsule/library exports.
- User playtest acceptance, minimum-hardware evidence and clean-machine installation testing.
- Completion of the source-notice review behind the 33 GPL SPDX headers removed on 2026-09-16. A root LICENSE
  now states the rights-retained policy, but the provenance question stays open: establish it before shipping,
  and do not assert legal clearance from asset hashes.
- Final AI survey answers, publisher/account details, App ID, depot configuration, price and release date.
- Account-holder review of the concrete submission and explicit authorization for the chosen upload.
  Notarization remains deferred by the user's instruction.
