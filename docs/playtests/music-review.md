# Original adaptive score — 2026-09-10

> Historical evidence only. Current score implementation and measurements are recorded in [the battlefield quality evidence](battlefield-quality/README.md); this page does not describe the current PCM or voice count.

Two original C#-synthesized stereo loops (42 2/3 seconds at 90 BPM) provide an ambient harmonic bed and a separate bass/percussion rhythm. Samples are generated at audio setup, not during combat updates. The loops use independent players, leaving all six sound-effect voices available.

Music volume persists separately from effects in settings.cfg. Global mute affects both. Visible fighting raises the rhythm over several seconds; pause and match completion fade it. High-priority warnings/results reduce music gain by 70 percent. The score uses no external recordings or franchise themes.

Native music-audit passed actual stream playback, ambient-only menu state, global mute, zero music volume, warning ducking, visible-combat entry, pause fade, stereo loop configuration, nonempty PCM and headroom. Ambient peak 7991 / RMS 1952.3; combat peak 7812 / RMS 828.4, with signed 16-bit scale. These checks do not constitute subjective music mastering. Review WAVs are local under /private/tmp/ra7-music-review; full source is retained in Scripts/MusicSynthesis.cs.

The native settings capture was inspected for readable labels and unclipped controls. A later audit adjustment refreshes menu HUD visibility before its paused screenshot; ordinary frame updates already refresh that visibility.

Audio shutdown now stops streams and waits 150 ms for the mixer to retire playbacks before exiting. A verbose UI lifecycle audit and native music audit both exited without the previously observed AudioStreamWAV/AudioStreamPlaybackWAV residue. Both retained logs include the successful completion markers; this is bounded exit coverage, not a claim about every external termination path.
