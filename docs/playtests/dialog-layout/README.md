# Dialog layout repair

The exit confirmation had almost no padding, very small scattered buttons, a gray default title bar and a stale English cancel label after switching to Chinese. The same compact theme affected six other dialogs. Custom-battle headings used different column minima from their dropdown rows; budget/placement headers did not share field expansion rules. The command entry used fixed coordinates and its long hint was confined to a placeholder.

All seven dialog types now share 24 px horizontal / 20 px vertical padding, 14 px body type, 38 px action buttons, a 20 px footer gap and a coordinated title bar. The original engine OK/Cancel controls and signals remain; their row is aligned right after popup visibility changes restore the engine spacers. Quit/leave actions remain prominent, cancel text refreshes on opening. API captions and command hints also refresh with language; bounded wrapping prevents the API dialog growing offscreen on first open. Table columns use consistent widths/expansion.

Validation:
- `dotnet build --no-restore --nologo`: pass, eight pre-existing warnings.
- `--dialog-layout-audit`: 32 native captures, English/Chinese × 1280×800/1920×1080 × quit/leave/command/API/lobby/budgets/placement/profiles. Assertions cover viewport and content bounds, footer alignment/minimum button sizes, lobby header alignment, cancel localization and active-match resume.
- `--ui-layout-audit`: existing exit/cancel/pause restoration, OS-close confirmation, menu return, rematch, layout, contrast and input checks pass.
- `--self-test`: TESTS_OK 2455.

`quit-after.png` and `lobby-after.png` are unedited native captures. Other captures remain under `/private/tmp/ra7-dialog-verified`. No API request or credential save is performed by the new dialog sweep; capture fields are cleared for secrets.

Theme behavior follows the engine's [AcceptDialog documentation](https://docs.godotengine.org/en/stable/classes/class_acceptdialog.html), [Window theme documentation](https://docs.godotengine.org/en/stable/classes/class_window.html), and [button spacer implementation](https://github.com/godotengine/godot/blob/4.7/scene/gui/dialogs.cpp).

Final macOS export: standalone `TESTS_OK 2455`, signing/package checks and the same 32-view native dialog sweep all pass from outside the source tree. `package.json` binds the candidate to clean implementation commit `c050007`; subsequent documentation changes do not alter the app. Local archive: `dist/Signal Front-macOS-local.zip`. [PR #2](https://github.com/everettjf/ra7/pull/2) is open; no Actions workflows are configured.
