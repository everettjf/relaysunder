# Audio burst and music control review

Repeated artillery warnings, ship fire, rockets, repair/photon effects and explosions now have short per-cue spacing, complementing the existing rifle/cannon/drone limits. The first accepted playback starts the interval; a discarded low-priority attempt does not consume it. Production notices, general warnings and result priority remain unchanged.

The current UI audit fills audio channels and checks that notices/warnings survive ordinary combat and the result cue supersedes warnings. Added cases issue twenty simultaneous incoming, missile, naval and explosion cues and verify one active voice per cue. Existing mute, result isolation, once-only result playback and new-world reset checks pass. Audit cooldown state is restored afterwards.

Music control audit passes independent volume, master mute, warning ducking, combat layer entry, pause fade and loop sample boundary checks. Both stereo layers have peak 21,298 (16-bit), below the audit clipping threshold. These checks validate stream content and controls; they do not establish subjective sound quality or a worst-case summed hardware output peak.

Evidence: `audio-burst.log`, `music-controls.log`. Audio exported for local listening is under `/private/tmp/ra7-music-current/`; it is not a shipped game asset or a completed user listening test. Full native battle/performance and final package checks remain outstanding.
