# Optional model providers and local fallback

## Delivered behavior

Rules-only remains the default. The deployment menu offers installed Ollama models and a configured OpenAI-compatible API model. API settings expose base URL, model ID, a masked session-only key and an optional JSON-object response mode. Only base URL, model ID and JSON-mode preference are persisted in `user://model-provider.cfg`; game saves carry the provider-prefixed model ID, never credentials. Cancelling edits does not change the committed provider profile. `RA7_AI_API_KEY` can supply a process-scoped key.

Compatible requests use Chat Completions with system/user messages, an exact output contract in the prompt and optional `response_format: json_object`. Replies use `choices[0].message.content`. Ollama retains its native chat/schema protocol. Configured keys are sent only as the compatible request's bearer header, never to Ollama. HTTP is supported on loopback; remote endpoints require HTTPS. Redirects are disabled. Failures are sanitized without logging response bodies, keys or credential-bearing URLs.

Both providers share existing strict decision parsing, visibility/target validation and revision ownership. The game ticks local rules and ongoing tasks independently of the network task. Failed/invalid requests produce no orders; the existing 45-second timeout and bounded retry backoff apply. Idle model holds expire after 20 simulated seconds when there is no target in range or incoming threat and the unit is not critically wounded or player-locked. The local commander can then resume squad missions. Engaged positions, fresh model orders and explicit player holds are preserved. This fixes the demonstrated stale-hold ownership path; it does not certify every model's late-game strategic quality.

## Evidence

- Full source suite: `TESTS_OK 800`, including endpoint/authentication/payload checks, both response envelopes, malformed/empty/error responses, no key leakage, cancellation, stale reply rejection, local squad movement while a request never returns, fresh versus expired holds, saved standby recovery and manual/engaged hold preservation.
- Real local qwen2.5:7b: both Ollama native and its OpenAI-compatible endpoint returned keyed decisions, using the same output format as normal gameplay, and passed world application checks (`PROVIDER_LIVE_OK 4`). No paid remote service was called. A smaller model without constrained JSON produced invalid content during investigation; it was rejected as intended, so arbitrary model quality is not claimed.
- Native Mac configuration-window audit passed selection, refresh preservation, invalid-input handling, key masking and rules-only controls. The final screenshot was visually inspected; the initial oversized-dialog layout was corrected.
- Existing UI/lifecycle suite passed before the standby change. Final exported/archive validation passed 800 checks, UI/lifecycle, all six guided tutorial cases and naval training. The final standalone package also passed the provider-window native audit with zero engine errors (`model-providers-packaged-ui.log`).

Raw logs: `model-providers-self.log`, `model-providers-live.log`, `model-providers-ui.log`, `model-providers-export.log`, `model-providers-archive.log`. Screenshot is local-only under `/private/tmp/ra7-provider-ui.png`.

Protocol reference: https://platform.openai.com/docs/api-reference/chat/create
