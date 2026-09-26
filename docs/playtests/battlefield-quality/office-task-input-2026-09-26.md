# Office task feedback and native drag evidence

Source follow-up after [v8 input review](native-office-input-2026-09-26.md).
The v8 ZIP and app remain unchanged; this is a newer source change.

The unit panel previously showed the movement action `hold` while a separate
office attack was still active. `IBattleQueries.UnitTask` now reads the owned,
living unit's office intent, falling back to its ordinary action. The sidebar and
detail text use this value with the existing English/Chinese translations.
No order, targeting, simulation timing or persisted rule changed. The query does
not inspect or reveal enemy office condition.

Actual native testing used a temporary clone of v8 resources with the current
Debug `RA7.dll` substituted for the Apple Silicon assembly. It is a local test
harness, not a new distributable; its Intel assembly was not updated or tested.
The screenshot shows [Attack office while firing](office-task-label-2026-09-26.png).
A subsequent native **H** command cancels the task and returns the panel to
[hold](office-task-cancel-2026-09-26.png).

## Drag diagnosis

The manual office fixture now records a bounded sample of real mouse events to a
process-specific temporary file. This diagnostic does not inject events, modify
selection or run during normal play. File output is necessary because the exported
macOS runtime suppresses ordinary print output.

CUA drag from window-image `(394,389)` to `(620,558)` delivered the following
viewport events, in order:

```text
Left pressed=True  position=(472.80002,390.00003) mask=0 dragging=False
Motion             position=(744,592.80005)       mask=0 dragging=True
Left pressed=False position=(744,592.80005)       mask=0 dragging=False
```

The motion lacks the held-left-button bit. `BattleCamera._Input` therefore clears
the active drag through its existing lost-button-state protection before the
release reaches selection handling. This explains this automation failure; the
protection has intentionally not been weakened. **Physical mouse box-selection
acceptance remains open.** These coordinates differ from the window image because
the game viewport uses its own content scale and excludes the title bar.

Full trace and source/assembly fingerprints: [evidence JSON](office-task-input-2026-09-26.json).

## Checks

- Debug build: zero errors, existing NU1900 warning.
- Full self-test: **5732 passed**, including valid-owner/missing-unit task queries,
  query world-hash stability, office-entry task and clearing the task on collapse.
- ExportRelease with diagnostics disabled: zero errors, ten existing warnings.
- Architecture text check and Roslyn Debug/Production checks passed (9 rule checks).
- Localization: 1139 keys, zero pending; font glyph coverage was unavailable in
  this Python environment and is not claimed.
- Documentation and whitespace checks passed.

Logs: `.build-cache/office-input-followup-{build,selftest,production,architecture}.log`.
The later trace-file adjustment was rebuilt and exercised in the native window;
the full self-test covered the unchanged gameplay/query patch before that
diagnostic-only adjustment. No package, signing or publication was performed.
