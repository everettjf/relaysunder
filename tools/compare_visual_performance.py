# compare_visual_performance.py — 顺序运行两份项目的原生绘制对照。
# 学习与使用：先读参数与 ABBA 执行顺序；两份项目需已还原和导入，运行时保持机器负载一致。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Run old/new native 384-unit ground fixtures sequentially in ABBA order.

Both projects must already be restored and imported. Both are built with the
same optimization setting before measurement. Do not render assets or run other
game instances while this measurement is active.
"""
import argparse
import json
import pathlib
import shutil
import statistics
import subprocess
import time

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--before', required=True, type=pathlib.Path)
parser.add_argument('--after', required=True, type=pathlib.Path)
parser.add_argument('--engine', default='/Applications/Godot_mono.app/Contents/MacOS/Godot')
parser.add_argument('--seconds', type=int, default=30)
parser.add_argument('--output', required=True, type=pathlib.Path)
parser.add_argument('--resolution', help='pin startup dimensions, e.g. 3840x2160, to avoid native fullscreen transition races')
parser.add_argument('--startup', action='store_true', help='also compare engine startup timings in ABBA order')
args = parser.parse_args()
if not 10 <= args.seconds <= 1800:
    parser.error('--seconds must be between 10 and 1800')
engine_arguments = ['--resolution', args.resolution, '--fullscreen'] if args.resolution else []
output = args.output.resolve()
output.mkdir(parents=True, exist_ok=True)
# Incremental build inputs do not reliably include command-line Optimize changes.
# Rebuild avoids comparing an old unoptimized DLL with a new optimized one.
build_command = ['dotnet', 'build', '--no-restore', '--nologo', '-t:Rebuild', '-p:Optimize=true']
for version in ('before', 'after'):
    print(f'Building {version} with matching optimization', flush=True)
    with (output / f'ground-build-{version}.log').open('w') as log:
        subprocess.run(build_command, cwd=getattr(args, version).resolve(),
                       stdout=log, stderr=subprocess.STDOUT, check=True, timeout=180)
rounds = []
for index, version in enumerate(('before', 'after', 'after', 'before'), 1):
    root = getattr(args, version).resolve()
    name = f'ground-{index}-{version}'
    print(f'Running {name}', flush=True)
    with (output / f'{name}.log').open('w') as log:
        subprocess.run([args.engine, *engine_arguments, '--path', str(root), '--',
                        f'--participant-native-stress={args.seconds}', '--three-factions',
                        f'--capture-dir={output / name}'], cwd=root, stdout=log,
                       stderr=subprocess.STDOUT, check=True, timeout=args.seconds + 180)
    source = root / f'.build-cache/participant-native-stress-{args.seconds}.json'
    target = output / f'{name}.json'
    shutil.copyfile(source, target)
    report = json.loads(target.read_text())
    trace_path = root / report['frameTracePath']
    trace = json.loads(trace_path.read_text())
    shutil.copyfile(trace_path, output / f'{name}-frames.json')
    rounds.append(dict(version=version, report=target.name,
                       meanMs=statistics.mean(f['intervalMs'] for f in trace['frames']),
                       p95Ms=report['p95Ms'], p99Ms=report['p99Ms'],
                       focusedPercent=report['focusedPercent'], environment=report['environment'],
                       textureBytes=max(s['textureBytes'] for s in report['samples']),
                       minimum=report['minimum'], maximum=report['maximum'],
                       gameSeconds=report['gameSeconds'], wallSeconds=report['wallSeconds']))
    print(f'Completed {name}: P95 {report["p95Ms"]:.2f} ms, focus {report["focusedPercent"]:.1f}%', flush=True)
metrics = {}
for key in ('meanMs', 'p95Ms', 'p99Ms', 'textureBytes'):
    before, after = (statistics.mean(r[key] for r in rounds if r['version'] == v)
                     for v in ('before', 'after'))
    metrics[key] = dict(before=before, after=after, percentChange=100 * (after / before - 1))
valid = (all(r['focusedPercent'] == 100 and r['minimum'] >= 384 for r in rounds)
         and all(r['environment'] == rounds[0]['environment'] for r in rounds))
result = dict(scope='Sequential ABBA; protected 384-unit mixed ground fixture; real-time simulation. '
                    'Round quantiles averaged, not pooled. No claim of natural-play or absolute budget acceptance.',
              beforeRoot=str(args.before.resolve()), afterRoot=str(args.after.resolve()),
              buildCommand=build_command,
              comparableEnvironment=valid, rounds=rounds, metrics=metrics)
(output / 'ground-comparison.json').write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2))
if not valid:
    raise SystemExit('Focus, population or environment mismatch; review measurements before comparison.')
if args.startup:
    startup = []
    for index, version in enumerate(('before', 'after', 'after', 'before'), 1):
        root = getattr(args, version).resolve()
        name = f'startup-{index}-{version}'
        report_path = output / f'{name}.json'
        began = time.monotonic()
        with (output / f'{name}.log').open('w') as log:
            subprocess.run([args.engine, *engine_arguments, '--path', str(root), '--benchmark',
                            '--benchmark-file', str(report_path), '--quit-after', '2'],
                           cwd=root, stdout=log, stderr=subprocess.STDOUT, check=True, timeout=90)
        report = json.loads(report_path.read_text())
        startup.append(dict(version=version, report=report_path.name,
                            processWallSeconds=time.monotonic()-began,
                            loadGameSeconds=report['[Startup] Load Game'],
                            mainStartSeconds=report['[Startup] Main::Start']))
    startup_metrics = {}
    for key in ('processWallSeconds', 'loadGameSeconds', 'mainStartSeconds'):
        before, after = (statistics.mean(r[key] for r in startup if r['version'] == v)
                         for v in ('before', 'after'))
        startup_metrics[key] = dict(before=before, after=after, percentChange=100*(after/before-1))
    (output / 'startup-comparison.json').write_text(json.dumps(dict(
        scope='Warm-cache native engine startup to two iterations and process exit, ABBA. '
              'Engine Load Game and Main::Start timings overlap; do not add them. '
              'Process wall time includes shutdown and is not time-to-interactive. Not a cold disk benchmark.',
        rounds=startup, metrics=startup_metrics), indent=2)+'\n')
    print('Startup comparison completed', flush=True)
