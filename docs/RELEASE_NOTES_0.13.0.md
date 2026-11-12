# Orbiraze 0.13.0 — macOS preview

0.13.0 follows the 0.12.0 preview with new orders, a second ship, three more campaign missions and a wider choice of
computer opponents. It still plays offline against the computer on macOS; there is no online play. This build runs on
Macs with Apple silicon (M-series) only. Nothing in this preview has been played by a person yet: every statement
below comes from automated checks.

## New in this preview

**Patrol, crushing and your own keys.** Press P and click: the selected troops cycle between where they stand and
that point, fighting what they meet; Shift adds more points, any other order ends the patrol. Battle tanks, prism
tanks and harvesters that are driving now crush hostile infantry under the hull. The keys for thirteen battle
commands can be changed under Settings → Key bindings.

**Bigger armies in smaller matches.** Each side may field 96 units in a two-side match, 80 with three sides, 72 with
four, and 64 with five or six.

**A second warship.** Shipyards build the Corsair gunboat ($300): much faster than the frigate, short-ranged, and able
to shoot aircraft, which the frigate cannot. The computer escorts its frigates with gunboats on coastal maps.

**More kinds of opponent.** Three new computer styles join the four existing ones: Air (a standing strike wing from
two drone bays), Naval (five warships where there is a sea lane) and Fortress (three extra turrets and late, heavy
attacks). A quick skirmish picks one style at random each match and names it in the message line; custom battles
choose per seat, and each seat can be given 50% to 200% income as a handicap.

**Three more missions.** The campaign now has six: escort a missile carrier to the relay (Long Haul), cut the power
before striking the core (Blackout), and hold for eight minutes against five waves including aircraft and siege guns
(Last Stand).

**Presentation.** Explosions and collapsing buildings near the view nudge the camera. On High graphics quality the
battlefield gets a colour grade per terrain, a glow on muzzle flashes, explosions and energy weapons, moving
glints on the water, and light from explosions, heavy guns and energy weapons that falls on the ground and shades
vehicles, aircraft and ships by direction. Credits,
power and army size are drawn as a large number and two bars. The debrief adds units lost and destroyed for both
sides. Every structure card with rendered art shows it.

**Two fixes you may notice.** Harvesters no longer wedge behind a tank parked in the lane beside a factory; on some
maps this had starved one side of income for a whole match. And a computer that starts on the eastern side of a
two-player map now lays its base out as a mirror image of the western one, instead of a half-turn that blocked its
own lanes and left it with a much smaller army.

Resonance weapons deal 95% of the common damage instead of 90%.

## Known limits

- Apple silicon only. Intel Macs are not supported by this build.
- Sound effects are synthesised and unit replies are wordless radio tones. Recorded files can now replace both
  (`Assets/Audio/Sfx`, `Assets/Audio/Voice`), but none ship.
- Saves and replays made before 0.13.0 are not guaranteed to load or to replay as recorded.
- The computer opponent is rule-based; automated matches are not a substitute for human balance testing. In
  computer-versus-computer matches the first seat still wins somewhat more often.
- Ad-hoc signed and not notarised: allow the first launch under System Settings → Privacy & Security → Open
  Anyway (step by step in the archive's `READ_ME.md`).
