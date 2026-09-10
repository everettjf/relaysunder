# Rejected continuous rotor outline experiment

September 9, 2026. Tested four closed DrawPolyline rotor contours in place of one DrawMultiline containing 44 disconnected segments. Radius, 11 edges per rotor, width, color and antialiasing retained; shared endpoints changed stroke joins. Fixed initial-frame RGB differences were confined to the drone region (1260,675)–(1983,1092) at 3840 × 2160. Pixel identity was not claimed.

Matched dense-defense profile, 1,800 samples, native Metal on Apple M3 Pro, same initial and minimum entity counts:

| Metric | Retained implementation | Experiment |
|---|---:|---:|
| Hornet mean CPU draw/frame | 0.8969 ms | 1.8235 ms |
| Wisp mean CPU draw/frame | 0.4421 ms | 1.1209 ms |
| Unit phase mean | 4.719 ms | 6.292 ms |
| Frame median | 16.72 ms | 17.91 ms |
| Frame P95 | 19.67 ms | 21.09 ms |

Water, effects/fog and UI costs stayed near baseline while drone costs increased. The experiment was rejected. AirWarfare.cs was restored byte-for-byte from its pre-experiment copy; restored build passed. No experimental code was exported and the existing Mac application remains authoritative. The latest retained performance baseline is current-ui-performance.md. Scope limitations there also apply here.

Next rendering work should target reuse of static drone geometry or imagery, not splitting the batched rotor submission into additional antialiased polylines. Any replacement must preserve high-resolution clarity and pass matched performance and visual checks.
