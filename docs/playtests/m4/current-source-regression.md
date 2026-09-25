# Source regression after drawing and model guidance changes

Source `f6cfa26`, using the compiled assembly from the same source. The full headless rule suite completed `TESTS_OK 1298`; the following headless UI audit completed `UI_LAYOUT_OK`, including model selection, disabled states and player-priority checks. Both executed sequentially and exited 0. These results cover source behavior, not native visual fit or a rebuilt archive.

The sprite asset verifier passed all eight building PNG dimension/transparency checks. This is a file-quality check, not complete visual or provenance acceptance.

The strict developer-flag index initially failed because recent audit flags were absent. The index was regenerated from source and rechecked: `FLAG_INDEX_OK 192 flags documented`. The index change only records existing capabilities; no game behavior changed.

Evidence: `current-rules-f6cfa26.log`, `current-ui-f6cfa26.log`. Remaining work includes roster-wide visual quality, map/balance acceptance, broader dense/model performance and an exact-candidate standalone export. Historical package checks are not counted as passing this source revision.
