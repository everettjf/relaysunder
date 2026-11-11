# Sound effect overrides

Every interface and combat sound is synthesized at startup (`SoundSynthesis` in
`Scripts/Presentation/Audio/AudioFeedback.cs`). No recorded effects ship with the project yet. This folder is where
they go: a file named after a cue, as `.ogg`, `.wav` or `.mp3`, replaces the synthesized sound on the next launch.
Cues without a file keep the synthesis, so a partial set works.

| Group | Cue names |
| --- | --- |
| Interface | `click`, `ready`, `warning`, `power_low`, `repair`, `victory`, `defeat` |
| Weapons | `shot`, `rifle`, `cannon`, `rocket`, `drone_gun`, `airshot`, `aa`, `pd`, `naval`, `missile`, `arty`, `photon` |
| Impacts | `impact`, `impact_metal`, `impact_earth`, `impact_energy`, `impact_water`, `ricochet`, `air_burst`, `incoming` |
| Destruction | `explosion`, `explosion_big`, `building_collapse` |

Weapon, impact and destruction cues play one of four variants in rotation. The first uses the cue name
(`cannon.ogg`), the others add `_v1`, `_v2` and `_v3` (`cannon_v1.ogg`). Supplying only the first leaves the other
three synthesized, which sounds uneven: record all four or none.

Guidance for recordings: mono, 22.05 kHz or higher, peak below -1 dBFS, no leading silence, and no longer than the
synthesized cue (most are under a second; `explosion_big` and `building_collapse` about two). The mixer plays up to
ten voices and ducks ordinary impacts under alerts, so effects do not need their own compression.

Unit acknowledgements and announcer lines have their own folder and script: `../Voice/README.md`.

Record the source and licence of every file added here in a `PROVENANCE.md` beside it or in `THIRD_PARTY.md`. Files
without a recorded licence must not ship. `--synthesized-audio` on the command line ignores this folder (the audio
audits use it to keep asserting on the synthesized set).
