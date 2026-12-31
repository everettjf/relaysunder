# RelaySunder preview trailers

The revised 45-second, 1920 × 1080 edit is assembled by `python3 tools/build_preview_trailer.py` into
`dist/RelaySunder-0.21.0-trailer-v2.mp4`. The source code records the exact shot order, captions,
music transitions and sound cues. The first preview cut remains an historical release asset.
The edit needs `ffmpeg`, `ffprobe` and Pillow.

Capture the current build in a native Godot window before editing:

```sh
mkdir -p .build-cache/relaysunder-trailer/nuke .build-cache/relaysunder-trailer/super
./run -- --nuke-capture --trailer-frames --capture-dir=.build-cache/relaysunder-trailer/nuke
./run -- --superweapon-audit --trailer-frames --capture-dir=.build-cache/relaysunder-trailer/super
python3 tools/build_preview_trailer.py
```

The four-power sequence and warhead animation come from those native captures. The other shots
use the project's menu illustration, authored map previews and
`docs/playtests/colorful-overhaul/dense-combat.mp4`. The new edit shortens static shots and mixes
the project's original `01-iron-march.ogg`, `02-grid-runner.ogg` and `03-cold-front.ogg`, plus
gameplay audio from the retained combat capture. These tracks were composed by
`tools/compose_soundtrack.py`; provenance is in `Assets/Audio/Music/PROVENANCE.md`.
The short low impact accents are synthesized by ffmpeg from brown noise and a 55 Hz tone in the
build script, following the game's own synthesized combat-sound approach.
The generated MP4 and intermediate native captures are ignored build outputs, not source assets.
