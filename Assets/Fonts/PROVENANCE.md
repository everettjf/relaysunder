# Noto Sans CJK SC Regular

`NotoSansCJKsc-Regular.otf` is the interface font for Simplified Chinese. Without a face that carries
CJK glyphs Godot's fallback font draws Chinese text as empty boxes, so one is bundled with the game.

| Field | Value |
|---|---|
| Family / style | Noto Sans CJK SC, Regular |
| Version | 2.004 (Adobe, © 2014-2021 Adobe, http://www.adobe.com/) |
| Source | `https://github.com/googlefonts/noto-cjk` → `Sans/OTF/SimplifiedChinese/NotoSansCJKsc-Regular.otf` |
| Downloaded | 2026-09-12 from the `main` branch |
| Copy | Unmodified: 16 437 364 bytes, no subsetting, no renaming |
| SHA-256 | `2c76254f6fc379fddfce0a7e84fb5385bb135d3e399294f6eeb6680d0365b74b` |
| Glyphs | 65 535 in the font, 44 810 in the character map |
| License | SIL Open Font License 1.1; full text in `docs/licenses/OFL-NotoSansCJK.txt` |
| Imported by | Godot as `font_data_dynamic`; `Assets/Fonts/NotoSansCJKsc-Regular.otf.import` is committed |
| Used by | `Scripts/Localization.cs` (`Loc.Theme` / `Loc.File`), applied as the default theme font in `Scripts/InterfaceTheme.cs` |

The file is redistributed unchanged, which is what the OFL permits: the reserved-name clause does not
apply to Noto, no subsetting was performed, and the license text ships in `Licenses/` in both packages.
`tools/verify_locale.py` checks that every character used by `localization/zh_Hans.json` is present in
this face, so a translation can never be added that the shipped font cannot draw.

Arabic, Hebrew, Devanagari and other scripts are out of scope: the game ships English and Simplified
Chinese only, and Noto Sans CJK covers both.
