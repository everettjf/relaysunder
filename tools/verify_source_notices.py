"""Check the source-tree notice posture, and that its audit trail survives.

The project is closed source and records that decision in `docs/OPENRA_REFERENCE.md`. It also
records, in `docs/SOURCE_LICENSE_REVIEW.md`, that 33 source files carried a conflicting GPL
notice until 2026-09-16 and that no evidence was produced showing those notices were inserted
in error: removing them was an owner policy decision, not a finding about code origin.

That makes three things worth checking mechanically, because each has already gone wrong once:

  * a root LICENSE exists - it was absent for the whole period the conflicting notices existed,
    which is what let the two records sit side by side without anyone noticing;
  * no source file re-acquires a foreign license identifier, and no file claims an identifier
    other than the project's own, so a stray paste cannot quietly relicense the tree;
  * the review and its history table are still present. They are the evidence a future
    distribution decision has to rest on, so deleting them has to fail here rather than pass
    silently.

This checks notices in the tree. It does not clear the source for distribution and it is not
legal advice.
"""
import json
import re
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[1]
# Identifiers that would contradict the recorded closed-source decision. `LicenseRef-` is the SPDX
# form for a license with no public text, which is the correct shape for a proprietary project.
foreign = re.compile(r"SPDX-License-Identifier:\s*(?!LicenseRef-)([A-Za-z0-9.+-]+)", re.IGNORECASE)
scan = (root / 'Scripts', root / 'tools')
suffixes = ('.cs', '.py', '.gd', '.godot', '.cfg', '.sh', '.command')

if not (root / 'LICENSE').is_file():
    raise SystemExit('No root LICENSE: the repository has no stated project license')

license_text = (root / 'LICENSE').read_text()
for phrase in ('All rights reserved', 'proprietary'):
    if phrase.lower() not in license_text.lower():
        raise SystemExit(f'Root LICENSE does not state the project policy: missing "{phrase}"')

offenders = []
scanned = 0
for directory in scan:
    for path in sorted(directory.rglob('*')):
        if not path.is_file() or path.suffix not in suffixes:
            continue
        scanned += 1
        for number, line in enumerate(path.read_text(errors='replace').splitlines(), start=1):
            match = foreign.search(line)
            if match:
                offenders.append(f'{path.relative_to(root)}:{number}: {match.group(1)}')

review = root / 'docs/SOURCE_LICENSE_REVIEW.md'
history = root / 'docs/playtests/license-header-history.json'
if not review.is_file():
    raise SystemExit('docs/SOURCE_LICENSE_REVIEW.md is missing: the notice audit trail was deleted')
if not history.is_file():
    raise SystemExit('docs/playtests/license-header-history.json is missing: the notice history was deleted')
recorded = json.loads(history.read_text())
entries = recorded if isinstance(recorded, list) else recorded.get('files', recorded.get('entries', []))
if not entries:
    raise SystemExit('The retained license-header history is empty')

# The review has to keep naming every file it classifies and keep saying the question is open. The record
# is the deliverable here; a future edit that quietly drops a file from the table, or drops the sentence
# saying distribution clearance is open, would otherwise pass every other check in this file.
review_text = review.read_text()
# A table cell, not a substring: "Warhead.cs" appears inside prose, so a plain membership test would pass
# with the file's row deleted as long as the name was mentioned anywhere else in the document.
names = {Path(entry['path']).name for entry in entries}
unnamed = sorted(name for name in names if f'| {name} |' not in review_text)
if unnamed:
    raise SystemExit('docs/SOURCE_LICENSE_REVIEW.md no longer names: ' + ', '.join(unnamed))
for required in ('origin-unestablished', 'public distribution clearance remains open'):
    if required not in review_text:
        raise SystemExit(f'The source review no longer states "{required}"')

if offenders:
    print('SOURCE_NOTICES_FAILED: a file claims a license the project has not adopted')
    for offender in offenders:
        print('  ' + offender)
    print('  see docs/SOURCE_LICENSE_REVIEW.md before changing any notice')
    sys.exit(1)

print(f'SOURCE_NOTICES_OK root LICENSE present, {scanned} source files carry no foreign license claim, '
      f'{len(entries)} header introductions classified and retained; this is not distribution clearance')
