# verify_asset_inventory.py — 检查保留素材清单与来源记录是否完整。
# 学习与使用：先读参数与清单字段规则；文件存在不等于已经获得权利或完成视觉验收。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Validate the retained source-asset inventory, not legal rights or imported PCK bytes.

A record may carry "origin": "third-party-placeholder" for artwork that is only being used while a
system is being built (for example a reference sprite exported from another game's data). Such records
are allowed during development and rejected by --release, which is how the packager runs this check, so
placeholder art cannot reach a distributed build without someone deliberately removing the gate.
"""
import argparse
import hashlib
import json
import subprocess
import sys
from pathlib import Path

arguments = argparse.ArgumentParser(description=__doc__)
arguments.add_argument('--release', action='store_true', help='fail while any placeholder asset remains')
options = arguments.parse_args()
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
placeholders = [record['path'] for record in assets if record.get('origin') == 'third-party-placeholder']
if placeholders and options.release:
    print('PLACEHOLDER_ASSETS_PRESENT: replace these before packaging')
    for path in placeholders:
        print('  ' + path)
    print('  see docs/licenses/PLACEHOLDER_ASSETS.md')
    raise SystemExit(1)
suffix = f', {len(placeholders)} third-party placeholders' if placeholders else ''
print(f'ASSET_INVENTORY_OK: {len(assets)} source assets, hashes and retained evidence{suffix}; not legal clearance')
subprocess.run([sys.executable, str(root / 'tools/verify_map_previews.py')], check=True)
