# Interface refinement — 2026-09-09

- Logical viewport base: 1440 × 900, canvas-items stretch with expand aspect. Native 3840 × 2160 resolves to 1600 × 900 logical pixels, preserving full render resolution and filling both edges.
- Compared with the previous 1280 × 800 base, interface scale decreases about 11%; the sidebar occupies 18.25% of a 16:9 display instead of 20.53%.
- Graphite/slate surfaces, blue selection accents, reduced border contrast and panel corner radii. Catalog hover/pressed states now use a consistent left accent instead of a full heavy outline.
- Smaller HUD, sidebar title, economy hint and selection/feed text; catalog text remains readable at its existing 11/10 logical sizes.
- Native fullscreen captures and input/layout checks passed for troop, production and empty selection contexts, catalog data and expanded battlefield camera anchors.
- Headless UI audit passed; Godot reported 8 ObjectDB instances at test shutdown. This check does not establish leak-free long-session behavior.

The dark unexplored battlefield is fog of war; the capture contains no aspect-ratio letterboxing. Actual Intel and other physical displays remain untested.

Exported macOS app also passed native 3840 × 2160 sidebar rendering. Archive verification passed 614 self-tests, UI checks, six training cases, naval training, native cached/direct drone rendering, checksums and signature checks.
