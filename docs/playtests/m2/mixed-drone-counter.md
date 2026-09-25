# Drone swarm and combined escort

Baseline `60ed1a3`, diagnostic-only extension of `--counter-benchmark`. Ordinary gameplay values are unchanged. The eight new cases use a 1500-credit unit budget cap, both starting sides, and separately Bastion/Bastion and Veil/Veil. They do not compare faction asymmetry.

| Force against ten Hornets (1500 credits) | Actual cost | Four variants |
| --- | --- | --- |
| Six tanks | 1320 | All tanks destroyed in 23.07–27.23 seconds; all drones survive undamaged |
| Four tanks + two Kestrels | 1440 | All drones destroyed in 17.53–18.50 seconds; 3–4 tanks and both interceptors survive |

This demonstrates an effective escort option using the current roster, not just isolated air-versus-air combat. It supports keeping these values for the first candidate. The unsupported armor result follows its inability to attack aircraft. Interceptors remain undamaged because Hornets cannot attack air, so this is not evidence that interceptors are invulnerable against enemy fighters or ground AA.

Setup uses the existing isolated compact-map encounter, cleared rocks, relocated cores, refreshed real vision and manual nearest-valid-target orders every three seconds; units with no target advance to the encounter center. Spawned units represent a pre-purchased army; prerequisite buildings, production time, reinforcement, human micro, model tactics and terrain are excluded. Actual expenditure differs due to composition and is reported, rather than claiming equal spend. All eight completed before the 120-second limit. Previous 16 basic cases also completed; the new output has its own `mixed-counter` type and timeout field.

Build passed with zero errors and six existing warnings. Benchmark exited 0. No broad gameplay regression is required for this diagnostic-only addition, and the current app's normal game logic remains equivalent. Evidence: `mixed-drone-counter.log`. This closes the bounded mixed escort question, not all human balance acceptance or mass-air/native performance.
