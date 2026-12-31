# RelaySunder preview trailer

The 45-second, 1920 × 1080 video is assembled by `python3 tools/build_preview_trailer.py` into
`dist/RelaySunder-0.21.0-trailer.mp4`. The source code records the exact shot order and captions.
The edit needs `ffmpeg`, `ffprobe` and Pillow.

Capture the current build in a native Godot window before editing:

```sh
mkdir -p .build-cache/relaysunder-trailer/nuke .build-cache/relaysunder-trailer/super
./run -- --nuke-capture --trailer-frames --capture-dir=.build-cache/relaysunder-trailer/nuke
./run -- --superweapon-audit --capture-dir=.build-cache/relaysunder-trailer/super
python3 tools/build_preview_trailer.py
```

The four-power telegraph and impact shots and the warhead animation come from those native
captures. The other shots use the project's menu illustration, authored map previews and
`docs/playtests/colorful-overhaul/dense-combat.mp4`. The music is project-authored
`Assets/Audio/Music/02-grid-runner.ogg`; its source is `tools/compose_soundtrack.py`.
The generated MP4 and intermediate native captures are ignored build outputs, not source assets.
