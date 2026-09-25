# Artillery rally deployment — September 10 checkpoint

A produced siege crawler retained its `move`/`Rally` mission after arriving. Deployment was reset even with no remaining path, preventing automatic fire. Deployment now resets while movement is pending or actually occurs, and accumulates while stopped. Costs, damage and health are unchanged.

The regression reproduces a paid factory order, travel, save/restore at arrival, deployment delay and real damage without a follow-up command. Before the fix deployment stayed zero and the visible target retained 550 HP; after deployment reached 4.5 seconds and target HP fell to 472. Four new checks passed, bringing that source checkpoint to 703.

The native Split Basin / Veil / Standard fortified diagnostic finished through core destruction at 204.65 seconds and the actual debrief replay passed. Player siege launches increased from the previously observed inactive batteries to six measured launches; the computer launched 25 shells. The player still lost. This fixes a concrete deployment fault, not overall balance. See `artillery-rally-native.log`, `artillery-rally-fortified.log` and `artillery-rally-results.json`.

This checkpoint used the original compact map; expanded battlefield acceptance is tracked separately in `expanded-maps.md`.
