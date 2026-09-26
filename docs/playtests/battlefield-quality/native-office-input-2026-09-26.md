# Native office input review — v8

Actual packaged-app operation on 2026-09-26, using the unchanged
[v8 candidate](local-review-v8-2026-09-26.md). This is a focused input review,
not completion of the battlefield-quality plan.

Environment: Apple Silicon Mac, native Metal window, English UI, game content
1280×800 (CUA window image 1280×864 including title bar), zoom 1.5.
Launch the app executable with `-- --office-controls-fixture`. This fixture uses
map 21, disables the opponent and focus pausing, and places two rifle infantry,
one rocket infantry and one tank near a two-person office. It does not inject
Godot input events or send office commands; the following operations used native
CUA mouse/keyboard input. This is not a natural-match balance or FPS test.

## Observed results

1. Left-click the first rifle infantry, then right-click the office: the infantry
   enters, ownership colour changes, and selecting the office shows **1/2** and
   **600/600 HP** with an evacuation button.
2. Repeat with the second rifle infantry: the office panel shows **2/2**.
3. Select the rocket infantry and right-click the full office: the unit stays
   outside and the status says **Office full**.
4. Select the office and click **Evacuate garrison**: the panel changes to **0/2**,
   the ownership returns to neutral and the evacuation button is disabled.
5. Select the tank and right-click the empty office: the status reports one office
   attack order. The building subsequently disappears, leaving rubble; all three
   infantry remain outside. [Native destroyed state](native-office-input-destroyed-2026-09-26.png).
6. Select the tank and right-click across the former building footprint: it moves
   through the rubble to the destination. Press **Tab**: the panel shows **4 selected**
   and **435/435 HP**, consistent with all original fixture units surviving.
   [Native crossing and selection](native-office-input-crossing-2026-09-26.png).

## Still open

- Native CUA drag from clear ground across the four-unit area did not change
  selection; the displayed pointer remained at the drag start. Earlier full-screen
  trials had the same result. Neither a game defect nor correct box selection is
  established: inspect mouse press/motion-mask/release delivery before changing
  selection rules. Point selection, right-click and Tab worked in this session.
- The tank panel displays `hold` during its office attack. The simulation stores
  office attacks separately from the base movement action; the player-facing
  status should distinguish the active attack. This requires a source/UI follow-up.
- The fixture header says `DEV AIR CONTROLS`; shared fixture wording should be
  corrected when touching that diagnostic next.
- This session does not verify larger-capacity offices, enemy occupied-office
  combat, building spacing across maps, audio, foreground performance or full
  visual acceptance. Existing rule/render evidence remains separate.

Two test processes briefly shared the same app identity. The unintended main-menu
process was stopped before office operations. Only the prepared office scene was
used for the results above; no production save was loaded or changed.
