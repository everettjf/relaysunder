# Responsive pause and input lifecycle

The pause mask previously used a fixed 978 × 655 rectangle and a fixed text position. It now follows BattleRight/BattleBottom, leaving the resource HUD and context panels visible, and centers a compact pause card with keyboard guidance. Native 3840 × 2160 capture verified logical bounds (0, 88) to (1122, 676).

Pause and focus-loss clear selection and middle-button camera drags. During pause, Space/Escape resume before pending support/attack modes consume the key. Pending attack mode remains available after resuming.

The UI audit exercises actual key/motion handlers, a process tick while paused, drag cleanup, time/offset invariance, and one-key resume with an attack order pending. Archive verification requires PAUSE_INTERACTION_OK.

Final exported application: 609 self-tests and independent UI, six tutorial cases, naval training and archive/signature checks passed. Detailed packaged UI evidence is pause-packaged-ui.log.
