# Main-menu save preview

The menu reads and validates the primary quicksave or its supported backup on startup and return to menu. It displays Continue with saved match duration, Recover backup when recovery is available, No saved skirmish when absent, or Save unavailable when unreadable. Tooltip includes map, difficulty, credits and rules/hybrid mode. The menu entry is disabled without a readable save; F9 remains available to retry/report an error. Loading keeps the existing paused-resume behavior.

Temporary-file UI audit covers absent save, valid map/time summary, damaged primary with validated previous backup, and both files invalid. It verifies the primary is not rewritten during preview. User save/settings files are never written by this audit.

Native full-screen menu was visually inspected at 3840 × 2160. Independent archive passed 609 self-tests, save-entry/UI assertions, six tutorial cases, naval training and integrity/signature checks.
