# Interrupted pointer state — 2026-09-09

Settings, field manual and quit/main-menu confirmation now cancel active selection and camera dragging when opened. Previously a release consumed by the modal could leave the old world drag alive on close. Focus-loss handling now clears both states before checking the auto-pause preference: disabling auto-pause preserves ongoing gameplay, not stale pointer capture.

UI fixtures start both drag states before opening each modal and require both to clear. Focus regression disables auto-pause, invokes the loss handler and verifies gameplay stays unpaused while drags clear, then restores the preference. Existing modal input blocking, pause/resume, camera and game lifecycle checks pass. This does not claim physical trackpad/full human-match acceptance. Player settings are not saved by these fixtures.

Final exported native UI run passed. Independent archive verification requires MODAL_DRAG_OK and passed 614 self-tests, UI, six full tutorials, naval training and integrity/signature checks.
