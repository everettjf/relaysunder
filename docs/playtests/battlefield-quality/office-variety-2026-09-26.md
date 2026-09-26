# Office silhouette distribution — 2026-09-26

Eligible roadside offices shared gameplay variant numbers, which also chose their facade variant. This meant the same-capacity strongpoints repeatedly used the same authored roof even though the atlas already contained two options. The renderer now chooses office silhouette from fixed lot coordinates using a mixed integer hash. Eligibility, capacity, placement, collision, ownership and simulation state do not change. Non-office scenery keeps its authored variant, including retail frontage.

The chosen variant is shared by body-height and night-window projection. Both authored heights remain within the same capacity tier: 2.00/2.30 for two-person buildings, 3.80/4.37 for four-person buildings, and 6.00/6.90 for six-person buildings. These are model heights, not floor counts. No new textures or atlas expansion were required.

[Day overview](office-variety-day-2026-09-26.png) · [Snow close-up](office-variety-snow-2026-09-26.png) · [Night overview](office-variety-night-2026-09-26.png).

The first native check failed: a weak coordinate mix selected the same variant for all six large offices on map 20. Adding integer avalanche mixing corrected that distribution. Fresh native captures passed for maps 13/20/21, all three capacities, both variants and zooms 0.8/1.5: 36 scene captures plus six four-direction garrison-window captures. Alpha-body picking and read-only world hashes pass. Exact counts are in [the data record](office-variety-2026-09-26.json); for map 20, large offices now split 3/3. This is a stable distribution, not a guarantee that any arbitrary small group contains both variants.

The existing night audit additionally passed 42 captures covering day/night at default and closer zoom, unknown areas, office scouting memory, window projection, six military body paths, incoming warnings and bilingual settings. Selected normal-zoom day/night and close-up snow frames were visually inspected. Some adjacent towers can still match; there are still only two existing silhouette variants per archetype, so the wider city-art expansion remains open.

Debug compilation passed with zero errors and one NU1900 feed-access warning. Both native audits exited zero without engine errors. All 138 map previews were freshly captured and reimported after the rendering change; preview provenance and the 63 changed preview inventory hashes were then updated. The 138-preview, 237-asset, architecture, 304-flag documentation and whitespace checks pass. This source increment is newer than the v4 playable ZIP. No foreground performance, physical input, audio or user visual acceptance is claimed.

Reproduce the focused inspection with:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --office-variety-render --capture-dir=.build-cache/office-variety
```
