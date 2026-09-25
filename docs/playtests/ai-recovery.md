# Hybrid AI outage recovery

Build: 2026-09-09T20:34:53.933848+00:00.

Consecutive failed model replies now schedule retries after 5, 10, 20 and then at most 30 game seconds. A separate retry deadline prevents ordinary scheduling or releasing manual control from bypassing the cooldown. Paused simulation does not retry. Successful responses clear the failure streak; new/loaded sessions reset it through existing AI metric reset. The configured model remains selected.

The sidebar explicitly shows LOCAL RULES / MODEL OFFLINE and the monitor button becomes AI fallback. The monitor displays remaining retry time. Live local reactions and existing player orders remain enabled; a successful reply restores the hybrid indicator and announces reconnection. Obsolete-request cancellation retains its separate branch and is not counted as a connection failure.

AI_RECOVERY_OK injects completed failure/success responses into the actual Main._Process path. It verifies the five successive delays (5/10/20/30/30), advancing simulation, retained manual revision/source, no early dispatch even when the ordinary scheduler is due, pause, restored UI state and new-session reset. No service was stopped or real model requested by this fixture. This does not establish real-server outage behavior, model concurrency performance or inference quality.

The exported native UI audit and independent archive verification passed, including 619 simulation self-tests, tutorial/naval training flows and archive integrity/signature. See ai-recovery-native.log and ai-recovery-archive.log.
