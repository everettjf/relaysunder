# Supply Run at Elm Crossing

The 0.17 native editor exported this original escort on the [Yuri’s Revenge compatibility river fixture](../../ra2-import/README.md).
The cargo starts at `(28, 45)` and must reach the delivery circle centered on `(46, 45)`.
Entering the bridge checkpoint centered on `(38, 45)` spawns two friendly infantry at `(46, 41)`.
A separate timer gives a radio instruction after 30 seconds.

Copy the [mission JSON](custom-c624e7123d2a.json) and its [paired map](c624e7123d2a4100998a0b1a7aa803a3.orbmap)
to Orbiraze's `user://missions/` directory to play it from **Campaign → Your missions**. Open the paired
`.orbmap` in the map editor and choose **Load exported mission** to inspect its settings.

The [replay](elm-crossing.replay.json) contains two movement commands and 34 world hashes over 990 ticks.
The native acceptance run saved at the bridge checkpoint, loaded, waited until the separate timer fired, and
completed the delivery. The same two reinforcements remained after loading.

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . -- --replay-verify=tests/fixtures/campaign-editor/elm-crossing/elm-crossing.replay.json
```
