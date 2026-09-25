# Hybrid tactical investigation handoff

The source-only Tidal / Veil / Standard fortified audit used real qwen2.5:7b. It was deliberately interrupted for the user-requested development pause; it is not a complete match or a passing acceptance result. The earlier completed 900-second timeout remains the release evidence in current-hybrid-stall.md.

At 360 simulated seconds, multiple healthy computer infantry and tanks remained near their own base with `hold` / `Ollama` orders. GroundStandingOrders currently excludes those orders from squad formation. Visible enemies in the snapshot were distant; global visibility is not equivalent to weapon engagement. This is an observed contributor to investigate, not proof of the sole cause.

Next: add bounded computer-model standby recovery through the existing squad planner. Preserve explicit player locks, fresh model decisions, useful firing positions, retreats and active tactical missions. Consider LastDecisionAt and actual weapon range/line of sight. Add ownership, timing, engagement, save/load and actual movement checks, then repeat complete real-model matches. Healthy model retreat orders also warrant review. No gameplay recovery change has been made.

Source-only per-order/tactical logging compiled successfully; the exported package predates that instrumentation. Raw trace: hybrid-tactical-trace.log. No user saves/settings were modified.

Captured tactical snapshot times: 360, 480, 600 simulated seconds.

Final handoff verification: source build succeeded and the full source suite reported `TESTS_OK 777`; see final-handoff-build.log and final-handoff-self.log.
