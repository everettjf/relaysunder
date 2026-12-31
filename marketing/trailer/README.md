# RelaySunder preview trailers

The 45-second, 1920 × 1080 edit is assembled by `python3 tools/build_preview_trailer.py` into
`dist/RelaySunder-0.1.0-trailer.mp4`. The source code records the exact shot order, captions,
music transitions and sound cues.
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

The README also links two shorter cuts from the 0.1.0 trailer. Generate them with the same
`ffmpeg` installation, then attach the three MP4 files to the GitHub `v0.1.0` Release:

```sh
ffmpeg -hide_banner -loglevel error -y -ss 2 -i dist/RelaySunder-0.1.0-trailer.mp4 -t 15 -map 0:v:0 -map 0:a:0 -c:v libx264 -preset medium -crf 21 -pix_fmt yuv420p -af 'afade=t=in:st=0:d=0.4,afade=t=out:st=14.5:d=0.5' -c:a aac -b:a 160k -movflags +faststart dist/RelaySunder-0.1.0-gameplay.mp4
ffmpeg -hide_banner -loglevel error -y -ss 17 -i dist/RelaySunder-0.1.0-trailer.mp4 -t 18 -map 0:v:0 -map 0:a:0 -c:v libx264 -preset medium -crf 21 -pix_fmt yuv420p -af 'afade=t=in:st=0:d=0.4,afade=t=out:st=17.5:d=0.5' -c:a aac -b:a 160k -movflags +faststart dist/RelaySunder-0.1.0-superweapons.mp4
```

Both shorter cuts retain the original trailer soundtrack and game footage. `dist/` is ignored
by Git; the README points to the Release downloads rather than checking the videos into source.
`superweapon-native.jpg` is a copy of frame 160 from the native warhead capture, used as the
README's video thumbnail.
