# Soundtrack provenance

## Original tracks (01–04)

These four tracks are original compositions, synthesized from code by `tools/compose_soundtrack.py` (run in Blender's
Python for numpy, encoded to OGG Vorbis at 128 kbps through Blender's bundled audaspace). No samples, loops, recordings,
presets or borrowed melodies are used: every drum, voice and effect is generated from sines, harmonic series and
filtered noise, and the progressions and motifs are written in the script. They are part of the project and covered by
its licence.

| File | Title | Length | Style |
|---|---|---|---|
| `01-iron-march.ogg` | Iron March | 2:32 | D minor, 116 BPM: industrial march, snare ruffs, galloping bass, brass stabs, heroic lead, choir breakdown |
| `02-grid-runner.ogg` | Grid Runner | 2:36 | E minor, 138 BPM: four-on-the-floor industrial techno, arpeggios, rolling bass, pumped synth hook |
| `03-cold-front.ogg` | Cold Front | 2:36 | A minor, 88 BPM: tense pads and choir, heartbeat kick and war toms, bell motif |
| `04-signal-lost.ogg` | Signal Lost | 2:30 | C minor, 124 BPM: breakbeat drums, reese bass, square lead, bell answer |

Reproduce with `/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/compose_soundtrack.py`.

## CC0 tracks from OpenGameArt (05–08)

Downloaded unmodified on 2026-10-01 from OpenGameArt.org, each released by its author under **CC0 1.0** (public domain
dedication; no attribution required — credited here and in the game's notices anyway). Only the file name was changed
to set the playing order.

| File | Title | Author | Source page | Length | SHA-256 |
|---|---|---|---|---|---|
| `05-experiment-g.ogg` | Experiment G (T & T Free Cyberpunk Pack) | tricksntraps | https://opengameart.org/content/t-t-free-cyberpunk-pack | 1:53 | `6fd65c94679d6bcfe0fefc7d987a250888038108a35e33e6720651e12a310a21` |
| `06-space-collisions.ogg` | Space Collisions (T & T Free Cyberpunk Pack) | tricksntraps | https://opengameart.org/content/t-t-free-cyberpunk-pack | 2:16 | `c7da8afa181bee1cb7e9b3ac41a092b6d205946596c6972af8c5e347aaf4fa93` |
| `07-friendly-talk-on-a-robotic-battlefield.ogg` | Friendly Talk On a Robotic Battlefield (Looped) | illin | https://opengameart.org/content/friendly-talk-on-a-robotic-battlefield-looped | 0:49 | `5f8d3a77b0787c64a00420f2ab6fe6b63631b0ed4ad86bd75666cdec7e912f77` |
| `08-technological-messup.ogg` | Technological Messup | Centurion_of_war | https://opengameart.org/content/technological-messup | 1:47 | `d782c36a82cfdb02772001fb5830a8d4e0e82392dd157fe4410d07d11f01e45e` |

Their levels differ (about -7 to -17 dB RMS), so `tracks.json` trims each file at playback to about -14 dB RMS; the
files themselves are untouched.
