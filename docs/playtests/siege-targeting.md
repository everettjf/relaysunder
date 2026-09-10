# Artillery automatic siege priority — September 9, 2026

A real-model cohort test exposed a gameplay gap: both baseline and factored input selected hold for non-retreat artillery. Automatic fire chose the closest enemy, repeatedly shelling infantry while a visible core was within the artillery firing band. The model prompt already describes artillery as a siege role, but local firing did not reflect that role.

Automatic artillery target acquisition now prefers buildings, then distance and stable id. Existing explicit player/model attack targets retain priority. Visibility, compatible combat layer, unobstructed weapon line, minimum/maximum range and deployment checks remain in place. Other weapons retain distance-first acquisition. This improves the siege role even while a model is waiting or chooses hold; it does not claim the model selected a good strategic target.

Five regression checks cover actual building-directed shell launch and impact, explicit player infantry targeting, a hidden/obstructed core, and an out-of-band nearby building. All 638 source checks passed. Twelve full Standard-difficulty rules-only simulations (baseline/siege player policies, three maps, two factions) ended by core destruction within 224–514 seconds without economy/population invariant errors. These scripted tests do not establish human balance or native frame performance. See siege-target-results.json and corresponding logs.

The rebuilt Mac archive independently passed 638 checks, UI lifecycle, all six tutorial cases, naval training and checksum/CRC/signature verification. See siege-target-archive.log. The package includes diagnostic shared-facts and map/faction audit options; shared facts remain off for normal gameplay.
