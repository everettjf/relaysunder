# Large-selection readability — September 9, 2026

Selecting more than eight troops now uses translucent corner brackets instead of full rings, reducing overlapping strokes over aircraft bodies. Healthy troops in a large selection omit health bars. Damaged visible units retain health bars regardless of selection, while smaller selections and selected buildings retain full health display. Selection identity, unit commands and simulation are unchanged.

A native 4K fixture moves 64 mixed aircraft into formation, verifies no healthy-group health overlays remain, damages six members and verifies all six bars, then selects one healthy aircraft and verifies its health detail returns. The wounded-group capture was visually inspected: silhouettes remain visible and damaged bars are retained. Source compilation passed without warnings/errors. See large-selection-source.log. This is a readability fixture, not a full-match frame-rate or accessibility certification.

The exported app passed the same native 4K checks. Independent archive extraction passed 646 checks, UI lifecycle, all six tutorial cases, naval training and checksum/CRC/signature validation. See large-selection-native.log and large-selection-archive.log.
