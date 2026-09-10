# High-resolution drone body reuse

The fixed Wisp/Hornet body is rendered once per team into a transparent 512 × 512 viewport representing 64 × 64 logical units (8× density). It is read into a mipmapped ImageTexture, then the temporary viewport is freed. Viewport premultiplied alpha is converted to straight alpha and transparent edge colors are repaired before mipmap generation. Weapon direction and Hornet weapon ring remain live; shadow, selection, health, fog and drawing order retain their previous paths.

Startup/unavailable/headless cases retain direct geometry. Display density beyond eight pixels per logical unit also uses direct geometry. Density is based on actual window pixels and logical viewport width: initial use of ViewportTexture.GetWidth overestimated HiDPI density and incorrectly triggered fallback, discovered by adding a draw-hit check. Current 4K maximum-zoom fixture reports 6.751 pixels/unit and four cached drone draws.

Native visual comparison: both teams and both drone types at zoom 2.5. Both original and cached frames were inspected; the cache preserves visible body features and transparency. RGB differences affect 42,909 pixels within the drone region, so pixel identity is not claimed. The earlier zero-difference screenshot exercised fallback and is not evidence for cached quality. Retained images: drone-detail-direct.png / drone-detail-cached.png.

Final matched 1,800-sample dense-defense benchmark at actual 3840 × 2160 on Apple M3 Pro / Metal:

| Metric | Direct body baseline | Final cache |
|---|---:|---:|
| Hornet CPU draw mean/frame | 0.8969 ms | 0.4621 ms |
| Wisp CPU draw mean/frame | 0.4421 ms | 0.1270 ms |
| Unit draw phase mean | 4.719 ms | 3.899 ms |
| Main draw median | 8.254 ms | 7.401 ms |
| Frame median | 16.72 ms | 16.66 ms |
| Frame P95 | 19.67 ms | 17.55 ms |
| Frame max | 25.04 ms | 23.59 ms |

Same mean visible counts (Hornet 21.51, Wisp 15.69), initial workload and minimum living count 93. This is sequential single-machine evidence, not guaranteed FPS. Audio/model calls and full normal-process behavior remain outside the synthetic benchmark; see current-ui-performance.md for scope. Stable 60 FPS remains unproven. Base/zoom/reset captures passed. No external raster asset was added; source asset inventory remains unchanged.

Final Mac package: normal native main-menu startup printed DRONE_BODY_CACHE_READY and exited cleanly. Independent archive verification passed 609 self-tests, UI lifecycle, six guided tutorial cases, naval training, signature and integrity checks. Logs: drone-cache-native-app.log, drone-cache-archive.log, drone-cache-packaged-ui.log.
