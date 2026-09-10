# Actual-input Frontier skirmish — 2026-09-10

Package 1990cc7, built 2026-09-10T10:12:27.394823+00:00. Launched the real macOS app through CUA; Frontier Expanse / Bastion / Standard / Rules only / Tactical. Actions used actual mouse/keyboard, not a simulation policy. No save/settings changes were made; existing Continue / 01:56 remained untouched.

Observed sequence: deployed, paused/resumed, placed power and refinery at the default 0.4 zoom; placed barracks and zoomed in four steps; recruited rifles/rockets; a factory placement outside home range was rejected with relay guidance, then a legal placement succeeded. Tab and a relay right-click sent five troops to capture; the relay became allied. Added power, queued two tanks/repair rover/artillery, set a factory rally, built a forward turret and refinery. Both home and forward sectors were attacked.

At 03:43 the enemy destroyed the player core. Debrief showed 7 units built, $2400 earned, 0 model orders. Actual Play again reset to a fresh $1200 / 3-unit world; pause worked. This is one completed actual-input defeat, not human balance acceptance. CUA action/observation calls took around 10–17 wall seconds each, there were unnecessary pauses/mis-clicks, the factory was late, and the army left home before defenses existed. Do not nerf opponents from this case alone.

The small default tile view is functional but building detail is tiny; four + presses gave a more useful base-management view. Range rejection and production feedback explained the observed placement states. Core/expansion collapsed quickly after enemies arrived; targeted defensive replays remain necessary.

A separate material defect was found after rematch: Cmd+Q exited directly instead of using the game's confirmation. Source had SceneTree AutoAcceptQuit enabled and no window CloseRequested handler. This was repaired and verified through separate native menu/Cmd+Q actions, warning, cancellation and confirmed process exit; see `system-quit.md`. CUA state observation can relaunch a closed app, so process exit is confirmed independently rather than mistaking a new menu for a surviving game.

Screenshots/actions are retained in the conversation. Runtime log observed MATCH_END winner=1 time=223.25206 decisions=0, followed by a fresh MATCH_START. This report does not claim complete audio listening, all hardware or overall release readiness.
