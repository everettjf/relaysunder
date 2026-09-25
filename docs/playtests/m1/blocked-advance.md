# M1 — enclosed destination recovery

2026-09-13, source worktree after e19f40a; not exported to dist yet.

The historical hybrid failure reports artillery outside firing range with enemy buildings blocking the core approach. A deterministic fixture encloses a core's four adjacent cells with buildings and orders a battery nine tiles away to advance.

Before: the first movement assertion fails (blocked-advance-before.log). Approach returned the original position when all four neighbors were blocked, leaving the mission alive but with no movement.

After: attack-move uses a partial path to the nearest reachable perimeter if the destination cannot be reached. The destination/order/player authority stay unchanged; ordinary visible-target combat attacks the defenders. Plain move and hold do not gain this behavior. A failed route also receives a new 1.2-second retry deadline; previously, retries after the initial deadline could occur each tick.

The six regression assertions pass, including real damage, manual authority, hold, retry frequency and impassable terrain. The full suite passes TESTS_OK 1271 (blocked-advance-after.log). Compilation has zero errors and eight existing warnings, including vulnerability-feed access warnings. The first sandboxed full run encountered a test replay directory permission error; the authorized full rerun passed.

The native Frontier Expanse / Bastion / Standard / fortified / qwen2.5:7b run reached its 900-second audit limit (frontier-hybrid-c39926d.log). The player core took damage, but combat stopped late. This is a failed full-match gate. Late snapshots show model retreat survivors and miners not resuming normal duties; these are the next concrete recovery leads. Window focus was retained for 899.4 of 908.4 wall seconds, so this is not a completely focused performance baseline. M1–M4 remain active; this fixes one reproducible cause, not all AI/economy behavior.
