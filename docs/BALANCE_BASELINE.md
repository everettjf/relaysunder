# M2 baseline — existing roles and review cases

Inspected at c39926d (2026-09-13). This is a source-based baseline, not a completed balance verdict. Costs/health/build times are from Content.cs; movement/range are from Unit in Simulation.cs. Seconds assume normal production efficiency. No balance values have been changed for this report.

| Unit | Cost | Production s | Base HP | Base speed tiles/s | Range tiles | Intended role / counter to verify |
| --- | ---: | ---: | ---: | ---: | --- | --- |
| Rifle squad | 70 | 6 | 75 | 1.4 | 2.8 | Cheap infantry, counters rocket teams; vulnerable to tanks/anti-infantry |
| Rocket team | 120 | 9 | 65 | 1.1 | 4.2 | Ground anti-armor; vulnerable to rifles; does not attack air |
| Battle tank | 220 | 13 | 220 | 1.05 | 3.7 | Front line, kills infantry; vulnerable to rockets |
| Siege crawler | 320 | 18 | 130 | 0.7 | 2.5–6.5 | Deployed siege; vulnerable inside minimum range and to air |
| Repair rover | 150 | 10 | 100 | 1.4 | 2.3 repair | Paid ground repair; unarmed, requires protection |
| Harvester | 250 | 12 | 180 | 1.25 | — | 160-credit cargo, vulnerable economic investment |
| Wisp scout | 100 | 8 | 70 | 2.1 | — | Unarmed vision; vulnerable to anti-air |
| Hornet drone | 150 | 10 | 85 | 1.8 | 2.8 | Light ground raider; anti-air/interceptors counter it |
| Kestrel interceptor | 280 | 16 | 140 | 3.2 | 4.6 | Air-only fighter; no ground damage |
| Atlas missile carrier | 550 | 24 | 180 | 0.65 | 4–10 | Slow stand-off ground strike; missiles can be intercepted |
| Tidebreaker frigate | 380 | 20 | 360 | 1.1 | 7 | Water movement, surface/coastal fire; vulnerable to air |
| Skyhammer strike fighter | 400 | 22 | 120 | 2.88 | 1.2–3.2 | Heavy ground attack on a pass; long reload, vulnerable to AA |
| Marauder gunship | 340 | 18 | 160 | 1.44 | 4.4 | Sustained ground attack; vulnerable to interceptors/AA |
| Lifter transport | 300 | 20 | 140 | 2.2 | — | Carries four infantry; unarmed, passengers lost if destroyed |

Base HP excludes Bastion's 15% bonus to tanks, repair rovers, siege crawlers, missile carriers and frigates. Veil gains 15% speed except harvesters. Bastion rover repair is 12 HP per paid pulse versus 9 for other factions. These existing distinctions should be evaluated before inventing new faction mechanics.

Static defenses: turret 200 / 350 HP / 4.1 ground range; Sentinel 220 / 300 HP / 5.8 air range; Photon array 420 / 420 HP / 5 ground range; Aegis 320 / 300 HP / 4.5 missile interception range. They consume power and cannot all answer the same target layer. Dedicated missile interception is not ordinary weapon DPS.

Do not derive siege DPS simply from Combat.Damage: moving shells, area resolution, deployment, interception, impact delay and target movement are material. Use actual simulated engagements for comparisons.

## Existing faction powers

- Both factions' factory support costs 400, requires full power and visible terrain, with 90-second cooldown. Bastion Siege Pulse and Veil Blackout Field have different effects.
- Bastion Storm conduit: 1200 cost / 40 s construction / 700 HP / 150 power demand; Field emitter: 900 / 30 s / 600 / 100 power.
- Veil Missile silo: 1400 / 45 s / 700 / 175 power; Chrono chamber: 1000 / 35 s / 650 / 125 power.
- Charge timers, warning windows and active effects must be reviewed alongside the purchase price; a full balance judgment is pending.

## Three-map review matrix

| Map | Existing geometry | Questions requiring actual match evidence |
| --- | --- | --- |
| Frontier Expanse | 96×72, cores 75 tiles apart, two staggered ridges, four deposits | Can either spawn expand before local ore exhausts? Are flanks useful rather than simply longer? Does slow siege join a battle in time? |
| Tempest Coast | 96×72, cores 75 tiles apart, sea north of y=20, four deposits | Can each side place a shipyard with current spacing? Can naval fire influence the coast while inland remains viable? Are the two contested ore positions comparably accessible? |
| Mesa Shelf | 80×60, cores 63 tiles apart, mirrored raised shelves and ramps, four deposits | Can either side contest the relay and forward ore? Do ramp routes support movement without permanent queues? Is the plain an effective alternative? |

For each map run Bastion and Veil, record policy/seed/build, first meaningful contact, expansion, income, army composition, major losses, support use and match end. Compare cause before changing values. Existing scripted-player policies are not human strength ratings.

Pending M2 outputs: actual six-combination review, targeted counter-engagements where uncertainty persists, any justified data/layout changes and user pacing feedback. This baseline does not close M2.

## Follow-up evidence

The [18-case difficulty matrix](playtests/m2/focus-difficulty-recovered.md) now completes after strike-mission fixes. [Basic counters](playtests/m2/counter-engagements.md) and [mixed drone escort](playtests/m2/mixed-drone-counter.md) support existing roles without changing values. These supersede the earlier pending automated evidence, while real-play pacing, terrain tactics and subjective faction balance remain unverified.
