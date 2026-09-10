# Regroup, save and defense lifecycle

Extended the existing dispersed-reserve test through actual save encode/decode/restore, without using the player's quicksave. The restored in-progress regroup route retains its action/path/revision. A newly spawned visible ground raid near the computer core redirects that regrouping tank to attack; after the raider dies, the tank returns to offensive advance with no stale target.

Build passed with zero warnings/errors. Full simulation suite completed with TESTS_OK 570 and process exit 0 (`regroup-defense-lifecycle-tests.log`). The three added lifecycle checks passed alongside previous actual convergence/attack launch and manual/model priority tests. This turn changes tests only; game behavior is the previously implemented regroup/defense integration. It verifies state transitions through simulation APIs, not a native live-match save/load gesture. Exported archives predate these recent gameplay changes.
