# Direct drone rendering acceptance

The new armored body definition is shared between startup caching and direct rendering. A native 4K / 2.5× inspection with --direct-drone-bodies verified both teams, Wisp/Hornet geometry and weapon details. Native input checks passed at 0.75, 1 and 2.5 zoom. The log confirms cachedDraws=0, so this evidence actually exercises direct rendering.

Compared with the cached native frame, 58,733 RGB pixels differ within (828,455)–(2202,1249), confined to the drone region. Visual inspection found the same complete body details with sampling/edge differences; pixel identity is not claimed. This is explicit fallback-path coverage at 4K, not a physical 8K display test or a performance guarantee for uncached rendering.

The --native archive verifier now runs both cached and direct cases from the independently extracted current application, retaining separate logs/captures and verifying bundle signatures after both runs. No gameplay/export change was required for this additional verification coverage.

Extended independent archive suite passed: 614 self-tests, UI/tutorial/naval flows, cached native rendering/input, direct native rendering/input, and signature/integrity checks. See drone-fallback-archive.log and drone-fallback-packaged.log/.png.
