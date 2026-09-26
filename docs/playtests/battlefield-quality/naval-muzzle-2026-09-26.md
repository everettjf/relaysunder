# Authored naval muzzle anchors — 2026-09-26

Tidebreaker direct-fire effects previously used the generic point above the hull center. Three faction atlases now carry 32 muzzle offsets each, projected from the retained Blender model's forward gun/rail/lance face through its actual camera. The runtime selects the same quantized frame as the ship artwork. The procedural fallback uses its forward turret and barrel geometry. The generating script emits the same metadata for future rerenders; model/PNG files were not changed.

The atlas verifier checks all 96 offsets for finite coordinates and nearby nontransparent barrel pixels, alongside existing unique-frame/gutter checks. The new `--camera-render-audit --naval-muzzle-render` prepares open water and executes real attacks: three faction shooters, eight headings, 24 native captures. Every shot damages its target, matches the displayed heading and authored muzzle, and retains its origin when the shooter is temporarily moved/turned. Capture preserves the world hash. Representative Bastion and Veil frames were visually inspected. These are prepared water fixtures with a legacy target ship, not natural naval matches or a full sea/air acceptance pass.

Build passed with zero errors and one NU1900 network warning; native run exited 0 (`NAVAL_MUZZLE_RENDER_OK fixtures=24 captures=24`). Logs: `.build-cache/naval-muzzles-bake.log`, `.build-cache/naval-muzzle-build.log`, `.build-cache/naval-muzzle-native.log`. This source is newer than the v5 package. Airborne weapon anchors, full battle readability, environment finish and final user-experience verification remain open.

![naval-muzzle-Bastion-0](naval-muzzle-Bastion-0.png)

![naval-muzzle-Veil-3](naval-muzzle-Veil-3.png)

All 138 previews were freshly captured/imported; their manifest and the 237-asset inventory passed. Architecture, documentation/308 flags, Python syntax and diff whitespace checks passed. Existing macOS/Windows export filters include the updated atlas metadata. No new app package was produced.
