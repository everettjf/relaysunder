# Half-size default tiles — 2026-09-10

All six selectable maps now start at 0.4 zoom instead of 0.8. Tile width and height are halved; HUD size, world geometry and unit statistics are unchanged. Mouse wheel and +/- still zoom in, and Home restores the new default. Legacy compact saves retain their original camera setting.

The macOS app and local ZIP were rebuilt without notarization. Exported self-test: TESTS_OK 846. Extracted archive UI/camera audit passed. Native 3840×2160 rendering passed for all six map openings, paid 150-second bases, overview, minimap corners and camera bounds, with no engine errors. Frontier Expanse base capture was visually inspected.

Evidence: `.build-cache/half-tiles-maps.log`, `/private/tmp/ra7-half-tiles/`; export `.build-cache/tile-half-export.log`. Full archive verifier stopped at the music audit because of an ObjectDB shutdown warning (6 instances), despite functional music checks passing. This is not a clean release acceptance result; recorded in TODO.md.
