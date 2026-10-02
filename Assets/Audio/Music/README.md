# Soundtrack

Eight tracks ship here: four originals — Iron March, Grid Runner, Cold Front and Signal Lost — composed and synthesized
by `tools/compose_soundtrack.py`, and four CC0 tracks from OpenGameArt (see `PROVENANCE.md`). They play by default (**Settings → Music**, *auto*). The game also
has its in-engine adaptive score (`Scripts/Presentation/Shared/MusicSynthesis.cs`, three themes: Signal Front, Iron
Tide, Red Mesa) with a calm layer and a combat layer that fades in while fighting is visible; choose it in the same
setting.

To add more tracks, place `.ogg`, `.mp3` or `.wav` files here. Godot imports them on the next editor/import run, and the
game lists them in **Settings → Music: soundtrack (n tracks)**, playing them in file-name order with **Next track** to
skip. File names become the displayed titles (a leading number orders the list and is not shown; `-` and `_` read as spaces). `tracks.json` trims each file at playback to
a common level (about -14 dB RMS); add an entry for a new file. The game also ducks music under important cues.

Every file added here needs its source and licence in a `PROVENANCE.md` beside it (or `THIRD_PARTY.md`);
`python3 tools/voice_script.py --check` fails while audio files sit here without one.
