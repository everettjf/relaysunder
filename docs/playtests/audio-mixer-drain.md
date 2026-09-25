# Audio mixer retirement — 2026-09-10

The 0.4-zoom exported package passed functional music controls but failed clean shutdown: headless music exit reported 6 leaked ObjectDB objects. A verbose reproduction reported two AudioStreamWAV / AudioStreamPlaybackWAV pairs. The prior fixed 150 ms wait did not reliably cover mixer retirement and main-thread cleanup.

QuitWithAudio now prevents new input/cues, stops and detaches streams, and keeps the scene tree running while stream reference counts exceed the sole managed owner's reference. It has a two-second real-time bound and reports an error if references remain, rather than silently treating timeout as success. Streams are disposed only after this drain, then the application quits. The fallback tree-exit cleanup remains idempotent.

Source verbose music shutdown passed without leaked instances. The rebuilt archive passed its actual music checks and three immediate confirmed-quit runs, with zero retained objects. The archive verifier now permanently exercises this immediate startup/exit path; a settled UI test alone did not cover it. Native geometry/full archive verification continues separately.

Local evidence: `.build-cache/music-shutdown-verbose.log` (reproduction), `.build-cache/audio-drain-music.log` (source fix), `.build-cache/archive-music-test.log`, `.build-cache/archive-quit-{0,1,2}.log`, `.build-cache/drain-rotation-archive.log`.

Implementation reference: Godot [audio server](https://github.com/godotengine/godot/blob/master/servers/audio/audio_server.cpp) and [player internals](https://github.com/godotengine/godot/blob/master/scene/audio/audio_stream_player_internal.cpp) describe queued playback deletion and main-thread cleanup. These upstream sources informed the diagnosis; the bundled 4.7.2 runtime was verified by execution.
