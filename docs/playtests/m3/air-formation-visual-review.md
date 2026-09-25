# Actual mixed-air formation rendering

Baseline `0006b7e`. Rotation rendering now also creates 64 friendly aircraft covering Wisp, Hornet, Kestrel, Skyhammer, Marauder and Lifter on Frontier Expanse. It calls actual FormationSlots and player move orders, advances 40 simulated seconds, asserts each aircraft reaches its slot, then captures selected formation at 1.0 and 1.8 zoom. The first setup incorrectly used the smaller map with an out-of-bounds center and failed; corrected to the intended 96×72 map before acceptance.

Native final run exits 0 with AIR_FORMATION_RENDER_OK and the existing rotation sweep marker; actual window 1280×800. Both captures were visually inspected. The 1.25-tile formation keeps silhouettes and selection corners visible substantially better than the deliberately compact defense-heavy workload. At full cap some outlines overlap; zoom 1.8 improves individual identification. No spacing or collision changes are justified by this bounded view alone.

This closes inspection of a settled, single-team mixed formation, not opposing crowded combat, focus, long-term performance or subjective usability. Rendering runs do not wait for a model. No new gameplay changes in this commit. Screenshots local-only: `/private/tmp/ra7-air-formation-final/air-formation-1.0.png` and `air-formation-1.8.png`. Raw evidence: `air-formation-visual.log`.
