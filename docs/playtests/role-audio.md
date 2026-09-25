# Role-specific combat audio — 2026-09-09

Added deterministic synthesized photon, repair and airborne-shot streams. Photon uses a short harmonic electronic tone, repair a softer two-tone signal, and airborne shots a shorter noise-rich impulse. Ordinary fire, impacts, production notices and warnings retain their existing cues. Cooperative photon links do not duplicate the actual beam's firing cue. Combat/service cues remain priority 0 and cannot replace higher-priority notices, warnings or results.

ShotCue maps existing event flags without adding simulation/save fields. Five rule checks cover mapping, cooperative-link suppression and distinct PCM. The actual-player UI audio audit verifies all three streams start; existing pressure, mute and settlement coverage remains active. These automated checks establish routing/playback, not subjective mastering or a final sound library. No third-party audio assets were introduced.

Final native exported UI/audio run passed ROLE_AUDIO_OK plus priority and settlement checks. Independent archive validation passed 619 self-tests, UI, six full tutorials, naval training and integrity/signature checks.
