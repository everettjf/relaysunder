# Computer recovery after confirmed ore depletion

Computer recovery formerly treated a missing miner as an unconditional reason to salvage combat buildings and buy a replacement, even when every deposit was known empty. Recovery now checks observed ore knowledge: an unexplored or not-confirmed-empty deposit still permits mining investment. Actual hidden ore amounts are not consulted by the new decision helper.

When all deposits are confirmed exhausted, the computer stops replacing miners and does not rebuild a refinery unless a surviving miner carries ore that can be delivered. It retains combat assets instead of liquidating them for a nonproductive economy. Existing discovery, normal mining, spending prices and player options remain in place.

Five new simulation checks cover preserving structures, avoiding a replacement queue, unknown depletion retaining recovery, carried cargo requiring a refinery, and no-cargo empty-economy refinery suppression. Full rule suite passed 614 checks. This fixes a specific wasteful recovery loop; it is not proof that all possible endgame stalemates are resolved or that human balance is complete.

Final archive passed 614 self-tests and the full --native archive verifier (UI, six tutorial cases, naval training, native cached-drone controls and post-run signature). Six Standard support-enabled scripted matches finished at 366/373 seconds (Ashen Crossing), 250/271 (Split Basin), and 323/328 (Tidal Reach), Bastion/Veil order. These are regression scenarios, not human win-rate evidence. Logs: exhaustion-archive.log, exhaustion-packaged-tests.log, exhaustion-skirmish.log.
