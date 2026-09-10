# Mode-aware menu AI settings

Rules-only mode hides and disables the model request-gap slider and explains that rules do not wait for model requests. Selecting a model restores the timing control without resetting its value. Basic/Tactical selection remains available in both modes. The model list refresh and return-to-menu paths synchronize the control state.

The UI model-selection audit emits actual OptionButton selection signals, checks hybrid timing availability, checks rules-mode hidden/disabled state, and verifies the value is preserved. Existing list deduplication, stale-refresh rejection, empty fallback and saved-mode restoration checks remain in place.

Native 3840 × 2160 menu screenshot was visually inspected. Final archive passed 609 self-tests, packaged UI mode-switch assertions, six guided tutorial cases, naval training and integrity/signature verification.
