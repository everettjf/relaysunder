# Balance reference baseline

Reviewed 2026-09-08 after the user's recommendation. These are reference relationships, not an adopted balance patch or a claim that the current game is balanced.

## Sources and scope

- [Chrono Divide](https://chronodivide.com/) describes a browser recreation of Red Alert 2. Its [public Mod SDK](https://github.com/chronodivide/mod-sdk) documents field-wise rules/art overrides over original game data. Public SDK availability does not establish that the entire engine or original art is open source.
- [Chrono Divide API playground](https://github.com/chronodivide/game-api-playground) is a sample integration project, useful for studying the boundary between game state and bot decisions.
- [OpenRA](https://github.com/OpenRA/OpenRA) is a C# RTS implementation. Its [RA vehicle rules](https://github.com/OpenRA/OpenRA/blob/bleed/mods/ra/rules/vehicles.yaml) and [ship rules](https://github.com/OpenRA/OpenRA/blob/bleed/mods/ra/rules/ships.yaml) are concrete references. OpenRA RA is not RA2 or Chrono Divide. Links target a moving development branch; pin a commit before adopting a numeric baseline.

## First numeric comparison

The inspected OpenRA vehicle file defines 1TNK at cost 700 / HP 23000 / speed 113, 2TNK at 850 / 46000 / 72, and ARTY at 850 / 10000 / 72. Thus the medium tank costs about 1.21× the light tank, has 2× its health, and about 0.64× its speed. Artillery costs the same as the medium tank but has about 0.22× its health. These calculated ratios illustrate role tradeoffs; they are not complete combat evaluations because weapons, armor multipliers, prerequisites and map distances also matter.

Our current tank costs 220 with 220 base HP, while the siege crawler costs 320 with 130 base HP: artillery is about 1.45× the cost and 0.59× the health. This is a candidate for testing, not sufficient evidence to change either value. Our smaller maps, deployment time, projectile warning and AI response delay differ materially.

## Apply to this game

1. Measure first refinery income, income per miner per minute and time to replace a lost miner. Set production budgets relative to measured income.
2. Compare equal-cost forces, including travel time, deployment, repairs, power and model latency. Do not infer win rates from raw DPS or a passive defender fixture.
3. Measure ground/air counters separately: drone harassment must have a useful window, while anti-air must remain a cost-effective response. Advanced aircraft and conventional missiles need warning/interception/reload tradeoffs.
4. Photon arrays trade mobility and power dependence for concentrated fire. Test one array versus equivalent-cost armor, then cooperative arrays versus siege and air attacks.
5. For naval work, implement water locomotion and coastline/shipyard constraints before borrowing ship statistics. Ship roles must include counters and meaningful objectives.

No source code or art was copied from these projects. Next balancing changes should identify the source revision, hypothesis, scenario, measured result and accepted tradeoff.
