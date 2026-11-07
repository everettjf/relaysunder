# Orbiraze 0.11.0 — macOS preview

0.11.0 follows the 0.10.0 preview with a rebuilt base layout and sharper rendering. It still plays offline against the
computer on macOS; there is no online play.

## New in this preview

**Buildings take the shape of what they are.** Factories are long four-by-three halls with the vehicle bay on their
long side, barracks are three by two, the refinery is an L with an ore silo on its corner, and power plants and
radar stations are two by two. The vehicle factory, barracks, refinery, power plant and drone bay have new
rendered art for all three factions that stands exactly on the ground it blocks, with its own cast shadow.

**Room between buildings.** Two buildings now keep a two-cell lane between them (one cell next to a defence), so a
base reads as separate buildings, tanks can drive between them and no building's roof covers its neighbour. When you
place a building the lane cells around nearby structures are shaded. The computer builds with the same lanes.

**New vehicles park with a gap.** Vehicles leaving a factory park clear of the hall and with a visible gap between
hulls instead of in one heap at the door.

**Graphics quality.** Settings (F10) has a new Graphics quality choice. High, the default on Apple silicon, smooths
edges with 4x anti-aliasing and allows twice as many dust, spark and debris particles per frame; Standard suits older
or Intel Macs. Unit and structure sprites now use mipmaps, so they no longer shimmer when zoomed out, and the
headquarters art loads at twice its former resolution.

**Overtime decides a stalemate.** Once relay overtime starts (1080 s) no core can be repaired any more, by its
own repairs or by repair vehicles, including the core that holds the relay. Before, a side with credits could repair
faster than the bombardment and hold a stalemate until the safety cap; the overtime banner now reads "RELAY OVERTIME ·
NO CORE REPAIRS".

Shapes, lanes, parking and the overtime repair lock apply to new matches; saves and replays made before 0.11.0 keep
their square footprints and repairable cores.

## Known limits

- Sound effects are synthesised and unit replies are wordless radio tones; recorded audio is planned.
- Only one warship type; naval maps play, but naval variety is thin.
- Unit sprites are still 192 pixels per frame with 16 directions; higher-resolution unit renders are planned.
- The computer opponent is rule-based; automated matches are not a substitute for human balance testing.
- macOS only, ad-hoc signed, not notarised: allow the first launch under System Settings → Privacy & Security →
  Open Anyway (step by step in the archive's `READ_ME.md`).
