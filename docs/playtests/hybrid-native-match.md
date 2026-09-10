# Real-model native complete match

Build: 2026-09-09T20:38:03.640513+00:00. Exported macOS application, Apple M3 Pro, Metal, 3840 × 2160, local qwen2.5:7b.

Command: `tools/run_macos_audit.command --native-match-audit --audit-model=qwen2.5:7b` (set RA7_AUDIT_OUTPUT to select the output directory). The audit validates that the requested model is installed, retains ordinary _Process scheduling and local reactions, and requires real applied model decisions. No world resets or simulation acceleration. Saves remain protected.

Ashen Crossing / Bastion / Standard completed by player core destruction after 365.57 game seconds and 365.80 wall seconds. Debrief was visually checked; actual Play again resumed a fresh hybrid world and began another real request. The process exited 0.

| Observation | Result |
|---|---:|
| Completed model responses | 32 |
| Applied model orders | 148 |
| Request failures | 0 |
| Rejected orders | 16 |
| Response median / P95 / max | 10.85 / 15.9 / 16.2 s |
| Maximum logged request scheduling age | 103.5 s |
| Frame intervals | 21,772 |
| Frame median / P95 / max | 16.67 / 24.99 / 82.20 ms |
| Peak simultaneous mobile units | 52 |
| Active-audio frames | 6,733 |
| Highest 30-second managed-memory sample | 12.1 MiB |

Rejected orders: {'Order revision changed': 10, 'Unit unavailable': 4, 'Action violates unit or target rules': 2}. Reject counts are expected safeguards, not proof that every model decision was tactically good. Request scheduling age measures time since request/start tracking, not time continuously idle: local rules may have acted meanwhile. Memory sampling is not peak process footprint or proof of no leak.

The earlier rules-only native case recorded frame P95 17.31 ms; this hybrid case recorded 24.99 ms. Another pre-existing game instance was not closed. These are single runs with different battle outcomes/workloads, not an isolated causal A/B benchmark. They do demonstrate a material frame-time and tactical-refresh concern in the current hybrid experience. Do not claim stable 60 FPS or fast per-unit model reactions from this pass.

The completed lifecycle is now observed with real inference, but model latency/quality and native concurrent performance remain release work. Existing smaller-model air-role/cohort failures in SWARM_BASELINE.md and LIVE_AI_FINDINGS.md remain relevant; do not promote a smaller model solely for throughput. Next investigate avoidable review work and prompt/scheduling cost while preserving per-unit rules, player priority and validated model behavior.

Independent archive verification also passed 619 self-tests, UI/recovery, tutorials/naval training, checksum and signature. Raw transcript, summary JSON, debrief image and archive log are adjacent.
