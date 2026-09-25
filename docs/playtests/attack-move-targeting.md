# Attack-move targeting feedback

The economy UI previously overwrote the attack-move prompt every frame, hiding the armed command state. Hold and AI-control actions also retained that state, allowing a later right-click to unexpectedly issue attack-move.

The event feed now shows an explicit destination/cancel hint while attack-move is armed. Escape cancels that mode before toggling pause. Hold and AI control clear it, including calls from sidebar buttons. The A shortcut requires a living selected allied mobile unit; building-only selections do not enter troop targeting mode. Building placement keeps its existing higher-priority cancellation behavior.

Build passed with zero warnings/errors. Headless UI regression completed with exit 0 (`attack-move-targeting-ui.log`), including `ATTACK_MOVE_TARGETING_OK`, mixed producer orders, naval controls, production states and existing modal-input checks. New checks verify feed text after the economy UI refresh, Escape clearing targeting without pausing, Hold/AI actions clearing targeting, and building-only rejection. This is input-handler and UI-state verification, not a new native full-match playthrough. Exported archives remain at their previous checkpoint.
