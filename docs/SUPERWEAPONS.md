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
| **Lifter** (`Kind.Lifter`) — **built** | Transport: carries up to four infantry over water, cliffs and walls | Drone bay + `Barracks` | 300 / 20 s | 2.2 (slow) | 140 | Unarmed | Any interceptor; the cargo dies with it |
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

Four powers, two per faction, and the ownership is enforced rather than implied: `Content.Definition` carries
an `Owner`, `BuildRequirement` answers the refusal before it mentions credits or prerequisites (a player who
can never own a building should not be told to finish a factory first), the catalog shows the other side's
superweapon as a disabled card with the reason, and the computer only asks for the technology its own faction
owns. The two playable factions each own exactly two; the independent faction used by fixtures and scenarios
owns none and may build anything.

| Power | Owner | Building (cost / build / power) | Charge | Effect | Counter |
| --- | --- | --- | --- | --- |
| **Lightning storm** — *Storm Conduit* | Bastion | 1200 / 40 s / −150 | 5 min | After a 3 s build-up over a marked area (radius 6), repeated strikes for 6 s: 120 damage per pulse to ground units, 60 to buildings, air unaffected; power in the area is knocked out for 8 s | Kill the conduit, spread out, blackout its power, or stay mobile: the strikes follow the marker |
| **Tactical warhead** — *Missile Silo* | Veil | 1400 / 45 s / −175 | 7 min | A missile rises, is visible to both sides for 8 s with a siren, then detonates: 600 damage at the centre falling to 120 at radius 7 to everything (air takes half), leaving radiation for 15 s | Aegis and Sentinel can shoot the missile down (`CombatLayer.Missile`), power denial, or killing the silo before launch |
| **Chrono shift** — *Chrono Chamber* | Veil | 1000 / 35 s / −125 | 4 min | Teleports up to six of your ground units to a targeted cell after a 2 s build-up; arrivals are briefly stunned | Kill the chamber, or defend the obvious targets; the arrival point is marked during the build-up |
| **Aegis field** — *Field Emitter* | Bastion | 900 / 30 s / −100 | 3 min | A dome over a 4-tile radius for 12 s: friendly units and buildings inside take no damage | Wait it out, attack elsewhere, or destroy the emitter; it covers a small area only |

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

## Phase 1 as built

| Piece | Where | What it does |
|---|---|---|
| `Prereq` on `Definition` | `Scripts/Content.cs`, `Scripts/Simulation.cs` | Any structure or unit can require one completed building. The conduit requires a vehicle factory; the refusal reads `Requires completed vehicle factory.`, the same sentence the existing tech gates use. |
| Storm Conduit | `Kind.StormConduit`, 1200 credits, 40 s, −150 power, 700 HP | Bastion-style superweapon building. Power draw is the counter: 150 is enough that a base short of generation cannot charge it. |
| Charge | `Economy.StormCharge`, `TickStormCharge` | 300 s, owned by the building. Losing the conduit loses the charge; a replacement restarts it; a blackout pauses it (full power is required, like the photon array). |
| Targeting | `StormInput`, `stormButton` ("Storm conduit [V]") | The badge is a readout while charging and a button when ready. `V` or the button starts aiming, the click marks visible terrain, Esc or right-click cancels. |
| Telegraph and strike | `StormStrike`, `TickStorms`, `StrikeStorm` | 3 s build-up with a closing ring drawn on the ground and a beam from the conduit, then four pulses over 6 s inside radius 6: 120 to ground units, 60 to buildings, power in the area out for 8 s. Aircraft are untouched, and the caster's own units are spared. |
| Legibility | `DrawStorms`, `Notice` | A labelled marker, a feed line, and an "Enemy lightning storm called." notice even when the target is outside the player's vision. |
| Computer use | `ComputerStormTarget`, `TickComputerStorm` | The computer builds a conduit once its economy is mature, waits 5 s after the charge completes, then fires at the best visible cluster (three units, or a building plus one defender). |
| Recording | `ReplayEntry "storm:"`, `ReplayRunner.ApplyEntry` | A player's cast is recorded with its exact target and re-applied on playback. Player support casts are recorded the same way now, which they were not before. |

Evidence: 33 rule checks in `Scripts/SuperweaponTests.cs` (gate, charge, blackout, replacement, cast,
telegraph, damage by layer, friendly units spared, counter, computer policy, save/load, replay input) and
`--superweapon-audit`, which plays the whole thing through the real interface and prints
`SUPERWEAPON_AUDIT_OK`. The audit runs in the release sweep and inside the packaged archive.

## Phase 2 as built: the tactical warhead

| Piece | Where | What it does |
|---|---|---|
| Missile Silo | `Kind.MissileSilo`, 1400 credits, 45 s, −175 power, 700 HP, `Prereq: Kind.Factory` | Second superweapon building. Its charge is longer (420 s) and its power draw larger than the conduit's. |
| Charge | `Economy.NukeCharge`, `TickNukeCharge` | Owned by the building, paused by a blackout, lost with the silo, restarted by a replacement. |
| Launch | `CastWarhead`, `warheadButton` ("Missile silo [N]"), `N` | A charged silo marks visible terrain. The launch consumes the charge and prints a feed line; the defender is told even without vision of the target. |
| Missile in flight | `Shell(..., CruiseMissile: true, Warhead: true)` | Eight seconds of visible flight using the existing shell layer, which is what makes the existing interception code work on it: an Aegis or a Sentinel with `CombatLayer.Missile` shoots it down, and the plan's counter is a weapon rather than a stat. |
| Blast | `DetonateWarhead` | 600 damage at the centre falling linearly to 120 at radius 7, `NukeAirFactor` halves it for aircraft, and unlike the storm it damages **everyone** inside the radius including the launcher's own units. `Blasts` drives the flash. |
| Radiation | `RadiationZone`, `TickRadiation` | A 15 s zone of 20 HP/s to ground units inside radius 5, drawn as a green ring and labelled. Saved and restored. |
| Computer use | `ComputerWarheadTarget`, `TickComputerWarhead` | Builds a silo in the same mature-economy step as the conduit, waits 5 s after the charge completes, then fires at the best visible cluster (score 4: a building plus defenders). |
| Recording | `ReplayEntry "nuke:"` | The launch is recorded with its exact target and re-applied on playback, like the storm. |

Evidence: 39 rule checks in `Scripts/WarheadTests.cs` (gate, charge ownership, blackout, silo loss, launch,
flight time, the interception layer engaging, blast damage by distance and by layer with the air factor
measured against a ground unit at the same distance, friendly fire, radiation over time and expiry, the
computer's policy, save/load of a missile in flight, and the replay input) plus the warhead half of
`--superweapon-audit`.

## Phase 3 as built: the strike fighter and the gunship

| Piece | Where | What it does |
|---|---|---|
| Skyhammer | `Kind.Skyhammer`, 400 credits, 22 s, 120 HP, `Producer: DroneBay`, `Prereq: Factory` | Strike fighter: 2.88 speed (1.6× the Hornet), bomb range 3.2 with a **minimum range of 1.2** and a 14 s reload, 90 damage to buildings, 70 to vehicles, 45 to infantry. Air layer, ground targets only. |
| The pass | `Unit.PassUntil`, `Unit.PassHeading`, the fire and movement hooks in `Simulation` | Firing commits the fighter: it records the heading it will leave on and flies through for 1.6 s, ignoring the chase even with a target in range, then resumes. The minimum range keeps it from releasing point-blank, so a pass is a commitment rather than a hover. Both fields are saved and validated. |
| Marauder | `Kind.Marauder`, 340 credits, 18 s, 160 HP, `Producer: DroneBay`, `Prereq: Barracks` | Gunship: 1.44 speed (0.8× the Hornet), 26 damage to vehicles, 22 to infantry, a 0.55 s burst and no minimum range. Its loiter is the flight model rather than a new state machine: it hovers and keeps firing. |
| Counterplay | content | Both are `CombatLayer.Air` and can only target ground, so a Sentinel array or an interceptor engages them and neither can answer: the checks assert exactly that. |
| Computer use | `Simulation.ComputerTick` | A strike fighter is queued when the enemy has a visible building, a gunship when the enemy has visible ground troops, both behind the existing air-economy gates and a drone bay with queue room. |
| Art | `Scripts/AirWarfare.cs`, `CatalogGlyph` | The fighter is drawn as a swept-wing jet with an afterburner while its pass lasts; the gunship reuses the shared rotor body with stub wings and a chin gun. The rotation review derives its roster from `Content.Troops`, so both are covered without a fixture change. |

Evidence: 26 rule checks in `Scripts/StrikeAircraftTests.cs` (producers and both tech gates, catalog entries,
layers and targets, the speed/reload/minimum-range shape, the release detection, the far-side exit, the
point-blank refusal, counterplay targeting, and the computer recruiting one) plus `--strike-air-audit`, which
flies both through the real interface and prints `STRIKE_AIR_AUDIT_OK`.

## Phase 2 as built: the chrono shift and the Aegis field

| Piece | Where | What it does |
|---|---|---|
| Chrono Chamber | `Kind.ChronoChamber`, 1000 credits, 35 s, −125 power, 650 HP, `Prereq: Kind.Factory` | Four-minute charge. |
| Shift rule | `ChronoMovers` | The six closest friendly **ground** units to the marked point inside 24 tiles travel. The rule picks them rather than the player's selection, so a replay reproduces exactly and the computer can use the power with the same code. |
| Telegraph | `ChronoShift`, `DrawChronoField` | Two seconds in which the arrival point and **every traveller** are ringed and joined to it by a line, so the defender can see who is coming and where. |
| Arrival | `TickChronoShifts` | Travellers land spread around the point and are stunned for 1.5 s. Killing the chamber cancels the shift. |
| Field Emitter | `Kind.FieldEmitter`, 900 credits, 30 s, −100 power, 600 HP, `Prereq: Kind.Factory` | Three-minute charge. |
| Dome | `FieldZone`, `Fielded`, `ApplyDamage` | Four-tile dome for 12 s. `ApplyDamage` is the single hook every damage source goes through, so the dome absorbs shells, the storm, a warhead blast and radiation alike. It protects the enemy's own dome contents, not yours. |
| Its own nuance | `Fielded` | A dome raised over its own emitter protects the emitter, so the counter is to wait it out, attack elsewhere, or place the dome away from the emitter and kill that. Both halves are asserted in the rules. |
| Computer use | `ComputerChronoTarget`, `ComputerFieldTarget` | The field goes up over a threatened cluster (score ≥ 6: defenders×1.5 + attackers); the shift is used as a retreat when at least three of its units are below half health, landing them part-way home. |
| Recording | `ReplayEntry "chrono:"` / `"field:"` | Both casts are recorded with their exact targets and re-applied on playback. |

Evidence: 45 rule checks in `Scripts/ChronoFieldTests.cs` (gates, catalog, charge ownership, blackout, building
loss, who travels and who does not, the telegraph, arrival spread and stun, dome immunity for units and
buildings, no protection for the enemy, a dome absorbing a warhead blast, expiry, the emitter interaction,
the computer policies, save/load of a dome and a shift in flight, and both replay inputs) plus the
chrono/field half of `--superweapon-audit`.

## Phase 4 as built: the Lifter

| Piece | Where | What it does |
|---|---|---|
| Lifter | `Kind.Lifter`, 300 credits, 20 s, 140 HP, `Producer: DroneBay`, `Prereq: Barracks`, unarmed | Flies over water, cliffs and walls at 2.2 speed (slower than the Hornet). |
| Cargo | `Unit.Passengers` | Up to four infantry or rocket teams. Carried units are **removed from `Units`**, so vision, targeting, damage, pathfinding, the minimap and the AI cannot see them at all - which is what "inside the transport" has to mean. They keep their ids, health and orders and come back on unload. |
| Loading | `LoadTransport`, the right-click path in `Main` | With troops selected, right-clicking a friendly lifter boards them; a tank is refused. Loading is deterministic (ordered by id), saves with the game, and a lifter destroyed with troops aboard clears them: the cargo dies with it. |
| Unloading | `UnloadTransport`, the `Unload [U] / cargo n/4` button, `U` | Passengers are spread over the nearest walkable, unoccupied ground, so a drop over water or rock cannot silently swallow them. |
| Computer use | `TickComputerTransport` | Idle infantry near an empty lifter board it; a loaded lifter drops its cargo once a visible enemy is within eight tiles. |
| Art | `Scripts/Transport.cs`, `CatalogGlyph` | A twin-rotor airlift with a bay that glows amber and shows the passenger count as pips while it carries troops. |

Evidence: 12 rule checks in `Scripts/StrikeAircraftTests.cs` (capacity, infantry only, passengers leave the
world, passengers take no damage inside, unload returns them, a second load, and the cargo lost with the
aircraft) and the lifter section of `--strike-air-audit`, which loads by the real right-click path and
unloads with `U`.

## Phases

1. **Prerequisite field + one power end to end — landed.** See "Phase 1 as built" below. The `Prereq`
   field is in `Content.Definition` (enforced in `BuildRequirement` and `RecruitmentRequirement`), and the
   lightning storm runs from the build catalog through the charge badge, the targeting click, the telegraph,
   the damage, the blackout, the computer's own use and the counter.
2. **The other powers — landed.** The tactical warhead, the chrono shift and the Aegis field are built on the
   same charge/targeting/telegraph spine as the storm (see the two "as built" sections below).
3. **Aircraft: strike fighter and gunship — landed.** See "Phase 3 as built" below.
4. **Transport — landed; strategic bomber remains.** The Lifter is built (see "Phase 4 as built: the Lifter"
   below). The Condor bomber as the warhead's alternative delivery platform is still open: it needs an Airfield
   building and a delivery path that the existing warhead flow does not have.

Each phase lands with: rule checks (charge timing, damage, counterplay, save/load), an audit fixture that
fires the power and captures it, a scripted-match comparison (`--skirmish-compare`) to show the AI uses it,
and updated documentation. Balance numbers above are placeholders until the owner plays them.
