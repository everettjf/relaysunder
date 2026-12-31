# RelaySunder roadmap

2026-11-04: the Steam first-release plan — single-player only at launch, ten curated maps, AI opponents and modes, Windows and Steamworks — is in [STEAM_ROADMAP.md](STEAM_ROADMAP.md). The development order below predates it; where they differ, follow the Steam roadmap's phases.

Development has resumed toward full macOS release acceptance from the playable 0.1.0 checkpoint. The authoritative remaining plan is [TODO.md](../TODO.md) and [EVIDENCE_INDEX.md](EVIDENCE_INDEX.md); [RELEASE.md](RELEASE.md) retains release gates and historical evidence. This checkpoint is not a public release.

The current local test package includes 2–6 seat custom battles with per-seat Human, Jev, Laya and Rules controls. See the [current candidate](PLAYTEST_CANDIDATE.md) and [custom battle guide](CUSTOM_BATTLE_CONTROLLERS.md). The implementation and test counts below describe earlier checkpoints.

## Implemented foundation

Godot .NET / C#, macOS first, English UI. Paid economy and production, ten selectable maps with distinct
ground palettes (including large 96 × 72 battlefields), two initial faction variants, ground/air/naval
combat, conventional missiles and support powers, configurable individual rules plus optional Ollama or
OpenAI-compatible API, tutorials, safe saves and standalone Mac packaging are implemented. The latest
source tree passes **1007 rule checks** plus music/UI/tutorial/naval validation, and the packaged macOS
appication passes the same suite from inside its verified archive (`ARCHIVE_OK`).

Since the 0.1.0 checkpoint the source tree also gained: cell-height terrain (visual plateaus, merged
ridges and sloped scree) and, as a rule, map-authored elevation with ramps — `MapDefinition.Plateaus` and
`Ramps`, one-level steps only through a ramp, a tile of extra sight from high ground — with all ten
shipped battlefields left flat so their balance is untouched; Red Alert 2 style shift-queued orders;
deterministic replays recorded with F6, played back and browsed with F7, whose world-state hash is checked
every thirty ticks, saved automatically when a match ends or the player leaves, and verifiable headlessly
with `--replay-verify=<file>`; and whole-army pathfinding paced through a per-tick budget that cut the
worst step from 33.7 ms (101% of a 30 Hz step) to 5.9–11.6 ms. Local checkpoint tag: `v0.1.0-local.2`.

## Next development order

1. Complete input-driven playtesting and resolve pacing/faction issues with evidence.
2. Finish visual/audio coherence and sustained native performance validation.
3. Improve and validate optional model decisions while retaining reliable local rules.
4. Validate clean-machine/Intel distribution, provenance, signing and intended Steam delivery.
5. Resume Windows and additional content only after macOS acceptance.

Do not treat automated passing checks as proof that these remaining gates are complete. Historical experiments are retained in playtest reports; their flags are not automatically enabled for normal gameplay.

## Terrain and input

The input scheme now follows Red Alert 2: the right button orders on a click and scrolls on a drag,
the battlefield edge scrolls, Space jumps to the last event, Pause pauses, Escape opens the menu,
S/G/D/X stop, guard, deploy and scatter, control groups run 0–9, a double click takes every unit of
that type on screen and Ctrl/Cmd + right-click forces fire. See
[NEXT_STEP_PLAN.md](NEXT_STEP_PLAN.md) for the verified detail.

The battlefield still renders as one continuous ground texture with flat obstacle paint: the
simulation has only land, rock and water, and rocks are drawn as flat polygons. The terrain half of
that plan — ground identity, then obstacle volume and grounding, then terrain with tactical meaning
— remains a proposal; no part of it is implemented yet.
