# Jev player and local game API

The **Jev plays / API** main-menu button starts Bastion as an external player against a Veil rules player. Jev chooses economy, mining and army missions; the game executes pathfinding, firing and production. The external seat does not run the computer economy/tactical director. This uses TypeSafe's structured decision API, not a chat-completions endpoint.

The compact bottom-right panel shows model, request count, applied actions, errors, latency, late decisions, input tokens, economy candidate probabilities and recent decisions. Click its header to collapse it. **Pause Jev** stops new requests and discards a result that arrives while paused; existing game orders continue. Pause the game to stop simulation too. The UI spectates the match; a response based on an older unit revision is rejected.

## Start

Choose **Jev plays / API**, select starting credits (1,200 / 5,000 / 10,000; default 5,000 for every seat) and decision interval, then start. The password field loads `JEV_API_KEY` from the process environment, or a literal `JEV_API_KEY=...` assignment in `~/.zshrc`. It never executes shell configuration. Alternatively paste a TypeSafe key. The key stays in memory and is not written into settings, saves, logs, replays or the clipboard. The clipboard button copies only the local game connection.

The built-in driver calls `https://api.typesafe.ai/v1/systemone` using `jev-1.13.0`, by default once every 200 wall-clock milliseconds (100, 200, 500 or 1,000 ms selectable before starting), with one pending request and an eight-second timeout. A session stops requesting after 10,000 calls or twenty million reported input tokens. These are usage guards, not an account spending cap: an in-flight call can cross the token threshold. Errors back off for up to 30 seconds. New matches reset counters. The model sees the seat's units, economy, explored ore and currently visible opponents. It receives no screenshot or secret game state.

## Other controllers

Uncheck **Use Jev** before starting to run the local API without the built-in driver. The server binds only to `127.0.0.1:18771`, with a new random Bearer token per match. **Copy API connection** copies `{ "url": "http://127.0.0.1:18771", "token": "..." }`. Stopping the match closes the server. Browser Origin requests are rejected.

Every request needs `Authorization: Bearer <session token>`:

| Route | Result |
| --- | --- |
| `GET /v1/observation` | Fog-filtered state for the bound player |
| `GET /v1/candidates` | `Snapshot`, `Tick`, `Observation`, `Candidates` |
| `POST /v1/actions` | Submit the opaque candidate IDs below |
| `GET /v1/events` | Last 100 accepted/rejected choices |
| `GET /v1/status` | Built-in driver telemetry, or external API mode |

JSON response record fields use PascalCase; observation and telemetry fields use camelCase. Example action body:

```json
{"RequestId":"unique-client-id","Snapshot":"from-candidates","Choices":["build_PowerPlant","mine_4","capture"]}
```

Only submit IDs present in that snapshot. There are at most three choices, one each for `economy`, `workers`, and `tactics`. A snapshot expires after 15 simulated seconds. The game rechecks funds, prerequisites, placement, ownership, unit revisions and target visibility when applying. Unsupported or stale choices return `Applied: false`; HTTP 200 does not imply every choice executed. Wait choices preserve existing orders.

Retry a timed-out submission with the **same RequestId, Snapshot and Choices**. The receipt is retained for the session (maximum 10,000 request IDs); changing its payload is rejected. Never infer failure from a lost HTTP response. HTTP 401 means bad token, 400 malformed input, 409 paused/finished game, 408 expired queued request, 429 busy, and 503 unavailable. At most 16 requests are queued and request bodies are limited to 64 KiB. The bridge applies all operations on the simulation thread.

`tools/jev_client.py` is a standard-library Python example of the full observe → choose with Jev → submit loop. Set `RA7_AGENT_TOKEN` and `JEV_API_KEY` locally, then run `python3 tools/jev_client.py --calls 120 --interval 0.2`. It is intended for external API mode; do not run a second controller alongside the built-in driver.

## Verification and limits

`--self-test --jev-only` exercises fog filtering, seat isolation, spending, retry identity, stale inputs, provider parsing, authenticated HTTP and deterministic replay. `--jev-ui-audit` captures expanded/collapsed native UI. `--jev-live-audit` makes real paid API requests using the local key, runs a match, saves telemetry and verifies its recorded replay. These developer flags are opt-in; ordinary tests never call TypeSafe.

The first version chooses one cached, revalidated building placement per type and commands groups of combat units. It does not expose every manual ability, transports, selling, or arbitrary placements. Reopening a saved external-seat game does not resume its network session. Start a new Jev match to reconnect. A successful integration or individual match does not establish competitive strength.

Provider references: [Quickstart](https://docs.typesafe.ai/introduction/quickstart), [API](https://docs.typesafe.ai/api), [Models](https://docs.typesafe.ai/models).
