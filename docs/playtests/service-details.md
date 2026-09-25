# Air and naval facility detail validation

2026-09-09. Extended the Mac native contextual-label audit to inspect damaged DroneBay and Shipyard details with repair enabled, zero credits and insufficient power. It verifies repair-funding text, 35% service, minimum text height within the allocated 46 logical pixels, and blackout/0% service after disabling each facility.

The initial fixture failed because it disabled a power plant rather than removing generation. Current `Supply` counts ready generators regardless of `DisabledUntil`; that fixture was still fully powered. The audit now destroys its provided generator to exercise real low power. This changes test setup, not gameplay power rules. Whether generator blackout should interrupt supply remains a separate gameplay decision, not proven by this audit.

Build passed with zero warnings/errors. Corrected native Metal run exited 0 with SERVICE_DETAILS_OK and CONTEXT_LABELS_OK at 3456×2160 content. Log: `service-details-native.log`. Full headless UI regression exited 0; log: `service-details-ui.log`. User saves/settings were not modified. Shipyard is spawned for UI state testing, so this is not evidence of legal coastal placement or repair gameplay. Per the user's latest direction, subsequent platform work prioritizes macOS and defers Windows.
