# Construction placement feedback — 2026-09-09

The active building catalog card now keeps the shared blue selected style, driven by the actual placing state. Sidebar guidance names the selected building and explains terrain placement and Esc cancellation. Normal economy guidance returns when placement ends. Build card updates use SetPressedNoSignal, avoiding recursive actions.

The native 4K sidebar fixture enters placement via the actual power-plant button callback, checks exactly one active card and cancellation guidance, then sends Escape and checks state/highlight clear. Existing troop, production and empty selection contexts, actual queue data and wide camera anchoring still pass. The placement screenshot was visually inspected. This is not full human onboarding acceptance.

Final exported native 4K sidebar check passed. Independent archive verification passed 614 self-tests, UI, six tutorials, naval training, checksum/CRC and signature checks.
