# Aegis emitter art and picking

The previous Aegis was a flat rectangle, line column and diamond/ring crown. It also used the generic 30-pixel building hit circle, which excluded the visible crown around y=-40. The new procedural art has a faceted armored base, shaded column, inset energy channel, segmented crown and recessed emitter. Its catalog icon calls the same drawing routine. Powered operation lights the channel and emitter; construction dims the material, while blackout and insufficient power dim the energy elements.

Picking now follows the base polygon, column and crown rather than an unrelated circle. The explicit architecture bounds also inform label routing and construction scaffolding. Missile interception origin, effects and gameplay rules are unchanged. Native source 4K interception rendering passed and was inspected: the beam originates within the emitter and the catalog matches the battlefield shape. Crown, column, base and empty-margin picking were checked at three zoom levels. Build passed without warnings/errors.

This is a focused upgrade from placeholder geometry. It remains stylized procedural art and does not close the material consistency gap with the more detailed generated production buildings. No new balance or sustained frame-time claim is made. Final exported blackout/low-power/construction rendering and independent package validation are pending at this checkpoint.

Evidence: aegis-art-build.log and aegis-art-source-render.log.

Initial packaged state rendering showed correct blackout/low-power/construction indications but exposed a health bar overlapping the crown. Its Aegis-specific vertical anchor was moved from -46 to -56 before final package review. The initial enlarged image is retained as aegis-before-health.png.

Final package 2026-09-10T01:26:04.319619+00:00: native 4K real interception, three-zoom picking and blackout/low-power/construction captures passed. The final enlarged image was inspected and the health bar now clears the emitter. Independent extraction passed 688 standalone checks, UI/lifecycle, six map/faction tutorials, naval training, integrity and signature verification. Evidence: aegis-art.png, aegis-blackout.png, aegis-low-power.png, aegis-construction.png, aegis-art-package-render.log, aegis-art-export.log and aegis-art-archive.log. This remains an ad-hoc signed development build.
