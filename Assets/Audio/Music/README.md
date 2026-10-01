# Soundtrack

The game plays its own synthesized score (`Scripts/Presentation/Shared/MusicSynthesis.cs`, three themes: Signal Front,
Iron Tide, Red Mesa) with a calm layer and a combat layer that fades in while fighting is visible. No recorded music
ships with the project.

To add a soundtrack, place `.ogg`, `.mp3` or `.wav` files here. Godot imports them on the next editor/import run, and the
game lists them in **Settings → Music: soundtrack (n tracks)**, playing them in file-name order with **Next track** to
skip. File names become the displayed titles (`-` and `_` read as spaces). Loudness should sit around -16 LUFS so the
music stays under announcements; the game also ducks it under important cues.

Every file added here needs its source and licence in a `PROVENANCE.md` beside it (or `THIRD_PARTY.md`);
`python3 tools/voice_script.py --check` fails while audio files sit here without one.
