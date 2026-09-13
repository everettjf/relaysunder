# Dense battlefield label review

Baseline `19262ea`. The expanded mixed-air/full-army fixture showed the relay's permanent label across the central battle. Relay text now appears on hover, while a selected unit has a capture order, during capture or while contested. The emitter and ownership color remain visible at all times. Capture rules and hit areas are unchanged.

Build passes. Native relay audit exits 0 and checks three-zoom capture targeting and all ownership/progress/contest states. The contested screenshot retains its label. A second dense fixture capture shows the permanent idle label removed. Logs: `dense-context-render.log`, `relay-context-render.log`. Local-only PNGs: `/private/tmp/ra7-dense-context/` and `/private/tmp/ra7-relay-context/`.

The synthetic dense fixture packs large aircraft and defenses tightly. Team marks remain distinguishable but individual aircraft overlap heavily; this is not whole-roster readability acceptance. Review naturally spaced crowded combat and selection before changing collision distances or sprite scale. All performance samples were unfocused; no performance certification is made from this visual run. The existing local app predates this label change and needs refreshing at final freeze.
