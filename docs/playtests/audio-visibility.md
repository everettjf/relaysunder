# Shell warning discovery

UpdateAudio previously inserted every active shell into the heard set before checking whether its landing site was visible. A shell launched under fog could therefore reveal an incoming ring after scouting but never trigger its warning sound. The visibility condition now runs before the deduplication insert, matching the visual warning's landing-site visibility rule.

Build passed with zero warnings/errors. The headless UI audit completed with exit 0 (`audio-visibility-ui.log`). `AUDIO_VISIBILITY_OK` verifies that a hidden missile is not consumed, making its landing cell visible records the warning, subsequent updates retain one record, and resolution removes the record. The fixture mutes actual playback and restores previous audio bookkeeping; this proves event scheduling, not speaker output or perception. Existing UI regressions also pass. No change to missile trajectories, warning rings, damage or fog rules. Archives predate this fix.
