"""Validate the retained source-asset inventory, not legal rights or imported PCK bytes."""
import hashlib
import json
from pathlib import Path

root = Path(__file__).resolve().parents[1]
inventory = json.loads((root / 'docs/licenses/ASSET_INVENTORY.json').read_text())
assets = inventory['assets']
actual = {p.relative_to(root).as_posix() for p in (root / 'Assets').rglob('*')
          if p.suffix in ('.png', '.svg')}
listed = [record['path'] for record in assets]
if inventory['schema'] != 1 or len(listed) != len(set(listed)) or set(listed) != actual:
    raise SystemExit('Source asset inventory is incomplete or duplicated')
for record in assets:
    data = (root / record['path']).read_bytes()
    if len(data) != record['bytes'] or hashlib.sha256(data).hexdigest() != record['sha256']:
        raise SystemExit('Source asset changed without an inventory update: ' + record['path'])
    if not record['evidence'] or any(not (root / path).is_file() for path in record['evidence']):
        raise SystemExit('Missing retained source record: ' + record['path'])
print(f'ASSET_INVENTORY_OK: {len(assets)} source assets, hashes and retained evidence; not legal clearance')
