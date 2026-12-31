# verify_macos_archive.py — 在构建目录之外验证 macOS 归档。
# 学习与使用：先读参数和 run_game；会解压并实际启动应用，需要适用的 macOS 环境。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Verify our local distribution archive outside the repository working directory."""
import argparse
import os
import shutil
import hashlib
import json
import pathlib
import plistlib
import re
import subprocess
import sys
import tempfile
import zipfile

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--native", action="store_true", help="Also open the native renderer and check cached drone input; requires a desktop session")
parser.add_argument("--architecture", choices=("arm64", "x86_64"), help="Force the bundled architecture (x86_64 uses Rosetta on Apple Silicon)")
arguments = parser.parse_args()
# Do not discover a developer-installed dotnet executable or host/runtime path.
game_environment = {key: value for key, value in os.environ.items()
                    if not key.startswith(("DOTNET_", "COREHOST_"))}
game_environment["PATH"] = "/usr/bin:/bin:/usr/sbin:/sbin"
def run_game(command, **kwargs):
    if arguments.architecture == "x86_64":
        kwargs["timeout"] = max(kwargs.get("timeout", 60), 180)
    return subprocess.run(command, env=kwargs.pop('env', game_environment), **kwargs)


root = pathlib.Path(__file__).resolve().parents[1]
archive = root / 'dist/RelaySunder-macOS-local.zip'
expected = (root / 'dist/SHA256SUMS.txt').read_text().split()[0]
with archive.open('rb') as stream:
    if hashlib.file_digest(stream, 'sha256').hexdigest() != expected:
        raise SystemExit('Archive checksum mismatch')
with zipfile.ZipFile(archive) as package:
    if package.testzip() is not None:
        raise SystemExit('Archive CRC failure')
    for name in package.namelist():
        path = pathlib.PurePosixPath(name)
        if path.is_absolute() or '..' in path.parts:
            raise SystemExit('Unsafe archive member')
with tempfile.TemporaryDirectory(prefix='relaysunder-verify-') as temporary:
    subprocess.run(['/usr/bin/ditto', '-x', '-k', str(archive), temporary], check=True)
    stage = pathlib.Path(temporary) / 'RelaySunderLocal'
    # Runtime notices follow the architectures the build actually bundles (arm64 only for the local playtest).
    bundled = json.loads((stage / 'BUILD.json').read_text()).get('runtime_versions', {}) if (stage / 'BUILD.json').is_file() else {}
    if 'arm64' not in bundled:
        raise SystemExit('Archive does not bundle the arm64 runtime')
    runtime_notices = tuple(f'Licenses/dotnet-{architecture}-{name}' for architecture in bundled
                            for name in ('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT'))
    for name in ('READ_ME.md', 'BUILD.json', 'THIRD_PARTY.md', 'Licenses/Godot-LICENSE.txt',
                 'Licenses/Godot-COPYRIGHT.txt', *runtime_notices,
                 'Licenses/PROJECT_ASSETS.md', 'Licenses/ASSET_INVENTORY.json'):
        if not (stage / name).is_file():
            raise SystemExit(f'Missing distribution file: {name}')
    if (stage / 'READ_ME.md').read_bytes() != (root / 'docs/PLAYER_README.md').read_bytes():
        raise SystemExit('Archive contains stale player/build instructions')
    for name in ('PROJECT_ASSETS.md', 'ASSET_INVENTORY.json'):
        if (stage / 'Licenses' / name).read_bytes() != (root / 'docs/licenses' / name).read_bytes():
            raise SystemExit(f'Archive contains stale project asset records: {name}')
    for name in ('LICENSE', 'THIRD_PARTY.md'):
        if not (stage / name).is_file() or (stage / name).read_bytes() != (root / name).read_bytes():
            raise SystemExit(f'Missing or stale license notice: {name}')
    app = stage / 'RelaySunder.app'
    subprocess.run(['/usr/bin/codesign', '--verify', '--deep', '--strict', str(app)], check=True)
    shipped_manifest = json.loads((stage / 'BUILD.json').read_text())
    if shipped_manifest.get('placeholder_assets') != 0:
        raise SystemExit('Archive was built with placeholder assets; replace them before release')
    info = plistlib.loads((app / 'Contents/Info.plist').read_bytes())
    # macOS does not mask app icons, so the shipped artwork has to carry the icon grid itself: the rounded
    # face inset on the canvas. Full-bleed artwork draws larger than every system icon beside it in the
    # Dock, which is what this app did before tools/prepare_app_icon.py composed the grid. The geometry
    # lives with the composer so the packed application is held to the numbers that produced the asset,
    # rather than to a second copy of them that could drift away from it.
    icon = app / 'Contents/Resources' / info['CFBundleIconFile']
    icon_check = subprocess.run([sys.executable, 'tools/prepare_app_icon.py', '--verify', str(icon)],
                                cwd=root, capture_output=True, text=True)
    if 'APP_ICON_GRID_OK' not in icon_check.stdout:
        raise SystemExit('Shipped icon does not match the macOS icon grid:\n'
                         f'{icon_check.stdout}{icon_check.stderr}')
    print(next(line for line in icon_check.stdout.splitlines() if line.startswith('APP_ICON_GRID_OK')))
    launch = (["/usr/bin/arch", "-" + arguments.architecture] if arguments.architecture else []) + [str(app / 'Contents/MacOS' / info['CFBundleExecutable'])]
    print(f'ARCHIVE_RUNTIME architecture={arguments.architecture or "host-default"} PATH=system-only external-dotnet-variables=removed')
    result = run_game([*launch,
                             '--headless', '--', '--self-test'], cwd=temporary,
                            capture_output=True, text=True, timeout=900)
    output = result.stdout + result.stderr
    (root / '.build-cache/archive-self-test.log').write_text(output)
    if result.returncode or 'TESTS_OK' not in output or 'ERROR:' in output or 'SCRIPT ERROR:' in output:
        raise SystemExit(f'Extracted application failed: {output[-4000:]}')
    print(next(line for line in output.splitlines() if line.startswith('TESTS_OK')))
    ui_result = run_game([*launch,
                                '--headless', '--', '--ui-layout-audit', '--settle-audio'],
                               cwd=temporary, capture_output=True, text=True, timeout=900)
    ui_output = ui_result.stdout + ui_result.stderr
    (root / '.build-cache/archive-ui-test.log').write_text(ui_output)
    if ui_result.returncode or 'CAMERA_INPUT_OK' not in ui_output or 'UI_LAYOUT_OK' not in ui_output or 'ERROR:' in ui_output or 'SCRIPT ERROR:' in ui_output:
        raise SystemExit(f'Extracted application UI audit failed: {ui_output[-4000:]}')
    for marker in ('SYSTEM_QUIT_OK', 'MATCH_FLOW_OK', 'TUTORIAL_MODES_OK', 'INTERCEPTOR_RECRUIT_OK', 'DISPLAY_DEFAULTS_OK', 'ATLAS_RECRUIT_OK', 'AEGIS_BUILD_OK', 'NAVAL_CONTROLS_OK',
                   'ECONOMY_GUIDANCE_OK', 'SAVE_ENTRY_OK', 'TRACKPAD_CAMERA_OK', 'PAUSE_INTERACTION_OK', 'CORE_ALERT_UI_OK', 'SAVE_RECOVERY_UI_OK', 'BATTLE_MENU_OK', 'SHIPYARD_PICK_OK', 'BUILDING_PICK_OK', 'FIELD_MANUAL_OK', 'PRODUCTION_FEEDBACK_OK',
                   'MIXED_PRODUCER_ORDERS_OK', 'ATTACK_MOVE_TARGETING_OK',
                   'SETTINGS_SAVE_RECOVERY_OK', 'AUDIO_VISIBILITY_OK','AUDIO_PRIORITY_OK','AUDIO_SETTLEMENT_OK','CONTROL_GROUP_FOCUS_OK','MODAL_DRAG_OK','ROLE_AUDIO_OK','COMPACT_CATALOG_OK','CATALOG_CONDITIONS_OK','AI_RECOVERY_OK','AI_MONITOR_CADENCE_OK','AI_DELAY_FEEDBACK_OK'):
        if marker not in ui_output:
            raise SystemExit(f'Extracted application omitted required lifecycle check: {marker}')
    print('ARCHIVE_UI_OK: sidebar, settings, camera input and minimap isolation')
    # The packaged build is where a missing font or an untranslated table would actually reach a player, so
    # the locale audit runs from inside the extracted archive rather than only from the source tree.
    locale_result = run_game([*launch,
                                     '--headless', '--', '--locale-audit'],
                                    cwd=temporary, capture_output=True, text=True, timeout=900)
    locale_output = locale_result.stdout + locale_result.stderr
    (root / '.build-cache/archive-locale-test.log').write_text(locale_output)
    if (locale_result.returncode or 'LOCALE_AUDIT_OK' not in locale_output or
            'LOCALE_FONT_OK' not in locale_output or 'LOCALE_CHROME_OK' not in locale_output or
            'LOCALE_MATCH_OK' not in locale_output or 'ERROR:' in locale_output or 'SCRIPT ERROR:' in locale_output):
        raise SystemExit(f'Extracted application locale audit failed: {locale_output[-4000:]}')
    if any(marker not in locale_output for marker in ('LOCALE_MANUAL_OK pages=6', 'LOCALE_MODEL_ID_OK')):
        raise SystemExit('Extracted application omitted manual translation or model identity verification')
    print(next(line for line in locale_output.splitlines() if line.startswith('LOCALE_AUDIT_OK')))
    # The packaged build is also where the superweapon runs: the same audit from inside the archive.
    weapon_result = run_game([*launch,
                                     '--headless', '--', '--superweapon-audit'],
                                    cwd=temporary, capture_output=True, text=True, timeout=900)
    weapon_output = weapon_result.stdout + weapon_result.stderr
    (root / '.build-cache/archive-superweapon-test.log').write_text(weapon_output)
    if (weapon_result.returncode or 'SUPERWEAPON_AUDIT_OK' not in weapon_output or
            'ERROR:' in weapon_output or 'SCRIPT ERROR:' in weapon_output):
        raise SystemExit(f'Extracted application superweapon audit failed: {weapon_output[-4000:]}')
    print(next(line for line in weapon_output.splitlines() if line.startswith('SUPERWEAPON_AUDIT_OK')))
    air_result = run_game([*launch,
                                  '--headless', '--', '--strike-air-audit'],
                                 cwd=temporary, capture_output=True, text=True, timeout=900)
    air_output = air_result.stdout + air_result.stderr
    (root / '.build-cache/archive-strike-air-test.log').write_text(air_output)
    if (air_result.returncode or 'STRIKE_AIR_AUDIT_OK' not in air_output or
            'ERROR:' in air_output or 'SCRIPT ERROR:' in air_output):
        raise SystemExit(f'Extracted application strike air audit failed: {air_output[-4000:]}')
    print(next(line for line in air_output.splitlines() if line.startswith('STRIKE_AIR_AUDIT_OK')))
    music_result = run_game([*launch,
                                   '--headless', '--', '--music-audit'],
                                  cwd=temporary, capture_output=True, text=True, timeout=900)
    music_output = music_result.stdout + music_result.stderr
    (root / '.build-cache/archive-music-test.log').write_text(music_output)
    if (music_result.returncode or 'MUSIC_AUDIT_OK:' not in music_output or
            'ERROR:' in music_output or 'SCRIPT ERROR:' in music_output or
            'ObjectDB instances were leaked' in music_output):
        raise SystemExit(f'Extracted music audit failed: {music_output[-4000:]}')
    print('ARCHIVE_MUSIC_OK: stereo score, volume, mute, warning ducking, combat/pause transitions and clean shutdown')

    # Exercise immediate exit while streams are still being registered/mixed.
    # A settled UI run alone misses this startup/shutdown race.
    for attempt in range(3):
        quit_result = run_game([*launch,
                                      '--headless', '--verbose', '--', '--quit-flow-audit'],
                                     cwd=temporary, capture_output=True, text=True, timeout=300)
        quit_output = quit_result.stdout + quit_result.stderr
        (root / f'.build-cache/archive-quit-{attempt}.log').write_text(quit_output)
        if (quit_result.returncode or 'QUIT_CONFIRM_SENT' not in quit_output or
                any(marker in quit_output for marker in ('ERROR:', 'SCRIPT ERROR:',
                                                         'ObjectDB instances were leaked'))):
            raise SystemExit(f'Immediate audio shutdown failed: {quit_output[-4000:]}')
    print('ARCHIVE_QUIT_OK: three immediate startup/confirmed-exit runs; no retained audio objects')

    # Every map x faction case, split across parallel headless processes: the 46-map catalog is 138 cases,
    # over an hour in one process. The packaged app reports its own catalog size, so a new battlefield
    # cannot silently drop out of coverage; the union of the ranges must be exactly every case.
    count_result = run_game([*launch, '--headless', '--', '--tutorial-flow-audit'], cwd=temporary,
                            capture_output=True, text=True, timeout=300,
                            env={**game_environment, 'RS_TUTORIAL_MAP_RANGE': 'count'})
    declared = re.search(r'^TUTORIAL_MAP_COUNT (\d+)', count_result.stdout + count_result.stderr, re.MULTILINE)
    if not declared:
        raise SystemExit('Extracted application did not report its map catalog: ' + (count_result.stdout + count_result.stderr)[-2000:])
    map_count = int(declared.group(1))
    workers = 4
    bounds = [map_count * k // workers for k in range(workers + 1)]
    processes = []
    for k in range(workers):
        log = open(root / f'.build-cache/archive-training-test-{k}.log', 'w')
        processes.append((subprocess.Popen([*launch, '--headless', '--', '--tutorial-flow-audit'], cwd=temporary,
                                           stdout=log, stderr=subprocess.STDOUT,
                                           env={**game_environment, 'RS_TUTORIAL_MAP_RANGE': f'{bounds[k]}:{bounds[k + 1]}'}), log))
    failures = []
    for k, (process, log) in enumerate(processes):
        try:
            process.wait(timeout=3600)
        except subprocess.TimeoutExpired:
            process.kill(); process.wait(); failures.append(f'range {bounds[k]}:{bounds[k + 1]} timed out')
        log.close()
        if process.returncode:
            failures.append(f'range {bounds[k]}:{bounds[k + 1]} exited {process.returncode}')
    training_output = ''.join((root / f'.build-cache/archive-training-test-{k}.log').read_text() for k in range(workers))
    (root / '.build-cache/archive-training-test.log').write_text(training_output)
    cases = re.findall(r'^TUTORIAL_FLOW_CASE_OK map=(\d+) faction=(Bastion|Veil|Resonance) ', training_output, re.MULTILINE)
    expected_factions = ('Bastion', 'Veil', 'Resonance')
    expected_cases = {(str(index), faction) for index in range(map_count) for faction in expected_factions}
    if (failures or training_output.count('TUTORIAL_FLOW_OK:') != workers or
            'ERROR:' in training_output or 'SCRIPT ERROR:' in training_output or
            len(cases) != len(expected_cases) or set(cases) != expected_cases):
        raise SystemExit(f'Extracted application training audit failed: {failures} {training_output[-4000:]}')
    print(f'ARCHIVE_TRAINING_OK: all {len(cases)} map/faction cases complete paid economy and command tutorial')
    naval_result = run_game([*launch,
                                   '--headless', '--', '--naval-training-audit'],
                                  cwd=temporary, capture_output=True, text=True, timeout=900)
    naval_output = naval_result.stdout + naval_result.stderr
    (root / '.build-cache/archive-naval-training-test.log').write_text(naval_output)
    if (naval_result.returncode or 'ERROR:' in naval_output or 'SCRIPT ERROR:' in naval_output or
            'OLLAMA_REQUEST' in naval_output or
            any(marker not in naval_output for marker in ('NAVAL_TRAINING_OK:', 'NAVAL_GRADUATION_OK:', 'NAVAL_TRAINING_LIFECYCLE_OK:'))):
        raise SystemExit(f'Extracted application naval training audit failed: {naval_output[-4000:]}')
    print('ARCHIVE_NAVAL_TRAINING_OK: combat, paid service, retry and same-map rules-only graduation')
    if arguments.native:
        captures = pathlib.Path(temporary) / 'native-captures'
        native_result = run_game([*launch,
                                        '--', '--camera-render-audit', '--drone-detail-render',
                                        '--native-resolution', f'--capture-dir={captures}'],
                                       cwd=temporary, capture_output=True, text=True, timeout=900)
        native_output = native_result.stdout + native_result.stderr
        (root / '.build-cache/archive-native-drone.log').write_text(native_output)
        image = captures / 'drone-detail.png'
        if (native_result.returncode or 'ERROR:' in native_output or 'SCRIPT ERROR:' in native_output or
                'DRONE_CACHE_FALLBACK' in native_output or not image.is_file() or
                any(marker not in native_output for marker in ('DRONE_BODY_CACHE_READY', 'DRONE_INPUT_OK', 'DRONE_DETAIL_OK', 'NATIVE_PIXELS'))):
            raise SystemExit(f'Extracted native drone audit failed: {native_output[-4000:]}')
        shutil.copyfile(image, root / '.build-cache/archive-native-drone.png')
        subprocess.run(['/usr/bin/codesign', '--verify', '--deep', '--strict', str(app)], check=True)
        print('ARCHIVE_NATIVE_DRONE_OK: cache initialized, rotor selection and orders at three zooms, max-zoom capture; bundle signature intact')
        direct_result = run_game([*launch,
                                        '--', '--camera-render-audit', '--drone-detail-render',
                                        '--native-resolution', '--direct-drone-bodies', f'--capture-dir={captures / "direct"}'],
                                       cwd=temporary, capture_output=True, text=True, timeout=900)
        direct_output = direct_result.stdout + direct_result.stderr
        (root / '.build-cache/archive-native-drone-direct.log').write_text(direct_output)
        direct_image = captures / 'direct' / 'drone-detail.png'
        if (direct_result.returncode or 'ERROR:' in direct_output or 'SCRIPT ERROR:' in direct_output or
                'DRONE_BODY_CACHE_READY' in direct_output or not direct_image.is_file() or
                any(marker not in direct_output for marker in ('DRONE_INPUT_OK', 'DRONE_DETAIL_OK', 'cachedDraws=0', 'NATIVE_PIXELS'))):
            raise SystemExit(f'Extracted direct-drone audit failed: {direct_output[-4000:]}')
        shutil.copyfile(direct_image, root / '.build-cache/archive-native-drone-direct.png')
        subprocess.run(['/usr/bin/codesign', '--verify', '--deep', '--strict', str(app)], check=True)
        print('ARCHIVE_NATIVE_DIRECT_OK: uncached bodies, three-zoom selection/orders and max-zoom capture; bundle signature intact')
        # Match RotationRenderAudit's roster: every current mobile role plus four procedural defenses.
        # A literal 15 became stale when Skyhammer, Marauder and Lifter were added.
        # Accept the array initializer and the collection-expression form the roster uses now.
        troops = re.search(r'\bTroops\s*=\s*[\[{]([^\]}]+)[\]}]', (root / 'Scripts/Core/Content.cs').read_text())
        if troops is None:
            raise SystemExit('Cannot determine the current mobile roster for rotation verification')
        expected_roles = len(re.findall(r'Kind\.\w+', troops.group(1))) + 4
        for mode, extra in [('cached', []), ('direct', ['--direct-drone-bodies'])]:
            rotation_captures = captures / f'rotation-{mode}'
            rotation_result = run_game([*launch,
                                              '--', '--camera-render-audit', '--rotation-render-audit',
                                              '--native-resolution', f'--capture-dir={rotation_captures}', *extra],
                                             cwd=temporary, capture_output=True, text=True, timeout=900)
            rotation_output = rotation_result.stdout + rotation_result.stderr
            (root / f'.build-cache/archive-rotation-{mode}.log').write_text(rotation_output)
            marker = f'ROTATION_RENDER_OK roles={expected_roles} teams=2 headings=360 criticalViews=240'
            if (rotation_result.returncode or marker not in rotation_output or
                    'ERROR:' in rotation_output or 'SCRIPT ERROR:' in rotation_output or
                    'ObjectDB instances were leaked' in rotation_output):
                raise SystemExit(f'Extracted {mode} rotation audit failed: {rotation_output[-4000:]}')
            for frame in ('rotation-zero.png', 'rotation-diagonal.png'):
                shutil.copyfile(rotation_captures / frame, root / f'.build-cache/archive-{mode}-{frame}')
            print(f'ARCHIVE_ROTATION_OK: {mode} rendering, {expected_roles} roles, two teams, 360 headings and 240 critical views')
        # The map preview audit is the current equivalent of the removed "map briefing" render pass: it
        # opens the picker over the home screen for every battlefield and captures each preview.
        picker_captures = captures / 'picker'
        picker_result = run_game([*launch,
                                        '--', '--camera-render-audit', '--map-picker-render',
                                        '--native-resolution', f'--capture-dir={picker_captures}'],
                                       cwd=temporary, capture_output=True, text=True, timeout=900)
        picker_output = picker_result.stdout + picker_result.stderr
        (root / '.build-cache/archive-map-picker.log').write_text(picker_output)
        picker_marker = re.search(r'^MAP_PICKER_OK (\d+) actual maps', picker_output, re.MULTILINE)
        expected_previews = int(picker_marker.group(1)) if picker_marker else 0
        # The picker also writes height-mode and 1920px language captures. Count only the
        # numbered base previews; otherwise adding review views makes this gate fail despite
        # every battlefield being present in the packaged app.
        captured = sorted((image for image in picker_captures.glob('map-picker-*.png')
                           if re.fullmatch(r'map-picker-\d+\.png', image.name)),
                          key=lambda image: int(image.stem.removeprefix('map-picker-'))) if picker_captures.is_dir() else []
        captured_ids = {int(image.stem.removeprefix('map-picker-')) for image in captured}
        if (picker_result.returncode or picker_marker is None or expected_previews < 6 or
                captured_ids != set(range(expected_previews)) or
                any(marker in picker_output for marker in ('ERROR:', 'SCRIPT ERROR:', 'ObjectDB instances were leaked'))):
            raise SystemExit(f'Native map preview audit failed: {picker_output[-4000:]}')
        for index, image in enumerate(captured):
            shutil.copyfile(image, root / f'.build-cache/archive-map-picker-{index}.png')
        print(f'ARCHIVE_MAP_PICKER_OK: {expected_previews} battlefield previews, native rendering, confirm applies and cancel closes')
        subprocess.run(['/usr/bin/codesign', '--verify', '--deep', '--strict', str(app)], check=True)

print('ARCHIVE_OK: checksum, CRC, required files, signature, standalone checks')
