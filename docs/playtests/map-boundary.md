# Battlefield extent and unexplored terrain — 2026-09-09

Unexplored tiles formerly used the same ink color as the off-map background, obscuring the battlefield extent and resembling unused display space. They now use opaque slate #19212d. A subtle one-pixel #354151 outline marks the fixed map rectangle. Existing explored-but-not-visible dimming is retained. Terrain and enemy visibility logic are unchanged; the outline uses public map dimensions only.

Native 3840 × 2160 sidebar captures passed camera anchoring, placement selection/cancellation, production and context checks. The new battlefield silhouette was visually inspected. The field manual explains unexplored, dim explored and visible areas. This is a presentation change, not a fog-rule redesign or full human onboarding acceptance.

Final exported 4K sidebar rendering and independent archive checks passed, including 614 self-tests, UI, six tutorials, naval training and integrity/signature checks.
