// FieldManualContent.cs — 保存手册整页原文，这些字符串同时是本地化键。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：FieldManualContent。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
namespace SignalFront;

// Full page strings are localization keys. Update the matching translation key and value together.
internal static class FieldManualContent
{
    public static IReadOnlyList<string> Pages { get; }=Array.AsReadOnly(Array.ConvertAll(new string[]
    {
        @"[b]WIN THE BATTLE[/b]
Destroy the enemy command core. Protect your own core and ore income. The central relay grants vision and forward construction after infantry holds it.

[b]BUILD YOUR ECONOMY[/b]
Power plant → refinery → barracks → vehicle factory. Harvesters must deliver ore before you receive credits. Keep a refinery and harvester alive. Select a refinery and right-click a known reachable ore field within 5 tiles to direct new harvesters. Right-click the refinery to restore automatic mining; existing workers keep their orders. When home ore runs out, secure the relay and build a refinery near a scouted, reachable forward deposit. Harvesters already on mining cycles can use fields served by completed refineries. Salvage an unneeded structure if you need funds to restore income. Leave room between large production buildings; compact defenses can fit closer. Low power slows production and repair, and disables advanced full-power defenses.

[b]COMMAND[/b]
Left-click a unit or building; double-click a unit to take every unit of that type on screen. Alt/Option-click cycles through overlapping friendly buildings. Drag a box to select troops; Shift-click adds or removes one unit; Tab selects your army. Right-click ground to move, an enemy to attack, or the relay with infantry to capture. Hold the right button and drag to scroll the view, or push the pointer against the battlefield edge. Ctrl/Cmd + right-click forces fire on whatever is under the pointer. A then left- or right-click ground issues attack-move; a targeting reticle shows the mode. Esc cancels targeting. S stops, G guards, D deploys siege crawlers and Atlas carriers, X scatters, H holds and Q returns selected troops to AI control. Shift + right-click queues the order behind what the unit is already doing, up to eight steps, and the selected unit shows the queued route; a plain right-click replaces the whole plan. Ctrl/Cmd + 0–9 stores a group; 0–9 recalls it; double-tap the number to center the camera on surviving members. Space jumps to the last event.

[b]SIDEBAR[/b]
The right sidebar groups resources, radar, powers and four production tabs: Buildings, Defenses, Infantry and Vehicles. Names, prices and requirements are listed separately. Select troops for movement and AI controls, or a structure for repair, salvage and cancellation. Recruiting and placing buildings preserve your selected troops. Queue badges total all producers; Locate production selects the last producer. Move [M], Attack [A], Stop [S], Guard [G], Deploy [D] and Scatter [X] are direct commands. Manual / Guard / Auto reports control ownership; AI strategy contains secondary policies. M then click issues a move even over an enemy. The sidebar Menu contains the field manual, AI monitor, pause, save/load, settings and exit actions. Opening it pauses the battle temporarily; closing it restores your previous pause state.

[b]SCOUTING AND VISIBILITY[/b]
Choose from 43 battlefields for 2-6 players, ranging from 240 x 180 to 320 x 240 tiles. Cities have tall buildings, roadside offices and walkable gaps between building footprints. The setup screen is one panel on the right: the first page holds only battlefield, opponent and the start button, while faction, unit AI level, AI controller setup and the training drills sit behind Advanced settings. Preview map shows starting cores, ore, ridges and sea lanes. Terrain contours are charted; blue-gray shading marks areas outside current allied vision. Enemy units remain hidden until scouted. The border marks the playable area; terrain beyond it is scenery. Move troops or scouts to reveal enemy activity.

[b]CAMERA AND SAVES[/b]
Wheel or + / - zooms. Right-drag, middle-drag, the battlefield edge or the arrow keys pans; Home returns to your home sector. On Mac, two-finger scroll pans and pinch zooms over the battlefield. Left-click or drag the minimap to look elsewhere. Right-click it to move troops, attack visible enemies or set a selected producer's rally; Shift queues orders. Pause pauses; Esc opens the battle menu. F5 quicksaves, F9 loads. F6 records a replay of the match and saves it next to your settings when you press it again; F7 opens the replay list, where a recording can be played, or deleted with the Delete key. Playback pauses with Space, changes speed with 1-4, seeks with the arrow keys (hold Shift for thirty seconds), steps between recorded orders with comma and period, jumps to either end with Home and End, and leaves with Escape. A thin timeline above the bottom panel shows progress and marks every recorded order; hover it to see the nearest order labelled on the canvas and click or drag it to seek there (the drag previews while held and replays to the point on release). Press + or - (or use the wheel) to zoom the timeline into a window around the playhead for a long match; a thin strip below it shows the whole recording and where that window sits. Press L for the list of recorded orders: each row shows its time, action, unit and destination, clicking one seeks there, and the row nearest the playhead stays highlighted. In that list, F cycles the kind of order, U cycles by unit, the up and down keys select a row and Enter jumps to it. There is one quicksave slot plus a previous-save backup. Loading reports when it recovers the backup. F10 opens settings; F11 switches fullscreen. Mac function keys may require Fn. In the replay list, Export copies the selected recording to your Desktop and Copy details puts a summary with the file checksum on the clipboard. Press D during playback to write a diagnostics bundle describing the current moment; if a replay ever stops reproducing its recording, one is written automatically. Press K to read the newest replay diagnostics bundle in game: it shows where the replay stopped reproducing, both hashes, the orders around the split and both teams with their unit mix, and its summary can be copied for a report. Press J to compare the two newest recordings: orders per minute, action mix, first order, longest gap between orders and the outcome of each, with the differences listed and the report written to disk. Press Y to diff the two newest recordings sample by sample: it names the first tick where they stop agreeing and can jump straight to that moment.",
        @"[b]CITY GARRISONS[/b]
Only marked office buildings accept infantry and rocket teams; ordinary scenery does not. Look for the capacity marker and office entrance. Select troops and right-click an empty or your own office: they walk to its entrance before entering. Small, medium and large offices hold 2, 4 or 6 soldiers. More occupants fire more weapons; each gains 25% damage and one tile of range. Indoor soldiers still count toward your unit limit.

Select your occupied office and choose Evacuate garrison to bring everyone out. Blocked soldiers remain inside; clear space outside and issue evacuation again. A full office rejects additional troops, and allied owners cannot share one building. Office entry and attack orders cannot currently be queued with Shift.

Roadside offices can defend an approach, but tanks and other ground-capable weapons can demolish them. Watch the building health, broken windows and smoke; collapse kills everyone still inside and leaves walkable rubble. Evacuate before it falls. Enemy garrisons and their damage obey scouting and fog of war.

[b]GROUND FORCES[/b]
Rifle squads capture the relay and contest light targets. Rocket teams and battle tanks strengthen the front line. Keep fragile artillery behind your army and use allied scouts to reveal targets.

[b]SIEGE CRAWLERS[/b]
Crawlers need 1.25 seconds to deploy and fire between 2.5 and 6.5 tiles away. Moving resets deployment. Automatic fire prefers visible buildings with a clear firing line, then nearby surface troops. Right-click an enemy to give that target priority. Shells arrive after 1.2 seconds, so moving targets can evade them; protect crawlers from close-range raids.

[b]REPAIR[/b]
Repair rovers restore nearby friendly surface units for credits. Terrain can obstruct their repair line; give them a route around cover. Selected buildings can enable paid repair from the sidebar. Damaged aircraft need a drone bay; ships can use a coastal shipyard.

[b]PHOTON ARRAYS[/b]
Factory technology unlocks this charged surface beam. It needs full power. Up to two nearby ready arrays can contribute to a focused shot, spending their cooldowns. Aircraft and long-range siege can bypass or outrange this defense.

[b]FACTIONS[/b]
Bastion Union favors armored vehicles and repair. Veil Directorate favors combat mobility. Their support powers differ: Siege Pulse damages a target area; Blackout temporarily disables buildings. Read the selected unit's actual stats and role before committing it.

[b]THREE FACTIONS[/b]
Bastion favors armored advances and repair; Veil favors mobility. Resonance trades ten percent of mobile direct fire damage for control support. Its R support costs $400: after a 2.5-second warning, hostile armed surface units recover weapons at half speed inside 2.8 tiles for eight seconds. A powered vehicle factory must remain operational; cooldown is ninety seconds. The Signal Spire costs $1300, needs a factory and 150 power, and charges for 270 seconds. Press V and click visible terrain: a three-second warning precedes fourteen seconds of quarter-speed weapon recovery within six tiles. Retreat out of the marked area, disable the source or destroy it. Neither power takes ownership of units or prevents movement. Aircraft, buildings and unarmed harvesters are unaffected.

[b]BASTION TANK ARMOR[/b]
In new battles, Bulwark tanks brace after standing still for 1.5 seconds and take 20% less ordinary direct-fire damage. A movement order or displacement removes protection. Area damage bypasses this armor: use artillery or force tanks to reposition. Select one tank to see its armor progress and ready indicator. Older saved battles retain their recorded rules.

[b]RESONANCE SIGNAL FOCUS[/b]
In new adaptive battles, Resonator tanks deal 25% more direct-fire damage to hostile armed surface units inside an active allied Signal Suppression or Signal Storm area. Keep tanks in firing range when the warning ends. Warning phases grant no bonus, and overlapping areas do not stack. Leaving the area or disabling its powered source ends the bonus. Buildings, aircraft and unarmed harvesters receive no focus bonus. A selected tank shows a focus hint when an eligible visible target is in range with a clear shot; this does not guarantee its current target qualifies. Older saved battles retain their recorded rules.

[b]VEIL KEEP DISTANCE[/b]
In new battles, Strider tanks executing attack or attack-move back away from nearby enemies between shots, keeping roughly 85% of their firing range when terrain allows. They stop backing away shortly before reloading finishes. Use H to hold a firing position; manual movement and retreat retain priority. Rocks, water and buildings can block the backward step. This is not invulnerability: long-range weapons and attacks from multiple directions can still punish the tank. Older saved battles retain their recorded rules.

[b]DISRUPTION SHELLS[/b]
Resonance artillery hits armed surface units with a two-second disruption: weapon recovery runs at 75% speed, and allied Resonance tanks gain 25% direct-fire damage against those targets. A shrinking violet ring marks affected units. Select one to see the impact boundary; move beyond it or disable the firing artillery to end the effect. Aircraft, buildings, unarmed units and later arrivals are unaffected. Stronger suppression replaces this slowdown rather than multiplying it. Older saved rules retain their original artillery.


[b]RESONANCE REPAIR LINKS[/b]
While repairing a damaged primary target, Resonance rovers can also heal up to two nearby damaged surface units of the same owner. Violet lines mark these extra links. Each restores up to half the normal repair amount and costs one credit per three HP actually restored. Targets must be within rover range and 1.4 tiles of the primary, with a clear line. Aircraft, buildings and the rover itself cannot receive extra links. A full primary target stops the links. Group wounded units for recovery, but spread out under enemy splash fire. Older saved rules retain single-target repair.


[b]VEIL MOBILE REPAIR[/b]
Order a Veil rover to repair your moving surface unit. In new adaptive matches it follows within repair range and continues normal paid repairs, closing to roughly 1.4 tiles. Rocks still block following. A stationary target stops this extra movement; aircraft and buildings do not trigger it. Movement or retreat orders replace repair normally. Use this to support a convoy, and keep the rover away from hostile fire. Older saved rules keep their original repair movement.
",
        @"[b]AIR OPERATIONS[/b]
Build a drone bay after barracks. Wisp is an unarmed scout. Hornet attacks surface targets but cannot fight aircraft. Kestrel is a fast interceptor that attacks aircraft only. Sentinel arrays provide dedicated anti-air defense. Combine reconnaissance, interception and surface damage.

[b]STRIKE AIRCRAFT[/b]
The drone bay also builds the Skyhammer strike fighter (400 credits, needs a vehicle factory) and the Marauder gunship (340 credits, needs a barracks). The Skyhammer makes one bomb pass: press attack and it releases from about three tiles, then flies straight through and away, reloading for fourteen seconds - it has a minimum range, so it cannot bomb point-blank, and it cannot fight aircraft at all. The Marauder is slower and tougher and simply loiters, firing short bursts that chew through vehicles. Both are hunted by Sentinel arrays and interceptors, and neither can shoot back at them, so scout the air defenses before you send them in.

[b]AIRLIFT[/b]
The lifter (300 credits, needs a barracks) carries up to four infantry or rocket teams over water, cliffs and walls. Select the troops, right-click the lifter to board them, then select the lifter and press U to unload them onto the nearest clear ground. Troops inside cannot be seen, targeted or damaged until they are dropped, and they are lost with the aircraft if it is shot down, so clear the air first.

[b]AIRCRAFT SERVICE[/b]
A powered drone bay repairs one aircraft within 1.5 tiles at 8 HP/sec for $1 per HP. Low power slows service. Damaged Tactical aircraft can return automatically; direct player orders can override that return.

[b]NAVAL OPERATIONS[/b]
Choose Tidal Reach. After a factory, build a coastal shipyard on a valid shoreline tile. Set its rally point on water. Tidebreaker frigates stay on navigable water and attack surface targets, including other ships and coastal structures. They cannot shoot aircraft. Cover the coast with anti-air or interceptors.

[b]SHIP SERVICE[/b]
A shipyard repairs one nearby ship at 12 HP/sec for $1 per HP at full power. Tactical frigates can return when critically damaged. Keep a water route to the yard open and retain credits for service.

[b]VEIL ORBIT FIRE[/b]
In new adaptive matches, Veil raiders circle a visible surface target between shots while attacking or attack-moving. They keep their current firing distance; this is movement, not damage immunity. Hold stops the orbit. Movement and retreat orders take priority. Use anti-air or overlapping defensive coverage to counter them. Older saved rules keep their original flight behavior.


[b]BASTION FRAGMENTATION[/b]
In new adaptive matches, Bastion raiders splash half weapon damage onto other hostile infantry within 0.65 tiles of their surface target. Vehicles, structures, aircraft and allies take no splash damage. Spread infantry and use anti-air coverage. Older saved rules retain single-target rounds.


[b]RESONANCE AIR-GROUND FOCUS[/b]
In new adaptive matches, Resonance raiders deal 50% more direct damage to armed surface targets affected by allied suppression fields or disruption shells. Multiple sources do not multiply this bonus. Warning phases give no bonus. Aircraft, structures and unarmed units are excluded. Leave the area or disable the control sources to counter focus. A selected raider shows a focus hint when an eligible target is in range with a clear shot; this does not guarantee which target it will fire on. Older saved rules keep their original damage.
",
        @"[b]CONVENTIONAL CRUISE MISSILES[/b]
The Atlas missile carrier is factory-built surface siege. It deploys before firing, has a minimum range and launches delayed conventional missiles. It cannot attack aircraft. Scout targets and screen the carrier with other troops.

[b]POINT DEFENSE[/b]
Aegis intercepts visible hostile cruise missiles within 4.5 tiles at full power. It intercepts one at a time and must cool down between shots. Salvos can overwhelm it. It does not intercept ordinary artillery shells and does not shoot aircraft or ground troops.

[b]SUPPORT POWERS[/b]
An operational factory, full power and $400 are required. R enters targeting; choose visible valid ground. The 90-second cooldown limits repeat use. A warning precedes impact. Destroying or disabling the source factory, or cutting its power, interrupts the strike.

[b]COUNTERPLAY[/b]
Scout firing positions, keep valuable units moving when warned, spread out, raid power and production, and avoid relying on one defense type. Conventional missiles, support powers and lightning storms offer alternatives to the tactical warhead.

[b]FACTIONS AND SUPERWEAPONS[/b]
The three factions have different superweapons. Bastion Union builds the storm conduit (lightning storm) and the field emitter (a damage-proof dome); Veil Directorate builds the missile silo (an interceptable tactical warhead) and the chrono chamber (a marked teleport of six ground units). Resonance builds the Signal Spire: its signal storm slows enemy weapon recovery rather than dealing blast damage. A building another faction owns is refused in the build catalog, so scout which superweapon your opponent actually has: a Bastion base will never launch a warhead, and a Veil base will never call a storm.

[b]CHRONO SHIFT AND AEGIS FIELD[/b]
The chrono chamber (1000 credits, four-minute charge) presses T: the six nearest ground units are ringed for two seconds and then land spread around the marked point, briefly stunned. The field emitter (900 credits, three-minute charge) presses B: a four-tile dome stands for twelve seconds and everything friendly inside it takes no damage at all, from shells to a warhead blast. A dome raised over its own emitter protects the emitter, so wait it out, hit somewhere else, or raise the dome away from the emitter and destroy that.

[b]TACTICAL WARHEAD[/b]
The missile silo is the other superweapon: 1400 credits, needs a vehicle factory, draws 175 power and charges for seven minutes. Press N and mark visible terrain. The missile is visible for eight seconds and can be shot down by Aegis or Sentinel fire, so a defended target turns a superweapon into a missile-defense test. If it lands, everything within seven tiles takes 600 damage at the centre falling to 120 at the edge, aircraft take half, your own units are hit too, and a radiation zone lingers for fifteen seconds. Destroy the silo to remove its charge; cutting power pauses charging and prevents launch.

[b]LIGHTNING STORM[/b]
The storm conduit is a superweapon building: it needs a vehicle factory, draws 150 power and charges for five minutes. When the sidebar badge reads Storm READY, press V and click visible terrain. After a three-second telegraph the marked area inside six tiles is struck for six seconds: ground units and buildings take damage and power there is knocked out, while aircraft are untouched and your own troops are spared. Destroy the conduit to take the charge with it, or cut its power to pause the charge. The computer builds one too, so watch for the warning line.

[b]SIGNAL STORM[/b]
Resonance requires a powered Signal Spire, a vehicle factory and 150 power. The spire costs $1300 and charges for 270 seconds. Press V and mark visible terrain. After three seconds of warning, hostile armed ground units within six tiles recover their weapons at quarter speed for fourteen seconds. They can still move and obey orders. Leave the marked area, cut power or destroy the spire to counter it; aircraft, buildings and unarmed harvesters are unaffected. Signal Suppression from R is weaker and shorter; overlapping signals do not multiply the slowdown.",
        @"[b]ABOUT[/b]
RelaySunder is an independent project: Command & Conquer and Red Alert are trademarks of Electronic Arts Inc., no EA game data is included, and this project is not affiliated with or endorsed by EA. Its own artwork, sound and maps were created for it.

[b]LOCAL RULES AND OPTIONAL MODEL[/b]
Rules-only mode works offline. Rules handle local reactions, role-specific behavior and Tactical emergencies. Jev can control an AI seat; macOS also supports Laya. A model is not required to play.

[b]PER-UNIT CONFIGURATION[/b]
Select troops to choose Basic or Tactical AI and a retreat threshold. Tactical behavior enables emergency retreat and appropriate service returns. Idle Tactical rifle squads, rocket teams and tanks near your core intercept visible ground raids, then stop when base contact is lost. Player and model tasks remain in control. Basic units still use their normal combat and role rules. Mixed selections can be configured together.

[b]SCOUT AND SIEGE[/b]
Tactical Wisp scouts revisit sectors that lose visibility and avoid currently observed air defenses. Basic scouts stop after exploration. Tactical Atlas batteries can advance along explored routes toward visible buildings; Basic batteries wait for targets in range. Both need current allied vision to fire. H keeps a unit in place; Q restores autonomous behavior. Unknown threats can still be dangerous.

[b]YOUR ORDERS COME FIRST[/b]
Direct orders take priority. Press Q to release selected units back to AI. A late model reply must not replace a newer player order. H is an explicit hold order. Use attack-move when you want to advance while engaging enemies.

[b]INSPECT DECISIONS[/b]
F8 opens the AI monitor. Selected-unit details show task information. Model replies can take time; local simulation and rules continue while a request is pending. Basic/Tactical and retreat settings affect behavior, not a guarantee that a unit survives.

[b]LEARN SAFELY[/b]
Guided Training teaches economy and core controls without enemy attacks. Artillery Drill teaches siege warnings. This manual is available with F1 and pauses an active match while open.",
        @"[b]RECORD AND WATCH[/b]
F6 records the match: the orders you and the model give, plus a world-state hash every thirty ticks. Press F6 again to save it, and the match ending, leaving for the menu, quitting or closing the window saves it automatically. F7 opens the replay list, where a recording can be played, exported to your Desktop, have its details copied, or be deleted; Clean up old files applies the retention policy shown on that line.

[b]FIND A MOMENT[/b]
The playback HUD reads REPLAY / map / time of total / percent / speed. Space pauses, 1-4 set 1x to 8x and Escape leaves. Arrows seek five seconds (hold Shift for thirty), Home and End jump to either end, and comma and period step between recorded orders. The timeline marks every order: hover to read the nearest one, click or drag to seek there (a drag previews while held and replays on release), and + or - and the mouse wheel zoom the view for a long match. Press L for the recorded-order list: F cycles the kind of order, U cycles by unit, the up and down keys select a row and Enter jumps to it.

[b]WHEN SOMETHING LOOKS WRONG[/b]
Press D to write a diagnostics file for the current moment; if a replay ever stops reproducing its recording one is written automatically. K reads the newest one in game: where the split happened, both hashes, the orders around it, both teams and their unit mix. J compares the two newest recordings (orders per minute, action mix and outcomes) and Y diffs them sample by sample, with a jump straight to the first difference. Recordings carry a checksum of their own contents, so an altered copy is shown as DAMAGED instead of silently replaying as a different match.

[b]FOR TUNING RUNS[/b]
--replay-verify=<file> checks one recording headlessly, --replay-diff and --replay-compare compare two, --skirmish-compare compares two benchmark logs and --replay-storage reports what is stored and what the next cleanup would remove. These are the same checks the game performs, so a report can be reproduced outside it.
",
    },static page=>page.Replace("\r\n","\n")));
}
