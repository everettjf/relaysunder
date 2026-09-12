# Aircraft and superweapons — plan

This is a design plan, not a promise of scope: each entry lists what it does, what it costs in engine work,
how it is countered, how the computer opponent would use it, what art it needs and which phase it belongs to.
Numbers are first passes in the idiom of the existing content (`Content.Definitions`), and balancing them is a
play question for the owner.

Two rules shape everything below, because they are what makes a superweapon fun rather than annoying:

1. **Telegraph, then strike.** Every superweapon warns the defender: a building appears on the map, a charge
   bar fills, and the strike itself has a visible countdown (a marker, a siren, a beam warming up). No
   unannounced losses.
2. **Every superweapon has a counter.** Power denial (the existing blackout system), interception (the
   existing `CombatLayer.Missile` and Aegis/Sentinel), spreading out, or killing the building before it fires.

## Aircraft

The air layer today is the drone bay: `Wisp` (unarmed scout), `Hornet` (ground attack), `Kestrel`
(air-to-air), repaired one at a time by a powered drone bay, countered by `Sentinel` and `Aegis`. The proposal
keeps that shape and adds roles it cannot express.

| Aircraft | Role | Producer | Cost / build | Speed | Health | Weapons | Counter |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Skyhammer** (`Kind.Skyhammer`) | Strike fighter: fast, one heavy pass at buildings and vehicles | Drone bay + `Factory` prerequisite | 400 / 22 s | Fast (1.6× Hornet) | 120 | 90 damage bomb, `Targets: Ground`, minimum range, long reload | Sentinels, massed Aegis; cannot fight air at all |
| **Marauder** (`Kind.Marauder`) | Gunship: loiters over a fight, sustained anti-vehicle and anti-infantry fire | Drone bay + `Barracks` prerequisite | 340 / 18 s | Slow (0.8× Hornet) | 160 | 26 damage burst, `Targets: Ground`, no minimum range | Sentinels and Kestrels: it cannot outrun them |
| **Lifter** (`Kind.Lifter`) | Transport: carries up to four infantry over water, cliffs and walls | Drone bay + `Barracks` | 300 / 20 s | Slow | 140 | Unarmed | Any interceptor; the cargo dies with it |
| **Condor** (`Kind.Condor`) | Strategic bomber: the delivery platform for the nuclear strike below | Airfield (superweapon building) | 700 / 30 s | Slow | 220 | Area bombs, `Targets: Ground` | Sentinels, and shooting the airfield before it flies |

Engine work:

- **A prerequisite field on `Definition`.** The content table has `Producer` but no tech gate; adding
  `Prereq:Kind.Factory` (checked by `Build`/`Enqueue`) is small and immediately useful for both aircraft and
  superweapons.
- **Hover versus pass.** `Hornet` already has the flight model; `Skyhammer` and `Condor` want a *pass* (fly
  in, drop, leave on a fixed heading) and `Marauder`/`Lifter` want to *loiter* at a point. That is a new
  movement intent, not a new layer: a `Kind` flag plus a small state machine in the air movement code.
- **Cargo.** `Lifter` needs load/unload, carried units removed from the world and re-spawned (or held as an id
  list), a HUD row for the cargo and an unload command. This is the largest single item in the document and is
  scheduled last; infantry already have `Airborne` handling, so the pieces exist.
- **Art.** All procedural, in the existing idiom: a swept-wing jet silhouette, a rotor gunship, a twin-rotor
  transport, a four-engine bomber, each with team tint and a rotating/tilting part. The `--rotation-render-audit`
  fixture already renders every role at 360 headings, so new kinds are covered by that check as soon as they
  are added.

## Superweapons

Four powers, two per faction, so the factions differ in *what they can do* rather than only in numbers. Each
is unlocked by a building, charged by a timer, aimed by hand (and by the computer), and countered.

| Power | Building (cost / build / power) | Charge | Effect | Counter |
| --- | --- | --- | --- | --- |
| **Lightning storm** — *Storm Conduit* (Bastion) | 1200 / 40 s / −150 | 5 min | After a 3 s build-up over a marked area (radius 6), repeated strikes for 6 s: 120 damage per pulse to ground units, 60 to buildings, air unaffected; power in the area is knocked out for 8 s | Kill the conduit, spread out, blackout its power, or stay mobile: the strikes follow the marker |
| **Tactical warhead** — *Missile Silo* (Veil) | 1400 / 45 s / −175 | 7 min | A missile rises, is visible to both sides for 8 s with a siren, then detonates: 600 damage at the centre falling to 120 at radius 7 to everything (air takes half), leaving radiation for 15 s | Aegis and Sentinel can shoot the missile down (`CombatLayer.Missile`), power denial, or killing the silo before launch |
| **Chrono shift** — *Chrono Chamber* (Veil) | 1000 / 35 s / −125 | 4 min | Teleports up to six of your ground units to a targeted cell after a 2 s build-up; arrivals are briefly stunned | Kill the chamber, or defend the obvious targets; the arrival point is marked during the build-up |
| **Aegis field** — *Field Emitter* (Bastion) | 900 / 30 s / −100 | 3 min | A dome over a 4-tile radius for 12 s: friendly units and buildings inside take no damage | Wait it out, attack elsewhere, or destroy the emitter; it covers a small area only |

Shared engine work, all of which the codebase already hints at:

- **A charge and ready state per team and power** (`SupportStrike` exists; superweapons need a per-team timer,
  a "ready" flag surfaced in the HUD, and a one-shot consumption).
- **Targeting mode.** The build/placement flow already has a cursor mode with a placement hint
  (`DrawPlacementHint`) and cancel; a superweapon reuses it with a radius preview instead of a footprint.
- **Telegraphs.** A ground marker for the build-up, a rising missile entity, a screen-wide flash and shake,
  and audio cues. `Destructions`, `Shots` and the audio mixer all exist; this is mostly drawing plus one new
  transient entity per power.
- **AI use.** The computer already casts support powers; it needs a policy per power (when a cluster of
  enemies is worth a storm, when a base is worth a warhead, when a retreat is worth a chrono shift) and a
  deliberate delay so a human sees the telegraph.
- **Warnings and legibility.** A superweapon that lands off-screen must still be legible: minimap marker,
  event-feed line, and the existing `--core-alert-render`-style banner.

## Phases

1. **Prerequisite field + one power end to end.** `Lightning storm` with its building, charge, targeting,
   marker, strikes, power blackout, HUD badge and tests. This proves the whole spine.
2. **The other three powers.** Warhead (with interception), chrono shift, Aegis field. All four share the
   charge/targeting/telegraph code, so each is mostly content plus a visual.
3. **Aircraft: strike fighter and gunship.** Prerequisite gate, pass-attack for the fighter, loiter for the
   gunship, AI usage, art, render-audit coverage.
4. **Transport and strategic bomber.** Cargo loading/unloading, then the bomber as the warhead's alternative
   delivery platform.

Each phase lands with: rule checks (charge timing, damage, counterplay, save/load), an audit fixture that
fires the power and captures it, a scripted-match comparison (`--skirmish-compare`) to show the AI uses it,
and updated documentation. Balance numbers above are placeholders until the owner plays them.
