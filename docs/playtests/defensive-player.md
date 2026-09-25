# Defensive scripted player experiment

Added opt-in `--defensive-player` to the skirmish benchmark. It redirects up to eight nearby healthy infantry/rocket/tank units to visible ground raiders within seven tiles of the core, releases lost contacts to regroup, and suppresses launching a new offensive while the raid persists. It uses ordinary manual order APIs, no hidden contacts or free resources. Default baseline policy is retained. Build: zero warnings/errors. Six Standard scenarios executed; process exit 0 means the benchmark ran, not that every match resolved.

| Map | Player faction | Seconds | Outcome |
| --- | --- | ---: | --- |
| Ashen Crossing | Bastion | 900 | Unfinished at limit |
| Ashen Crossing | Veil | 447 | Computer |
| Split Basin | Bastion | 307 | Computer |
| Split Basin | Veil | 277 | Computer |
| Tidal Reach | Bastion | 521 | Computer |
| Tidal Reach | Veil | 254 | Computer |

Five ended in computer victory. Ashen/Bastion remained unfinished at 900 seconds, unlike the baseline 350-second computer win. No Atlas was produced. Tidal/Bastion produced two computer frigates; Tidal/Veil produced one.

The unresolved final state includes five player infantry/rockets in Player hold with reason Player objective complete; the benchmark only stages Pending/Rally or its exact regroup reason. These completed defenders therefore are not restaged by this policy. One additional regrouping infantry is injured below the normal staging threshold. The player has no surviving harvester; the computer retains two harvesters but only core/refinery/power structures. This is evidence of a benchmark-policy limitation and an economic endgame worth inspecting, not proof that a human-controlled match is irrecoverable.

Next: handle completed defensive missions and degraded-economy decisions in the scripted policy, then rerun this exact scenario before drawing balance conclusions. Do not hide the unresolved match behind the benchmark completion marker. Raw evidence: `defensive-player-skirmishes.log`. Game rules and balance values were not changed; release gates remain open.
