# World command confirmation — September 9, 2026

Successful battlefield right-click commands now show a one-second expanding target pulse: blue for movement and red for hostile targeting or attack-move. The position is captured when the command is issued; it does not follow hidden enemy movement. Empty selections and rejected mining requests do not generate a success confirmation. Starting a new match clears the transient marker. The effect uses simulation time and therefore remains paused with the battle.

The mining branch previously incremented its successful command count even when AssignMining returned false. It now increments only for an accepted assignment, so clicking confirmed-depleted ore cannot trigger a false success marker.

Actual input-handler tests in the exported native 4K app verified move destination/action, attack target/color state, no confirmation from an empty selection, expiry, and no confirmation from rejected depleted-ore mining. The attack capture was visually inspected. The independent archive passed 646 checks, UI lifecycle, six tutorial cases, naval training and checksum/CRC/signature verification. See command-feedback-native.log, command-feedback-archive.log and the three captures.

Compilation succeeded. One source build reported NU1900 because the NuGet vulnerability feed was unavailable; compilation and runtime checks do not constitute a dependency vulnerability audit. This change does not measure full-match frame-rate performance.
