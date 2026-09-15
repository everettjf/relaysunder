# Barracks candidate — not approved for runtime

Generated with built-in imagegen using the existing fusion plant as a style reference. Prompt: `barracks-v1.prompt.txt`. Original generation: `exec-e5e73042-5ae4-4520-ace1-bcca7cb1dbe4.png`; copied unchanged as `barracks-v1-rejected.png`.

The 1254×1254 image contains a painted transparency checkerboard and has **no alpha channel**. A built-in background-extraction follow-up (`exec-518fe55e-fb4c-45f6-b7b6-716b9f58ac24.png`) also lacks alpha. Neither image is referenced by runtime code. The existing barracks rendering remains in place. Do not promote this candidate without a correct cutout and native visual inspection.

`python3 tools/verify_sprite_assets.py` checks current building assets using Pillow. All four existing sprites pass; explicitly passing this candidate exits 1 with “missing alpha channel”. Checks cover minimum 1024-pixel dimensions, PNG, alpha range and transparent corners; they do not certify clean interior edges, style, licensing, or gameplay readability. Candidate documents are excluded by the current export preset's docs filter.

Update: a later built-in extraction, `exec-769696ee-2c4a-46a1-86d6-1344b9b41822.png`, passed alpha checks and native visual review and is now installed as `Assets/Buildings/barracks-v1.png`. The two rejected images described above remain rejected and unreferenced by runtime. See `docs/ART_DIRECTION.md` and the production asset's prompt file for the current evidence.

# Defense turret faction heads — approved, and how to re-check them

`faction-turret-compare.png` and `faction-turret-gameplay-size.png` are the rendered evidence for the faction turret heads in `Scripts/DefenseTurretDrawing.cs` (plan appendix A.20). The top row of the comparison is the shipped build; the bottom row is the variant. The turret is the one building whose faction could be shown without new art, because its pad is a painted sprite but the head that turns to aim is drawn every frame.

Regenerate both with a window, then crop around the turret — the three solo frames are pixel-aligned, so the crop box comes from the difference bounding box rather than from hand-tuned coordinates:

    /Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --native-resolution --faction-turret-render --capture-dir=.build-cache/faction-turret

`FACTION_TURRET_RENDER_OK` means eight headings per faction rendered, and the barrel-picking fixture still holds:

    /Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --defense-turret-render

`DEFENSE_TURRET_RENDER_OK` is the gate that keeps the picture and `TurretGunHit` agreeing: it fails if the drawn barrel can no longer be selected. The PNGs here are not committed — `docs/**/*.png` is ignored on purpose, so the fixture is the evidence, not the image.
