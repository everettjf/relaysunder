# M1 — expired model retreat recovery

2026-09-13. The preceding c39926d native Frontier hybrid match timed out at 900 seconds. Its 720-second snapshot contains multiple model-retreat survivors and inactive miners; combat stopped after damaging the player core. This report does not reinterpret that run as success.

HybridAi previously resumed safe mining only for Rules-origin retreats. GroundRecovery likewise excluded model-origin retreats. After the existing 20-second intention grace period, safe settled model-retreat miners now resume an available mining cycle; eligible recovered ground units return to local staging. Manual locks, active threats, outstanding travel and critical health remain protected. Local orders increment revisions and reject old provider replies.

Full suite: TESTS_OK 1280 (model-retreat-recovery-tests.log). Nine new checks cover fresh intentions, expired recovery, real resource delivery, late-response rejection, manual authority, threats, ground regroup and critical survivors. During test development the paid-delivery fixture initially lacked a refinery; it now includes one. An existing immediate-arrival regression exposed a queued zero-distance route: recovery now permits already-arrived units while preserving queued travel to a distant goal.

Build: zero errors, existing warnings retained. Native enabled-model long-match revalidation still required. This is not a complete M1 acceptance or an exported package.
