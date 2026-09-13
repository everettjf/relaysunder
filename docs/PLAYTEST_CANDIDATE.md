# Signal Front — warm UI playtest candidate

This is a local macOS test build, not a published release. Notarization is deferred.

## Identify this build

- Exported game source: `99b6872c085371937bd6ce63e434bdd01c42db15`.
- ZIP: `dist/Signal Front-macOS-local.zip`.
- ZIP SHA-256 after the installation-guide update: `fc679aeb65ebc97c82752b1f58b24aa1be39479369c7038205f48561bc36e67e`.
- `BUILD.json` inside the ZIP identifies the exported application. Later documentation commits do not change that application's revision.
- Full local sweep: 22/22 passed, including 1260 self-tests, native interface checks, 22 tutorial cases, extracted application and deterministic scripted matches. Repackaging the guide preserved all 379 application file hashes. Evidence: `playtests/candidate-99b6872.json` and `playtests/candidate-99b6872-release.log`.

## First session: appearance and learning

1. Open the extracted app and keep rules-only AI selected. Open Guided Training and follow it through one battle.
2. Check the warm cream resource bar, production cards, selected-unit panel, orange buttons and dark warm settings panels. Note any text that is difficult to read or any element that looks unrelated to the cover.
3. Use BUILD and RECRUIT, select a unit and a building, and open Settings and the Field Manual. Try F11 or Settings → Display to switch between fullscreen and windowed mode. Mac function keys may require Fn.
4. Report the first point where the next action was unclear. The Pause key or Menu pauses; Space jumps to the last event.

## Match acceptance: separate sessions are fine

- Play Bastion and Veil to a win or loss. Include a coastal map such as Tidal Reach or Tempest Coast. Record map, faction and difficulty; distinguish a difficult battle from a broken control or stalled opponent.
- Build an economy, expand toward another ore field, produce ground and air units, and use naval production on the coastal map. Assess whether unit roles and enemy pressure are understandable.
- Save with F5, leave and reopen the application, then load and verify the world state. Use a disposable test match so valuable progress is not at risk.
- Try Lifter boarding and unloading, a faction superweapon, model-free unit autonomy, and returning control with Q. If testing a model provider, report provider/model and whether local rules continued through a failure.
- Check warning sounds, music balance, mouse/trackpad comfort, focus-loss pause and resume. These subjective results are not supplied by automated audits.

## Another Mac, if available

Test installation and startup without Godot or a .NET SDK installed. Record the Mac model, chip, macOS version and any exact installation message. Do not disable system security settings. Current automated evidence comes from the development Mac; physical Intel performance and a separate clean machine remain unverified.

## Feedback template

- Build / Mac / macOS:
- Map / faction / difficulty / rules-only or model:
- Steps:
- Expected / actual:
- Screenshot or replay filename, if available:
- Blocks playing, confusing, or cosmetic:

## Remaining release decisions

The source icon now has transparent exterior corners; this document's identified candidate predates that icon-only update. Source files with GPL notices conflict with the repository's rights-retained description; their introduction history is recorded in `playtests/license-header-history.json`, without a claim of clearance. Human playability and art/audio acceptance, broader hybrid-AI late-game behavior, external hardware and the distribution account/destination remain open. Steam materials are drafts in `STORE_DRAFT.md`; nothing has been uploaded or published.
