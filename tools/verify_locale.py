# verify_locale.py — 检查翻译表、文本调用与字体覆盖。
# 学习与使用：先读 collect 和字形检测；修改文案后运行，字形检查需要额外字体依赖。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Validate the bilingual interface: the table, the face that draws it, and its use.

What fails (a real defect, never a style preference):

* `localization/zh_Hans.json` is not valid JSON, repeats a key, or carries an empty value;
* a value contains no Chinese character, which almost always means an English string was pasted in;
* a key is not mentioned by any source file, i.e. a stale entry left behind when a string was reworded
  (the lookup would fall back to English and nobody would notice); string values in `Campaign/*.json`
  count as sources, because mission text is translated at run time;
* a character used by a translation is missing from the bundled face, so it would draw as a box.

What is reported rather than failed unless `--strict` is passed: how many user-visible English literals in
`Scripts/*.cs` are not in the table yet. The worklist reached zero on 2026-09-12, so the release sweep now
passes `--strict` and a new English string in the interface fails the gate instead of appearing as a number.
"""
import argparse
import json
import re
import sys
from pathlib import Path

arguments = argparse.ArgumentParser(description=__doc__)
arguments.add_argument('--strict', action='store_true', help='fail while any English literal is untranslated')
arguments.add_argument('--show', type=int, default=25, help='how many pending literals to list')
options = arguments.parse_args()
root = Path(__file__).resolve().parents[1]
table_path = root / 'localization/zh_Hans.json'
font_path = root / 'Assets/Fonts/NotoSansCJKsc-Regular.otf'
scripts = sorted((root / 'Scripts').rglob('*.cs'))
source = '\n'.join(path.read_text(encoding='utf-8') for path in scripts)


def json_strings(value):
    if isinstance(value, str):
        yield value
    elif isinstance(value, dict):
        for item in value.values():
            yield from json_strings(item)
    elif isinstance(value, list):
        for item in value:
            yield from json_strings(item)


def csharp_literal(text):
    """Return the C# literal a translator would have written for this key."""
    body = text.replace(BACKSLASH, BACKSLASH * 2).replace('"', BACKSLASH + '"')
    body = body.replace(NEWLINE, BACKSLASH + 'n').replace(RETURN, BACKSLASH + 'r').replace(TAB, BACKSLASH + 't')
    return '"' + body + '"'


BACKSLASH = chr(92)
NEWLINE = chr(10)
RETURN = chr(13)
TAB = chr(9)
duplicates = []


def collect(pairs):
    table = {}
    for key, value in pairs:
        if key in table:
            duplicates.append(key)
        table[key] = value
    return table


table = json.loads(table_path.read_text(encoding='utf-8'), object_pairs_hook=collect)
if duplicates:
    raise SystemExit('Duplicate translation keys: ' + ', '.join(sorted(set(duplicates))[:5]))

def has_chinese(text):
    # Ideographs, CJK punctuation and full-width forms all count as translated: a layout template with a
    # full-width bracket and a unit in it is localised even though it carries no ideograph.
    return any('\u3400' <= ch <= '\u9fff' or '\uf900' <= ch <= '\ufaff'
               or '\u3000' <= ch <= '\u303f' or '\uff00' <= ch <= '\uffef' for ch in text)


problem = [key for key, value in table.items() if not value.strip()]
if problem:
    raise SystemExit('Empty translations: ' + ', '.join(problem[:5]))
# A value must carry Chinese unless it is pure layout: "{0}   ${1}" has nothing to translate, while an
# English sentence pasted into the Chinese column has letters and no Chinese. The exact public
# proper noun is intentionally identical in both locales, including its all-caps UI key.
brand_keys = {'RELAYSUNDER', 'RelaySunder'}
problem = [key for key, value in table.items()
           if not has_chinese(value) and re.search(r'[A-Za-z]', value)
           and not (key in brand_keys and value == 'RelaySunder')]
if problem:
    raise SystemExit('Translation without a Chinese character: ' + ', '.join(problem[:5]))

# Every key must still be reachable from a source literal. A key nobody looks up is a key that quietly
# stopped working the last time the English text was edited.
# An interpolated source string (`$"up to {Simulation.UnitCap} units"`) builds its key at run time, so the
# parts around each placeholder are matched as a skeleton instead of as one literal.
skeletons = []
for path in scripts:
    for line in path.read_text(encoding='utf-8').split(NEWLINE):
        for body in re.findall(r'\$"((?:[^"\\]|\\.)*)"', line):
            parts = re.split(r'\{[^{}]*\}', body)
            # Only numeric gaps are accepted: an interpolated unit cap or size is what reaches a key in
            # practice, and allowing arbitrary text would let a reworded string match an old one.
            if len(parts) < 2:
                continue
            skeletons.append(re.compile('^' + '[0-9]+'.join(re.escape(part) for part in parts) + '$', re.S))

# Shipped campaign missions are content the game translates at run time (titles, briefings, objectives and
# trigger messages), so their strings count as sources alongside the C# literals.
import json as _json
for mission_path in sorted((root / 'Campaign').glob('*.json')):
    source += '\n' + '\n'.join(csharp_literal(text) for text in json_strings(_json.loads(mission_path.read_text(encoding='utf-8'))))

stale = []
for key in table:
    literal = csharp_literal(key)
    verbatim = '@"' + key.replace('"', '""') + '"'
    if literal in source or verbatim in source:
        continue
    if ' ' not in key and re.search(r'\b' + re.escape(key) + r'\b', source):
        continue  # enum or identifier names translated through Loc.T(value.ToString())
    if any(skeleton.match(key) for skeleton in skeletons):
        continue
    stale.append(key)
if stale:
    raise SystemExit('Stale translations no source file mentions: ' + '; '.join(sorted(stale)[:6]))

try:
    from fontTools.ttLib import TTFont
except ImportError:
    print('LOCALE_TOOL_WARNING fontTools is unavailable; glyph coverage was not checked')
else:
    cmap = TTFont(font_path, lazy=True).getBestCmap()
    missing = {}
    for key, value in table.items():
        for ch in value:
            if ch in '\n\r\t ' or ord(ch) < 32:
                continue
            if ord(ch) not in cmap:
                missing.setdefault(ch, key)
    if missing:
        listed = ', '.join(f'{ch} (U+{ord(ch):04X}) in "{key[:40]}"' for ch, key in list(missing.items())[:6])
        raise SystemExit('The bundled face cannot draw: ' + listed)

# The pending-literal report: English strings assigned to interface controls that the table does not
# cover yet. Only call sites that put text in front of a player are counted, so the number is a worklist
# rather than every string in the program.
ui_markers = ('Text=', 'TooltipText', 'AddItem(', 'LabelAt(', 'ButtonAt(', 'MenuLabel(', 'Loc.T(', 'Loc.F(',
              'Title=', 'OkButtonText', 'CancelButtonText', 'PlaceholderText', 'OkButtonText', 'lastEvent=')
literal_pattern = re.compile(r'"((?:[^"\\]|\\.)*)"')
skip_line = ('GD.Print', 'GD.PrintErr', 'throw new Exception', 'Debug.', 'res://', 'user://',
             'http://', 'https://', 'LOCALE_', 'Exception(')
pending = []
seen = set()
# Audit and benchmark fixtures draw text that only a developer run ever sees, so they are not counted as
# interface work even though they are strings on a control.
player_paths = [path for path in scripts if not any(part in path.name for part in ('Audit', 'Benchmark', 'Fixture', 'Tests'))]
for path in player_paths:
    source_text = path.read_text(encoding='utf-8')
    lines = source_text.split(NEWLINE)
    # The whole file is scanned rather than line by line, so a literal spanning two source lines is read as
    # the one sentence it is instead of two fragments.
    for match in literal_pattern.finditer(source_text):
        number = source_text.count(NEWLINE, 0, match.start()) + 1
        line = lines[number - 1] if number - 1 < len(lines) else ''
        if line.strip().startswith('//'):
            continue
        if any(token in line for token in skip_line) or not any(token in line for token in ui_markers):
            continue
        # A line that compares a control's text against a literal is an assertion, not something a player reads.
        if '!=' in line or '==' in line:
            continue
        text = (match.group(1).replace('\\n', NEWLINE).replace('\\t', TAB).replace('\\r', RETURN)
                       .replace('\\"', '"').replace('\\\\', BACKSLASH))
        if len(text) < 8 or text in seen:
            continue
        if not re.search(r'[A-Za-z]', text) or has_chinese(text):
            continue
        if not re.search(r'[A-Za-z]{3}', text):
            continue
        if text in table:
            continue
        # Whitespace formatting inside a numeric interpolation is not English UI copy.
        if source_text[max(0, match.start() - 1):match.start()] == '$' and not re.search(
                r'[A-Za-z]{3}', re.sub(r'\{[^{}]*\}', '', text)):
            continue
        # Interpolated fragments are not sentences: a literal carrying a named placeholder (`{TimeText(…)`)
        # came out of an interpolation, while `{0}` is one of this project's own templates.
        if re.search(r'\{[A-Za-z_]', text) or 'Loc.' in text:
            continue
        if text.startswith(('packed', 'user', 'res', 'signal', 'http')) or text.count(' ') == 0:
            continue
        seen.add(text)
        pending.append((f'{path.relative_to(root)}:{number}', text))

print(f'LOCALE_TABLE_OK {len(table)} entries, no duplicates, no stale keys; glyph coverage: {"verified" if "cmap" in dir() else "unchecked"}')
for location, text in pending[:options.show]:
    print(f'LOCALE_PENDING {location} {text[:96]}')
print(f'LOCALE_OK table={len(table)} glyphs={len(cmap) if "cmap" in dir() else "unchecked"} pending={len(pending)}')
if options.strict and pending:
    print('LOCALE_STRICT_FAILED untranslated interface literals remain', file=sys.stderr)
    raise SystemExit(1)
