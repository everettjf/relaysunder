# Orbiraze 0.10.0 — macOS preview

0.10.0 is a preview for hands-on testing on macOS. It plays offline against the computer: one against one, one
against several, team battles and free-for-alls of up to six seats. There is no online play. Windows and Steam
builds come later ([Steam roadmap](STEAM_ROADMAP.md)).

## New in this preview

**Ten featured battlefields.** The battlefield list now opens on ten curated maps that between them cover
grassland, harbour cities, snow, desert, volcanic ground, forest, rivers and naval play, at two to six seats:
Split Basin Reforged, Tidal Reach Reforged, Frostwatch Lakes, Amber Dunes, Caldera Crown, Ironwood Frontier, Sunken
Megalopolis, Five Rivers Republic, Boreal Federation and Crown of Islands. The other 23 battlefields are one click
away under "Show all battlefields". Saves, replays and missions on any map keep working.

**Hits that look like what they hit.** Every impact now depends on what it struck: dust in the ground's own colour
on open ground, a splash column and ripple on water, hot fragments off armour, grey chunks and concrete dust off
buildings, and a dark puff in the air. Siege shells and cruise missiles land with a rendered fireball that rises into
smoke, and heavy rounds leave scorch marks that fade over the following forty seconds.

**Hits that sound like what they hit.** The landing sound follows the same rule: a tank shell into a lake splashes,
a bullet into sand or concrete thuds, and armour still rings.

**Desert and volcanic ground.** Desert maps have their own wind-rippled sand and volcanic maps their own ash with
cinder flecks, instead of borrowing soil and tinted gravel.

**Tanks keep their distance.** Vehicles may overlap a little while they jostle, but no longer park inside one
another; soldiers step out of a hull instead of standing in it (new matches; older saves and replays keep their
rules).

## Known limits

- Sound effects are synthesised and unit replies are wordless radio tones; recorded audio is planned.
- Only one warship type; naval maps play, but naval variety is thin.
- The computer opponent is rule-based. It completes matches on every featured map in automated runs, which is not a
  substitute for human balance testing.
- macOS only, ad-hoc signed, not notarised: macOS blocks the first launch; allow it once under System Settings →
  Privacy & Security → Open Anyway (step by step in the archive's `READ_ME.md`).

See [the manual test checklist](PREVIEW_MANUAL_TEST.md) for what to try and how to report a problem.
