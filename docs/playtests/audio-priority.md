# Audio voice priority — 2026-09-09

Previously all six audio voices were first-free only. Combat could occupy every voice and suppress incoming missile warnings, production cues and even results.

The pool remains bounded to six players. Cue priorities are combat/healing 0, interface/production 1, warnings 2, results 3. When full, a cue can replace the lowest-priority voice strictly below its own priority; otherwise it is dropped. Equal-priority cues do not restart one another. Healing retains its existing sound but uses combat priority so frequent repairs do not crowd important notices. Muting and volume checks run before allocation.

The UI audit fills actual AudioStreamPlayer channels with shots, verifies warning/production preemption, verifies repeated impacts cannot replace those cues, saturates warnings and verifies a result can play, then checks mute. It stops fixture playback and restores session mute/volume without saving preferences. This verifies scheduling, not subjective sound quality or final audio mastering.

Final exported app passed the same audio scheduling assertions with the native macOS audio backend and existing UI suite. Independent archive verification now requires AUDIO_PRIORITY_OK and passed 614 self-tests, UI, six tutorials, naval training, integrity and signature checks.
