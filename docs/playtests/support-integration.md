# Opt-in support cohort integration

`--support-cohorts` enables a source-only integration experiment. Adaptive scheduling preserves its oldest/most urgent leader, team boundaries, manual exclusions and size limits, then separates Medic from non-Medic requests. Only all-Medic adaptive requests use packed ground replies and the wounded/escort facts. Other units retain normal keyed replies. Default gameplay and the existing macOS archive remain unchanged.

Build passed with zero warnings/errors. All 628 checks passed, including support leader retention, older rover service and exclusion of manual rovers. Evidence: `support-integration-tests.log`.

A source-native full-match audit completed naturally with qwen2.5:7b, real-time _Process, quiet audio and the standard scripted player. It exited 0 after core destruction at 209.28 game seconds / 209.52 wall seconds, followed by successful actual debrief replay. The transcript and inspected debrief capture are `support-integration-native.log` and `support-integration-debrief.png`; structured metrics are in `support-integration-results.json`. The process is terminal; there is no pending audit to resume.

The model completed 24 responses including two obsolete cancellations: 22 successful responses, 74 applied unit decisions, zero request failures and four guarded rejections. Three Medic decisions were accepted (two holds and one repair), with response latencies of 4.2, 2.8 and 5.1 seconds. There were 71 repair pulses across both teams, including local rules. This is narrow support coverage and does not demonstrate consistently good target prioritization in a full match.

At native 3840 × 2160, 12,119 frames had median 16.69 ms, P95 27.43 ms and maximum 105.16 ms. Peak mobile count was 53 and the peak periodically sampled managed heap was 12.2 MiB. Successful model responses had median 5.05 seconds and maximum 20.4 seconds; maximum logged scheduling age was 87.5 seconds. Scheduling age measures time since a request, not continuous time waiting in a queue. Prior matches differ in duration, battle outcome and workload; this is not an isolated A/B comparison or evidence of a throughput improvement.

The experiment remains opt-in. This run demonstrates source-native lifecycle integration, not acceptable latency, stable 60 FPS, human play balance or release readiness. Default game behavior and the packaged archive have not been changed.

The audit now logs applied/rejected Medic decisions and counts visible-in-memory repair events across both teams. Repair pulses include local-rule work and must not be attributed solely to the model. In support mode the audit requires at least one accepted support decision and at least one repair pulse before it can pass.
