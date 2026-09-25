# Control group camera recall — 2026-09-09

Ctrl/Cmd + 1–3 stores the current living friendly selection. Single recall selects surviving friendly members; a second recall of the same group within 400 ms centers the camera on their mean world position while preserving zoom. Storage and new simulation instances reset double-tap tracking. Undefined and empty surviving groups produce explanatory feedback. Camera focusing cancels active pan/selection drags but issues no unit orders.

Existing actual Cmd-key storage/recall input passes. Deterministic timestamp checks distinguish slow recalls from double-taps and verify exact camera anchoring with unchanged zoom; timing state is explicitly reset before injected timestamps. The field manual explains the shortcut. Existing UI/camera/minimap, selection, production and lifecycle checks pass. Physical keyboard feel and human full-match acceptance remain open.

Final exported native UI/input checks passed. Independent archive verifier now requires CONTROL_GROUP_FOCUS_OK; it passed 614 self-tests, UI, six economic tutorials, naval training and integrity/signature checks.
