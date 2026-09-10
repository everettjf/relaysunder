# Infantry equipment and catalog consistency

Rifle and rocket infantry now have armored boots/greaves, a belt and chest plate, team-colored shoulder armor, a backpack, helmet faceplate and gripping hands. Rifles have a receiver/sight; rocket troops carry a thicker shoulder tube with colored muzzle bands. Up-facing weapons are drawn behind the body. The compact silhouettes retain the existing unit scale and walking stride. Catalog glyphs share this geometry.

Infantry tracers now originate at the same weapon tip geometry using immutable shot kind and direction. Rocket health bars moved upward to clear the raised launcher. Combat rules, costs and damage are unchanged.

Source build passed with zero warnings/errors. Native 3840 × 2160 before/after frames were inspected for both roles, eight headings, both teams, normal and close zoom. A wounded/firing frame verifies barrel origins and raised health bars; helmet selection passed at 0.7, 1 and 2 zoom. Walking pose uses a controlled path/clock sample, not a full animation playthrough. These remain stylized vector soldiers; this does not close overall art or gameplay acceptance.

Evidence: `infantry-before.png`, `infantry-headings.png`, `infantry-normal.png`, `infantry-fire-wounded.png`, `infantry-art-build.log`, `infantry-art-render.log`.

A short native full-armies fixture started with 128 mobile units (80 air, 32 ground, 16 sea) and reached a minimum of 89 during the 180-frame sample. Frame median/P95 was 16.66/16.85 ms. Rocket drawing averaged 0.4366 ms per frame with 12.37 visible rocket troops (35.29 microseconds per instance, CPU submission only). No rifle draw entry was present in this mixed fixture. This is a non-isolated short workload, not an old/new speed comparison, a sustained 128-unit test, or full-match performance acceptance. See `infantry-art-performance.log`.

The rebuilt macOS archive passed independent extraction, 688 standalone rule checks, UI/lifecycle, all six map/faction tutorials, naval training and integrity/signature verification. See `infantry-art-archive.log` and `infantry-art-archive-ui.log`. Public release acceptance remains incomplete.
