# Bound AI-monitor scanning cost

Build: 2026-09-09T20:51:10.010176+00:00.

Hybrid monitoring previously rescanned all eligible units and their sensed contexts every rendered frame, even with its panel closed. Ordinary monitor sampling now runs at most every 250 ms of wall time. Actual request dispatch, response application and opening the monitor invalidate the sampling deadline, preserving immediate important feedback. New-session reset clears the deadline and tracked eligibility. Gameplay request scheduling, unit AI levels and local reactions are unchanged. Diagnostic queue-age observation can be up to 250 ms late; model scheduling does not use that diagnostic timestamp.

The UI audit inserts a newly eligible unit between samples, exercises 249 intervening monitor calls, confirms no early rescan, verifies the next sample records it, removes a dead unit at the following sample, and verifies opening requests immediate refresh. Existing injected-response recovery checks still pass. The exported independent archive passed 619 self-tests, UI (AI_MONITOR_CADENCE_OK), tutorial/naval flows and integrity/signature.

The full native qwen2.5:7b rerun completed naturally after 281.35 game seconds / 281.56 wall seconds, displayed the debrief and restarted through the actual replay button. It applied 124 model orders, recorded 0 request failures, 2 obsolete-request cancellations and 11 safeguarded rejections. The 16,693 frame intervals had median/P95/max of 16.67/24.73/67.97 ms, with peak 53 mobile units. Model response median/P95/max were 8.65/14.2/14.4 seconds; maximum logged request scheduling age was 108.6 seconds.

The prior run's frame P95 was 24.99 ms, versus 24.73 ms here. The small difference, changed battle duration (365.57 versus 281.35 game seconds), different decisions and model warm state do not establish a meaningful FPS improvement. The scan-frequency bound is verified; it does not solve model latency or GPU contention. No stable-60-FPS claim. Retain the low-overhead diagnostic sampling, but do not spend more complete matches repeating this same tiny comparison without a new hypothesis.

Evidence: ai-monitor-native.log, ai-monitor-native.json, ai-monitor-debrief.png, ai-monitor-ui.log and ai-monitor-archive.log. Remaining work includes model/render concurrency and tactical quality, broad human acceptance and distribution verification.
