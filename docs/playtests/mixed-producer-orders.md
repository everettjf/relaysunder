# Mixed producer and troop selection

Shift-selection and control groups can contain both production buildings and mobile units. Previously EconomyInput consumed the right-click for the selected producer before the troop command path ran. Troops could therefore ignore movement and attack-move commands while the building's rally point changed.

Rally handling now applies only when no living allied mobile unit is selected. Mixed selections proceed to the existing troop command path, while producer-only selections retain rally control. Construction placement/cancellation still takes precedence.

Build passed with zero warnings/errors. The headless UI audit passed with a new input-path fixture exercising producer-only rally, mixed selection movement, and A then right-click attack-move. Checks require the unit to receive the expected player action, the building rally to remain unchanged during troop orders, and attack-move mode to clear after use. Existing naval rally and production checks also passed. Evidence: `mixed-producer-orders-ui.log`, including `MIXED_PRODUCER_ORDERS_OK` and `UI_LAYOUT_OK`, process exit 0.

This fixture constructs the mixed selection directly and sends real input-handler events; it does not verify native Shift-click gestures or a full live match. Exported application archives have not been refreshed for this change.
