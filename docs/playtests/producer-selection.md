# Producer selection feedback

The recruitment panel now distinguishes non-producing buildings, unfinished producers, and operational producers. With no building selected it explains that recruit buttons choose an available producer automatically. Non-producers and unfinished producers no longer consume right-click input to set an unusable rally point.

Validation: `dotnet build --nologo` passed with zero warnings/errors. The headless UI audit passed, including new checks that a selected power plant reports no recruitment and leaves rally input untouched, and an unfinished barracks reports construction and rejects rally input. Existing low-power timing, blackout, blocked exits, pause, shipyard rally, and recruitment checks also passed. See `producer-selection-ui.log`.

This is source/build verification; existing exported application archives have not been refreshed for this change. Native visual inspection of this specific text change remains outstanding.
