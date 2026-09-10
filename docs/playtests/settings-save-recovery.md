# Settings save recovery

Audio volume, mute and pause-on-focus-loss were already persisted. Fullscreen remains the launch default by design. This change addresses failed persistence: the settings modal now stays open and retains the match's pause state, displays an inline error and allows Save and close to retry. Close unsaved keeps the active session preferences without writing the settings file, then restores the previous pause state.

Build passed with zero warnings/errors. The full headless UI audit passed with exit 0 (`settings-save-recovery-ui.log`). An isolated temporary directory fixture first attempts to save beneath a missing directory, verifies the error/modal/pause state, creates the directory, retries, loads the resulting configuration and verifies volume, mute and focus-pause values. It also checks that successful retry closes the modal and resumes the originally running match. Temporary files are removed. The player's `user://settings.cfg` and quicksave are never used by this fixture.

Existing settings control bounds and modal tests passed with the revised button row. Native screenshot review and a native Close unsaved gesture were not performed for this change. Exports predate this update; it does not close the overall release gate.
