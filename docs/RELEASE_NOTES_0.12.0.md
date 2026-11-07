# Orbiraze 0.12.0 — macOS preview

0.12.0 follows the 0.11.0 preview with a sharper unit and building library. It still plays offline against the
computer on macOS; there is no online play. This build runs on Macs with Apple silicon (M-series) only.

## New in this preview

**Sharper units that turn smoothly.** Every vehicle, aircraft and ship is rendered at 384 pixels per frame, twice the
former resolution, and ground vehicles now have 32 headings instead of 16, so a tank turning on the spot steps
through half the angle it used to. Infantry bodies are rendered at 256 pixels and their walk, fire and death
animations at 192 pixels, also with 32 headings. The textures are GPU-compressed, so video memory grows by about a
fifth rather than eightfold.

**A rendered base, defences and superweapons.** The command core, gun turret, anti-air battery, point defense,
photon array, radar station and the faction superweapons (storm conduit, missile silo, signal spire, chrono chamber,
field emitter) now have Blender art for every faction that builds them. Each stands on exactly the cells it blocks,
with its own cast shadow, in the same style as the production halls from 0.11.0. The gun turret's head turns through
32 rendered headings and fires from its own muzzle; charge glows, the storm electrode and the rising warhead are drawn
at the points recorded with each render.

These are art changes only: rules, footprints, saves and replays are unchanged, and older saves and replays show the
new art too.

## Known limits

- Apple silicon only. Intel Macs are not supported by this build.
- Sound effects are synthesised and unit replies are wordless radio tones; recorded audio is planned.
- Only one warship type; naval maps play, but naval variety is thin.
- The computer opponent is rule-based; automated matches are not a substitute for human balance testing.
- Ad-hoc signed and not notarised: allow the first launch under System Settings → Privacy & Security → Open
  Anyway (step by step in the archive's `READ_ME.md`).
