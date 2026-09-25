# Battlefield selection confirmation, Mac native sample

At 1280×800, `--camera-render-audit --selection-feedback-render` captures [double-click same-type selection](same-type-en.png), [group recall](group-en.png) and [Chinese Tab army selection](army-zh.png). The brief confirmation follows the selected units, reports the count, and is scoped to the current simulation so a save/load cannot display an old selection. It draws after the battlefield in screen space and never consumes input.

`SELECTION_FEEDBACK_RENDER_OK` passed in native Mac Godot 4.7.2. The headless Mac UI audit passed `CONTROL_GROUP_FOCUS_OK`, `RA2_CONTROLS_OK` and `UI_LAYOUT_OK`; its input assertions cover group save/recall, same-type double-click and Tab feedback. The Chinese locale audit passed with zero missing keys. Human mouse and trackpad playtesting of timing and readability remains open.
