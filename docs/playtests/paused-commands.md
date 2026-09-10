# Paused command consistency

Keyboard unit commands already stopped while paused, but sidebar Hold, Auto, AI level and retreat policy callbacks could still change units. They now share the pause/menu suspension guard, appear disabled during suspension, and re-enable after resume. Building repair/cancel/salvage buttons now also show the unavailable state consistently.

The pause UI audit selects a real friendly unit, verifies all four unit controls are disabled, explicitly emits their signals to exercise callback guards, and checks action/revision/AI level/retreat policy remain unchanged. It then resumes through Escape and verifies controls re-enable. Existing live command and mixed-selection UI checks also pass.

Source build: zero warnings/errors. Headless lifecycle evidence: paused-commands-ui.log.

Final archive: 609 self-tests, UI lifecycle, six guided tutorial cases, naval training and archive integrity/signature checks passed. See paused-commands-archive.log and paused-commands-packaged-ui.log.
