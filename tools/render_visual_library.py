# render_visual_library.py — 按保留元数据重建选定的阵营素材。
# 学习与使用：先读作业列表和 render；调用 Blender 并更新输出，完成后运行相关素材校验。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Rebuild selected existing faction assets without silently changing their frame contracts.

Example: python3 tools/render_visual_library.py --units Tank Hornet --samples 48
The job list comes from retained metadata, so faction-exclusive structures stay exclusive.
"""
import argparse
import concurrent.futures
import hashlib
import json
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--blender', default='/Applications/Blender.app/Contents/MacOS/Blender')
parser.add_argument('--units', nargs='+')
parser.add_argument('--factions', nargs='+', choices=['Bastion','Veil','Resonance'])
parser.add_argument('--samples', type=int, default=48)
parser.add_argument('--workers', type=int, default=2)
parser.add_argument('--output-root', type=Path)
options = parser.parse_args()
if options.workers < 1 or options.samples < 1:
    parser.error('workers and samples must be positive')
log_dir = ROOT / '.build-cache/colorful-render'
log_dir.mkdir(parents=True, exist_ok=True)
aspects = {'Aegis':'48:58','Sentinel':'64:64','PhotonArray':'86:116',
           'Shipyard':'110:96','ChronoChamber':'72:84','FieldEmitter':'60:88','Radar':'80:92'}
jobs = []
for path in sorted((ROOT / 'Assets/Factions').glob('*/*/*-v1.json')):
    if path.name not in ['atlas-v1.json','sprite-v1.json']:
        continue
    faction, unit = path.parts[-3:-1]
    if options.units and unit not in options.units or options.factions and faction not in options.factions:
        continue
    jobs.append((path, faction, unit, json.loads(path.read_text())))
if not jobs:
    parser.error('No matching retained asset metadata')


def render(job):
    path, faction, unit, metadata = job
    command = [options.blender,'--background','--factory-startup','--threads','6',
               '--python-exit-code','1','--python',str(ROOT/'tools/render_faction_tanks.py'),
               '--','--faction',faction,'--unit',unit,'--samples',str(options.samples)]
    if path.name == 'atlas-v1.json':
        command += ['--directions',str(metadata['directions']),'--size',str(metadata['framePixels'])]
    else:
        command += ['--static','--size','320','--aspect',aspects[unit]]
    if options.output_root:
        command += ['--output-root',str(options.output_root.resolve())]
    log = log_dir / f'{faction}-{unit}.log'
    start = time.monotonic()
    with log.open('w') as output:
        result = subprocess.run(command,cwd=ROOT,stdout=output,stderr=subprocess.STDOUT)
    success = result.returncode == 0 and f'TANK_RENDER_OK {faction}' in log.read_text()
    record = dict(faction=faction,unit=unit,success=success,returncode=result.returncode,
                  seconds=round(time.monotonic()-start,2),log=str(log.relative_to(ROOT)))
    print(json.dumps(record),flush=True)
    return record


with concurrent.futures.ThreadPoolExecutor(max_workers=options.workers) as pool:
    results = list(pool.map(render,jobs))
source_files = ['tools/render_faction_tanks.py','tools/faction_visual_style.py','tools/refine_visual_models.py','Assets/Factions/visual-style-v2.json']
report = dict(samples=options.samples,jobs=results,
              sources={p:hashlib.sha256((ROOT/p).read_bytes()).hexdigest() for p in source_files})
(log_dir/'last-run.json').write_text(json.dumps(report,indent=2)+'\n')
raise SystemExit(0 if all(r['success'] for r in results) else 1)
