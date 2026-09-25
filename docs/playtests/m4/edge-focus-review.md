# Edge-scroll failure attribution

A targeted native reproduction recorded focused=False, running=True, finished=False, suspended=False, paused=False, offset=(0,0), viewport=(1536,960), battlefield=(1236,960), minimap=(22,100)-(178,232). The simulated pointer (2,400) was outside the minimap. EdgeScrollAt therefore returned at its intentional focus guard.

The native UI audit now requests focus and waits 250 ms before the focus-dependent control checks. The display still denied focus; it fails with an explicit prerequisite message rather than an ambiguous scroll failure. Production behavior is unchanged. The headless UI regression passes, including the control logic, but is not native focus/input certification.

Evidence: `edge-focus-diagnostic.log`, `edge-focus-native.log`, `edge-focus-headless.log`. All processes are terminal; the first two fail and the headless run exits 0. The complete sweep's native gate remains open. User display-session context has been requested; other development can continue. This replaces the earlier merely suspected attribution with assertion-time evidence, not with a claim of successful focused interaction.
