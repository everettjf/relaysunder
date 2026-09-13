# Signal Front — warm UI playtest candidate

This is a local macOS test build, not a published release. Notarization is deferred.

## Identify this build

Latest construction update: normal buildings on current maps require 3.5-tile center spacing (two compact defenses: 2.5). Archived compact map layouts retain original rules. Existing structures are preserved; placement rings show nearby exclusion zones. Export self-tests: 1265; all 22 tutorial cases and native placement previews passed before export. ZIP CRC passed. Full release sweep not repeated.

Latest layout: the left battlefield uses the full window height. Resources and event text are in the right sidebar; old top/bottom information bars are removed. Current export passed 1263 rule checks, asset/signature checks and ZIP CRC; native layout and screenshots passed before export. Historical checks below belong to their named older candidates, not a full sweep of this successor.

- Exported game source: `e19f40a078028be7d6e497c00652144de3faed10`.
- ZIP: `dist/Signal Front-macOS-local.zip`.
- ZIP SHA-256: `39815498053eab58ae7a80239d155b72f5f50aca5914a5ff1ae66c547a43064f`.
- `BUILD.json` inside the ZIP identifies the exported application. Later documentation commits do not change that application's revision.
- The preceding game candidate 99b6872 passed 22/22 local gates, including native interface checks, 22 tutorial cases, extracted application and deterministic scripted matches. The current successor includes menu button keyboard-focus support and readable focus text. It passed 1260 export self-tests, asset/signature checks and native UI regression; the full sweep was not repeated. Icon alpha/size evidence belongs to the preceding fd0b73d export. Evidence: `playtests/candidate-99b6872.json`, `playtests/candidate-99b6872-release.log` and `playtests/icon-alpha-export.json`.

Current b4b360d export passed 1260 self-tests, asset/signature checks and ZIP CRC; identity is in `playtests/focus-color-candidate.json`. Native interactive focus-color verification is in `playtests/menu-keyboard-interactive.md`. The complete archive suite and full sweep were not repeated for this color-only successor.

## First session: appearance and learning

Preceding a66c652 package verification: `playtests/menu-focus-native.log` records the source native UI audit; `playtests/menu-focus-archive.log` records the extracted ZIP checks (checksum, CRC, notices, signature, standalone runtime, all 22 tutorial cases, naval training and immediate exits). The archive run did not use `--native`; it does not establish native keyboard end-to-end navigation or another Mac's compatibility.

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

The exported icon now has verified transparent exterior corners. Source files with GPL notices conflict with the repository's rights-retained description; their introduction history is recorded in `playtests/license-header-history.json`, without a claim of clearance. Human playability and art/audio acceptance, broader hybrid-AI late-game behavior, external hardware and the distribution account/destination remain open. Steam materials are drafts in `STORE_DRAFT.md`; nothing has been uploaded or published.

Documentation-only repackage: the current ZIP includes `RELEASE_NOTES.md` and corrected load/resume instructions, verified byte-for-byte against source with ZIP CRC passing. Application identity remains b4b360d; no gameplay retest is claimed for the documentation change.
