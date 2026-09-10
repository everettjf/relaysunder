# Command feedback across save loading — September 9, 2026

The command pulse uses simulation time. Loading an older save without resetting its expiry could display the previous world's pulse until the restored clock caught up, potentially for minutes. ApplyLoadedGame now clears the transient expiry after successful restoration. Failed loading still preserves the current world.

The UI lifecycle audit sets a pulse expiry 300 seconds beyond the saved time, restores the saved game through ApplyLoadedGame and asserts the old marker is no longer active. The independently extracted macOS app printed LOAD_COMMAND_FEEDBACK_OK and then passed its existing loaded-mode/view/control synchronization and resume checks. The full archive passed 646 simulation checks, UI lifecycle, six tutorials, naval training, checksum/CRC and signature verification. See load-feedback-ui.log and load-feedback-archive.log. No save schema or persisted data changes were needed.
