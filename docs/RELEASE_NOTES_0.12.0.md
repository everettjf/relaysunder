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

These art changes apply to every match, including older saves and replays.

**Vehicles keep their distance.** At the new resolution a tank's hull is about two cells across on screen, while two
tanks were allowed to stand 1.7 cells apart, so a parked or fighting army read as one overlapping heap even though
no two bodies met. Ground combat vehicles (tanks, artillery, prism tanks and the like) that have stopped (parked,
holding or firing in place) now keep 2.1 cells between centres (rule revision 34). On the move they still pass at
1.7 cells, so convoys file through ramps and the lanes between buildings as before and match pacing is unchanged.
Harvesters, repair vehicles, ships, infantry and aircraft keep their spacing. Matches started before 0.12.0 keep
1.7 cells.

## Known limits

- Apple silicon only. Intel Macs are not supported by this build.
- Sound effects are synthesised and unit replies are wordless radio tones; recorded audio is planned.
- Only one warship type; naval maps play, but naval variety is thin.
- The computer opponent is rule-based; automated matches are not a substitute for human balance testing.
- Ad-hoc signed and not notarised: allow the first launch under System Settings → Privacy & Security → Open
  Anyway (step by step in the archive's `READ_ME.md`).
