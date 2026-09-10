# Catalog production meters

Build cards show progress of the nearest-to-completion friendly construction of that type. Recruit cards show the active job for the producer selected by the existing recruitment policy (selected eligible producer, otherwise least queued). This is a per-producer view, not aggregate army production. Meters disappear when no applicable work remains. Paused/blackout/exit-blocked recruitment is amber; active work is blue. Existing queue text retains adjusted ETA, low-power explanation and exit-blockage guidance.

The meter is a three-logical-pixel code-drawn Control; built-in ProgressBar was rejected after native screenshots revealed its minimum height overflowing the card. It draws from actual work remaining without integer quantization.

UI audit checks actual paid queue progress at low power, frozen progress during blackout and removal after completion. Native 3840 × 2160 screenshot verifies a 60% recruit meter fits within its card. See production-bars-ui.log, production-bars-native.log and production-progress.png.

Final independently extracted archive passed 609 self-tests, UI lifecycle, six tutorial cases, naval training, checksum/CRC and signature verification. See production-bars-archive.log and production-bars-packaged-ui.log.
