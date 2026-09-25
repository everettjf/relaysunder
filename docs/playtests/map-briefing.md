# Battlefield briefing — 2026-09-10

The setup screen now exposes Preview map beside the battlefield selector. The modal draws the selected MapDefinition directly: proportional dimensions, water, ridges, both starting cores, all ore and relay. It shows core separation and land/air versus land/air/sea availability. Escape or Back returns to setup; unrelated gameplay/load shortcuts are blocked. No simulation or fog state is changed. The field manual now describes all six map sizes rather than the outdated single 48×36 layout.

Source build passed without warnings. Native 3840×2160 captures covered six maps, map identity, load-shortcut isolation and Escape return. Tempest Coast preview was visually inspected for text bounds, legend and map proportions. The archive verifier now includes the same native six-map path. The rebuilt independently extracted package passed the full verifier, including 846 rules, UI/music/instant quit, twelve tutorials, naval training, cached/direct geometry sweeps and all six native map previews. Evidence: `map-briefing-archive.log`.

Local captures: `/private/tmp/ra7-map-briefing/`; source log `.build-cache/map-briefing-native.log`. This is a setup usability improvement, not additional battle terrain or a balance change.
