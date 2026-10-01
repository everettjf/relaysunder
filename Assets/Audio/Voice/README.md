# Voice overrides

The game synthesizes every unit acknowledgement and announcer line at startup (`Scripts/Presentation/Audio/VoiceSynthesis.cs`):
unintelligible radio chatter with one voice per unit family, and a chime plus phrase for each announcer event. No speech
assets ship with the project, because system text-to-speech output is licensed for personal use only.

To replace a synthesized line with a recording, place a file here named after its cue, as `.ogg`, `.wav` or `.mp3`.
The file is used instead of the synthesized sound on the next launch; nothing else needs to change.

- Unit acknowledgements: `ack_<family>_<action>_<variant>` with family `infantry`, `rocket`, `armor`, `siege`, `utility`,
  `air`, `naval` or `prism`; action `select`, `move`, `attack`, `order` or `reject`; variant `0`, `1` or `2`.
  Example: `ack_armor_move_1.ogg`.
- Announcer: `eva_<event>` with event `unit_lost`, `structure_lost`, `construction_complete`, `structure_ready`,
  `unit_ready`, `promoted`, `base_attack`, `insufficient_funds` or `structure_sold`. Example: `eva_unit_lost.wav`.

Record the source and licence of every file added here in `THIRD_PARTY.md` or a `PROVENANCE.md` beside it.
`--control-feel-capture` writes the current synthesized set to `<capture dir>/voices/` for comparison.
