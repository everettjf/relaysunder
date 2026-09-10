# Visible delayed-model status

Build: 2026-09-09T21:00:14.640158+00:00.

The AI monitor button and sidebar now distinguish normal hybrid operation, delayed tactics and model offline/fallback. A live, non-cancelled request lasting at least 10 wall seconds or eligible work waiting at least 30 game seconds raises the delayed indicator. Queue wait uses the existing 250-ms monitoring samples, not request scheduling age. A completed response does not retain the slow-inference indicator on its own; another actual long queue can still justify it. Offline state takes precedence. Session reset clears cached waiting time.

The tooltip and monitor explain that local rules and player orders remain active. This is descriptive feedback; it neither changes the configured model nor forces a timeout, changes review cadence or overrides commands. It does not resolve the measured model/render bottleneck.

AI_DELAY_FEEDBACK_OK covers the 9.999/10.000-second pending threshold, completed replies, long queued work, offline priority and reset. Exported native UI plus independent archive validation passed, including 619 self-tests, recovery/cadence checks, tutorial/naval flow and integrity/signature.
