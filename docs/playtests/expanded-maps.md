# Expanded battlefields — September 10, 2026

The previous 24 × 20 maps placed command cores only 19 tiles apart and close to the outer boundary. All three new-skirmish maps now use 48 × 36 cells (3.6 times the grid area), 33-tile core separation, seven tiles of home-sector rear clearance, longer approach lanes and central expansion deposits within the relay's construction radius. Tidal Reach has a connected 48 × 10 northern sea lane. Unit movement speeds, weapon ranges, prices and starting money were not inflated to compensate for the distance.

Map dimensions, starts and relay coordinates belong to the map definition. Navigation, vision arrays, relay reveal bounds, scout sectors, formations, save validation and minimap conversion use the active map. The default simulation and actual Start Match path choose the enlarged layout. Existing isolated geometry regression fixtures explicitly retain compact maps; expanded integration checks and actual training flows exercise the new defaults.

## Presentation and controls

The opening camera frames the player's home sector at 1.6×. Home restores this view; minimap navigation scales to the map size and camera panning cannot move its center outside the world. Static terrain remains visible under a blue-gray fog tint while enemy entities stay hidden without allied vision. Fog row polygons share exact edges instead of overlapping and creating dark diagonal seams. The same textured ground continues beyond the operational boundary as scenery, so the camera no longer exposes the old empty tactical grid. Off-map scenery remains outside movement and build bounds.

Native 3840 × 2160 captures cover all three openings, ordinary paid-economy bases after 150 simulated seconds, and zoomed-out overviews. Direct minimap clicks verified every corner and Home/pan-bound behavior. Capture checks ignore unrelated desktop gameplay input and wait for settled rendered frames. macOS initially occluded a verification window; bringing that test window forward allowed the final run to complete. These are render/interaction checks, not sustained performance measurements.

Reviewed captures: `expanded-0-opening.png`, `expanded-1-base.png`, `expanded-2-base.png`, `expanded-2-overview.png`. See `expanded-map-native.log`.

## Save and training compatibility

New saves are version 3 with an explicit expanded-layout flag. Version 1/2 saves retain the original 24 × 20 geometry, shoreline, core positions, relay and exploration indexing; re-saving does not relocate them. The real user's quicksave/settings were not overwritten. New geometry requires a new match in the updated executable.

Guided economy training uses the enlarged battlefields and passes all six map/faction cases through real selection, camera navigation, paid placement/recruitment, mining, relay capture and graduation. The authored artillery and naval drills retain their compact arenas; graduation starts a full new skirmish. Naval training preserves the chosen faction.

## Validation and pacing limits

731 standalone checks pass, including 28 new map/save/connectivity/opponent-economy checks and the four artillery-rally checks from the preceding checkpoint. Each enlarged map's normal computer delivered $3840 and produced 22 units by 150 seconds in the isolated opening check.

An initial Tidal candidate placed the starting deposit four tiles south of the core. Two harvesters could meet head-on between that deposit and the computer's refinery and stall; the reproduction delivered only $320 by 150 seconds. Moving both coastal starting deposits to six tiles south separates the default approach geometry and passes the opening and full-match checks. General crowd-avoidance behavior was not rewritten and remains a broader release concern.

Final Standard fortified-combined-arms diagnostic results, using ordinary resources and local-rule opponents:

| Map | Player faction | Duration (seconds) | Winner |
| --- | --- | ---: | --- |
| Ashen Crossing | Bastion | 386 | Player |
| Ashen Crossing | Veil | 437 | Computer |
| Split Basin | Bastion | 421 | Player |
| Split Basin | Veil | 437 | Computer |
| Tidal Reach | Bastion | 556 | Computer |
| Tidal Reach | Veil | 389 | Player |

All six ended through command-core destruction before the 900-second diagnostic limit. The original compact Split Basin cases with this policy ended at 195/205 seconds after the artillery fix; the enlarged cases last 421/437 seconds. Other maps do not uniformly become longer. This is evidence of functional routes and changed pacing, not a balanced win-rate or human-fun certification. Results: `expanded-map-results.json`; complete run: `expanded-map-fortified.log`; rejected candidate: `expanded-map-candidate-fortified.log`.

The rebuilt local macOS package is independently checked by extraction, checksum/CRC, bundle signature, all 731 rules, UI/lifecycle, six guided tutorials and naval combat/service/retry. See `expanded-map-archive.log` and `dist/BUILD.json` for the accepted artifact identity. Public release gates remain open.
