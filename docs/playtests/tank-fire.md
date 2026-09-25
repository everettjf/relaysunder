# Tank tracer alignment

Tank hits previously used the generic ground-shot origin, eight pixels above the unit center, despite the raised forward barrel. Direct weapon shots now retain the firing unit kind alongside immutable launch and target positions. Tank tracers and a brief launch flash use the same facing-based muzzle calculation as the tank barrel endpoint (24 forward, 11 high). No live shooter lookup is used; moving, turning or removing it cannot drag an already emitted tracer.

Damage, weapon cadence, target checks, visibility gates and non-tank effects retain their existing behavior. Shot records are transient and are not part of save data. The optional kind defaults to null for existing impact, healing and photon events.

Source build passed with zero warnings/errors. Native 3840 × 2160 capture was visually inspected across eight headings and both teams: `tank-fire-headings.png`, `tank-fire-native.log`. This static fixture verifies drawing and does not establish performance or full-battle acceptance.

Mac package 2026-09-09T21:26:24.175464+00:00 passed 625 standalone checks and independent archive UI, tutorial, naval, integrity and signature verification. Transcript: `tank-fire-archive.log`. Native screenshot evidence above is the source runtime; no new native full-match test is claimed.
