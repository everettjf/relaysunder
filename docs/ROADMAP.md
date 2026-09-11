# Signal Front roadmap

Development has resumed toward full macOS release acceptance from the playable 0.1.0 checkpoint. The authoritative remaining plan is [TODO.md](../TODO.md) and [EVIDENCE_INDEX.md](EVIDENCE_INDEX.md); [RELEASE.md](RELEASE.md) retains release gates and historical evidence. This checkpoint is not a public release.

## Implemented foundation

Godot .NET / C#, macOS first, English UI. Paid economy and production, six selectable maps, including large 96 × 72 battlefields, two initial faction variants, ground/air/naval combat, conventional missiles and support powers, configurable individual rules plus optional Ollama or OpenAI-compatible API, tutorials, safe saves and standalone Mac packaging are implemented. The latest extracted package passes 846 rule checks plus music/UI/tutorial/naval validation.

## Next development order

1. Complete input-driven playtesting and resolve pacing/faction issues with evidence.
2. Finish visual/audio coherence and sustained native performance validation.
3. Improve and validate optional model decisions while retaining reliable local rules.
4. Validate clean-machine/Intel distribution, provenance, signing and intended Steam delivery.
5. Resume Windows and additional content only after macOS acceptance.

Do not treat automated passing checks as proof that these remaining gates are complete. Historical experiments are retained in playtest reports; their flags are not automatically enabled for normal gameplay.

## Terrain and input

The battlefield currently renders as one continuous ground texture with flat obstacle paint: the
simulation has only land, rock and water, and rocks are drawn as flat polygons. The input scheme
also differs from Red Alert 2 — most visibly, the right button orders units but cannot scroll the
view, and there is no edge scrolling. A two-workstream proposal (terrain presentation, and input
aligned with Red Alert 2) is in [NEXT_STEP_PLAN.md](NEXT_STEP_PLAN.md), including the current
bindings as verified in source, the proposed mappings and the open questions. It is a proposal; no
part of it is implemented yet.
