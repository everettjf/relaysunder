# Orbiraze 0.9.0 — release candidate

Orbiraze (诸星裂境) is a classic base-building real-time strategy game: harvest ore, keep the power on, build an army
and break the enemy's command core. 0.9.0 is the release candidate for the first public version. It plays offline
against the computer; optional AI controllers are covered in `READ_ME.md`.

## What's in the game

- **Three factions**, each with its own units, art and support powers: Bastion (Storm Conduit, Field Emitter, prism
  tanks), Veil (Missile Silo with a tactical warhead, Chrono Chamber) and Resonance (Signal Spire).
- **33 large battlefields** with cities, forests, highlands, lakes and seas, plus remastered classic maps. Skirmish
  against the computer at four difficulty levels, or set up 2–6 seat free-for-all and alliance battles.
- **Campaign**: three short missions — Operation Beachhead, Hold the Line and Decapitation — with objectives,
  briefings and scripted reinforcements. Each victory unlocks the next.
- **Map editor** with validation and playtesting; export any two-player map as a mission (destroy the enemy core, or
  hold out against escalating waves) and play it from the campaign page.
- **Guided training** plus artillery and naval drills, a field manual (F1) and a unit encyclopedia.
- Save and load (F5/F9), replays of every match, English and Simplified Chinese.

## New since the 0.1.0 playtest

**Classic controls.** One right click moves or attacks; context cursors show what a click will do; units move
smoothly between simulation steps. Build in the sidebar and place when ready, queue five with Shift, hold and resume
production with right-click, attack-move, guard, scatter and control groups. Units earn veteran and elite ranks.

**Classic battlefield systems** (new matches; older saves and replays keep their rules):
- A powered **radar station** runs your battlefield map; ore fields **regrow**.
- **Engineers** capture enemy buildings, repair your own and take **oil derricks** and **field hospitals**.
- The sidebar is a grid of **picture icons**, about twelve to a screen.
- **Bonus crates** drop on open ground: money, repairs, promotion or a revealed map.
- **Walls** are laid by dragging a line; computer forces break through walls that block them.
- **Bridges** over narrow water can be blown up (Ctrl/Cmd + right-click) and rebuilt by engineers.

**Presentation.** Blender-rendered infantry animation, explosions and a nuclear blast with shockwave and mushroom
cloud; buildings that animate — reactor glow and steam, refinery belts, harvesters unloading ore, landing lights —
and burn when badly damaged. A battlefield announcer reports losses, captures, objectives and more, with unit voice
acknowledgements.

**Music.** An eight-track soundtrack — four original tracks made for the game and four public-domain (CC0) tracks —
plays by default. Settings → Music switches to the adaptive score, which brings in drums when fighting is visible, and
**Next track** skips.

## Start playing

Extract `Orbiraze-macOS-local.zip` and open **Orbiraze.app**; `READ_ME.md` has the details. The app bundles its own
runtime, so nothing else needs to be installed. New players: start with **GUIDED TRAINING**, then the **Campaign**.
F1 opens the manual, F10 the settings, F11 switches fullscreen (some Mac keyboards need Fn).

## Requirements and known limits

- macOS on Apple Silicon is tested. Intel Macs are built for but not yet tested on real hardware.
- This candidate is ad-hoc signed and **not notarized**, so macOS blocks the first launch. To open it once, choose
  System Settings → Privacy & Security → *Open Anyway* for Orbiraze. Do not disable system security settings.
- Balance and pacing are tuned by automated matches; player feedback on difficulty and economy is especially welcome.
- With a large local AI model running alongside the game, frame pacing drops below 60 fps on the test machine.
- Online multiplayer, Steam features and a Windows release are not part of this version.

## Feedback

Report the first confusing or broken step, your Mac model and macOS version, the map, faction and difficulty, and the
build revision from `BUILD.json`. A screenshot or replay helps.
