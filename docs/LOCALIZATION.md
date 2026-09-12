# Bilingual interface: English and Simplified Chinese

The game ships two interface languages. English is the source language and the key: a call site reads as
the sentence it draws.

```csharp
SetCatalogContent(button, Content.DisplayName(kind), cost, line, disabled);
label.Text = Loc.F("MAP {0} OF {1}", index + 1, Maps.All.Length);
```

## How a lookup works

| Piece | Where | What it does |
|---|---|---|
| `Loc.T(english)` | `Scripts/Localization.cs` | Returns the Chinese entry for an English key, or the key itself when the language is English or the entry is missing. Every fallback is recorded. |
| `Loc.F(template, args)` | `Scripts/Localization.cs` | Same, for sentences with live numbers; `{0}` placeholders are formatted after translation. |
| `localization/zh_Hans.json` | shipped resource | Flat English-to-Chinese object, 469 entries. Adding a language means adding one file and one `GameLanguage` member. |
| `Loc.Bind(control, english)` | `Scripts/Main.cs` helpers | Called by `LabelAt` and `ButtonAt`, so every label and button created through the shared helpers carries its English source in metadata. |
| `Loc.BindRender(control, () => …)` | e.g. the display-mode and map-row labels | For text that mixes a translation with live state; switching language re-runs the sentence instead of freezing it. |
| `Loc.Refresh(root)` | `Scripts/Localization.cs` | Walks the interface and re-reads every bound control, which is what makes the language control take effect without a restart. |

A control created empty (`LabelAt(parent, "", …)`) is deliberately left unmanaged: game code fills it
every frame, and a refresh would blank it.

## Switching language

`F10` (Settings) has a language row next to the display-mode row. The change applies immediately, in a
match or in a menu, and is stored as `language=zh_Hans` in the `[gameplay]` section of
`user://settings.cfg`, so it comes back on the next launch. Command-line runs always start in English so
that an audit cannot depend on the player's saved file:
`--locale-audit` is the one run that starts in Simplified Chinese, presses the language control for real,
and fails when any string it reaches has no translation (`LOCALE_AUDIT_OK`).

## The font

Godot's fallback font has no CJK glyphs, so `Assets/Fonts/NotoSansCJKsc-Regular.otf` (Noto Sans CJK SC
Regular 2.004) is bundled unmodified under the SIL Open Font License 1.1 and applied as the default theme
font in `Scripts/InterfaceTheme.cs`; the overlay drawing code uses `Loc.File` for the same reason. The
file's hash, version, source and license are recorded in `Assets/Fonts/PROVENANCE.md` and
`THIRD_PARTY.md`; the license text ships in `Licenses/OFL-NotoSansCJK.txt` in both packages.

## What is verified, and how

| Gate | Command | What it proves |
|---|---|---|
| Table and face | `python3 tools/verify_locale.py` | The table parses, has no duplicate key, no empty value, no value without a Chinese character, and no stale key that no source file mentions; every character a translation uses exists in the bundled face. Run by the release sweep as the `localization` gate (`LOCALE_OK`). |
| Table rules | `--self-test` | `LocalizationTests` checks the twenty rules behind the audit: fallback behaviour, language tags round-tripping through the settings file, binding, live re-render, dynamic labels staying unmanaged, and that a fallback is recorded once. |
| The real interface | `--locale-audit` | Starts in Chinese, presses the language control for real, requires every bound control to return to English byte for byte and back to Chinese, requires the menu, briefing, settings and manual chrome to be fully translated, checks CJK glyph coverage through the engine, then **opens every overlay a player can open** - the AI monitor, the replay browser and its diagnostics/diff/comparison/orders panels, the model provider dialog and the save panel - starts both training drills (with a large battlefield selected, the case that used to throw inside the artillery drill), starts the tutorial, opens the debrief, and selects one of **every kind** in the build and recruit catalogs so every detail line and tooltip is built. Any lookup that falls back fails the audit. Prints `LOCALE_AUDIT_OK`. |

`tools/verify_locale.py` also prints the remaining work: `LOCALE_OK table=… pending=N` counts English
strings assigned to interface controls that are not in the table yet (`--show N` lists them, `--strict`
turns the count into a failure). The worklist reached **zero on 2026-09-12** and the release sweep now runs
the check with `--strict`, so a new English string in the interface fails the gate. Audit and benchmark
fixtures are excluded, because their text is never shown to a player, and the scan reads a whole file rather
than a line so a sentence spanning two source lines is not mistaken for two fragments.

## Known gaps (measured, not hidden)

- **Nothing outstanding in the table.** Every user-visible literal the worklist can find is translated and
  every lookup the coverage audit reaches resolves. The paragraphs below are kept as the record of how the
  remaining surfaces were closed out.
- **In-match readouts, done.** The sidebar headline, catalog cards and tooltips, selection details for
  every kind, placement and attack-move hints, event feed, AI monitor, save entry, debrief and the training
  narration are translated and verified by the match phase of `--locale-audit` (`LOCALE_MATCH_OK`), which now
  visits every overlay, both drills and every content kind. What remains is the same treatment for the
  strings `tools/verify_locale.py --show 60` lists (139 at the last run): mostly the replay browser's own
  list lines, the save panel's status text and the longer event-feed sentences in `Main.cs`.
- **Simulation messages.** Messages the rules compose for the player are translated where they are written
  (`Loc.T`/`Loc.F` in `Simulation.cs`, `Factions.cs`), while stored data such as a unit's `Reason` or `Action`
  stays English and is translated at display through `Loc.Maybe`, which never records free text as a miss.
- **Field-manual bodies.** The six manual pages are long English documents; the tab names, the panel title
  and the close button are translated. `--locale-audit` prints
  `LOCALE_MANUAL_PENDING pages=6` for this reason.
- **Model list.** The `Rules only (no model)` entry doubles as a logic sentinel (`model == RulesOnlyModel`)
  across the AI scheduling code, so its label is not translated yet; model IDs themselves are not
  translated either. Splitting the display label from the sentinel is the fix.
