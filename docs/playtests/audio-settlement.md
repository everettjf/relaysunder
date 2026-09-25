# Match audio settlement — 2026-09-09

UpdateAudio previously continued through notice, shot, shell and destruction processing after issuing the result sound. Existing battle voices also continued alongside that cue. A new world could inherit previous result playback.

On first finished-frame processing, the six voices now stop before the result cue, and finished worlds return without processing new battle sounds. Later frames do not replay the result. Switching simulation instances also stops previous voices before resetting event bookkeeping.

Actual-player assertions cover simultaneous combat/warning voices, changed production notice at victory, exactly one playing result voice, no replay after stopping it, and clearing previous result playback on a new simulation. Existing voice-priority, mute, UI and match lifecycle checks also pass. Fixtures do not replace subjective audio review or complete human-played matches.

Final exported native macOS audio/UI checks passed. Independent archive verification requires AUDIO_SETTLEMENT_OK and passed 614 self-tests, UI, six tutorials, naval training, checksum/CRC and signature validation.
