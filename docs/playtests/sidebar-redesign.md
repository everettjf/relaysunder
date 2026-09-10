# Graphite UI and full-width macOS layout

Implemented September 9, 2026 for the request to refine the UI, reduce type size, replace dark green, and remove fullscreen side bars.

## Changes

- Graphite and blue-gray surfaces, pale blue accents, muted secondary text, and warm warning colors.
- Smaller HUD, catalog, and detail typography with distinct name, price, and status hierarchy.
- Build and production tabs share the catalog area. Unit commands appear for selected troops; repair, salvage, and cancellation appear for eligible selected structures.
- Pause, save/load, settings, main menu, surrender, and quit are consolidated under Menu.
- Canvas aspect expansion replaces letterboxing. Sidebar, lower HUD, overlays, camera bounds, placement bounds, and world-label avoidance adapt to viewport size.

## Verification

- Native Metal render: 3840 x 2160 window and 3840 x 2160 content, logical canvas 1422 x 800; sidebar reaches right edge.
- Windowed render: 1280 x 800 window and content, logical canvas 1280 x 800.
- Both rendering audits verified troop/building/empty selection contexts, actual catalog label data, and cursor-anchored zoom in the expanded battlefield.
- Native screenshots: sidebar-build-native.png and sidebar-production-native.png.
- Exported macOS app: 573 self-tests passed. Independent archive extraction passed checksum, CRC, member validation, code signature, standalone self-tests, and UI lifecycle regression checks.
- Current package main-menu screenshot was visually inspected through computer use. Additional coordinate-click verification could not finish because the computer-use service returned noWindowsAvailable; this is not counted as a passed manual interaction check.

## Package

Signal Front-macOS-local.zip, built 2026-09-09T16:10:47.982601+00:00.
SHA256: 6c8f195f342ffe0299b9cd46db7de205dbacad7dcee407dcde321048e0ca9b0c

Development build, locally ad-hoc signed and not notarized. Windows update deferred per user request. This UI change does not establish release readiness or sustained 60 FPS at the enlarged render resolution.
