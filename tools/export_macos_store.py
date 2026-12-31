# export_macos_store.py — 在隔离源码副本中导出沙盒测试 app 或正式商店 pkg。
# 学习顺序：export_presets.cfg → main → docs/MAC_APP_STORE.md。
# 只执行本地导出/所选签名，不上传；默认 ad-hoc 沙盒测试。正式模式要求显式提供商店身份。
"""Export a sandboxed macOS candidate without mutating project export settings."""
import argparse
import configparser
import hashlib
import json
import os
import pathlib
import platform
import re
import shutil
import sys
import subprocess
import tempfile

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from build_identity import project_version

ROOT = pathlib.Path(__file__).resolve().parents[1]

def run(command, cwd, env, log):
    result = subprocess.run([str(p) for p in command], cwd=cwd, env=env, capture_output=True, text=True)
    log.write(result.stdout + result.stderr)
    log.flush()
    if result.returncode or 'ERROR:' in result.stdout + result.stderr:
        raise RuntimeError(f'Command failed; inspect {log.name}: {command[0]}')
    return result.stdout

def preset_text(source, args, template):
    config = configparser.RawConfigParser(strict=True)
    config.optionxform = str
    config.read_string(source)
    preset = dict(config['preset.2'])
    options = dict(config['preset.2.options'])
    preset['name'] = '"Store Candidate"'
    preset['include_filter'] = preset['include_filter'][:-1] + ',Licenses/*"'
    preset['exclude_filter'] = '"Scripts/Diagnostics/DiagnosticHost.tscn,docs/*,dist/*,.build-cache/*,tools/*,tests/*,*.command,*.md,*.ps1,*.cmd"'
    options.update({
        'custom_template/debug': json.dumps(str(template)),
        'custom_template/release': json.dumps(str(template)),
        'application/bundle_identifier': json.dumps(args.bundle_id),
        'application/version': json.dumps(args.build_version),
        'application/short_version': json.dumps(args.version),
    })
    if args.store:
        options.update({'codesign/identity': json.dumps(args.identity),
                        'codesign/installer_identity': json.dumps(args.installer_identity),
                        'codesign/apple_team_id': json.dumps(args.team_id),
                        'codesign/provisioning_profile': json.dumps(str(args.profile.resolve()))})
    else:
        options.update({'export/distribution_type': '0', 'codesign/identity': '"-"',
                        'codesign/entitlements/disable_library_validation': 'true'})
    return '[preset.0]\n' + '\n'.join(f'{k}={v}' for k, v in preset.items()) + '\n\n[preset.0.options]\n' + '\n'.join(f'{k}={v}' for k, v in options.items()) + '\n'

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--store', action='store_true', help='Create a signed App Store pkg; requires all signing inputs')
    p.add_argument('--diagnostics', action='store_true', help='Include sandbox audit in local candidate only')
    p.add_argument('--bundle-id', default='local.rs.relaysunder.storetest')
    p.add_argument('--team-id', default='')
    p.add_argument('--identity', default='')
    p.add_argument('--installer-identity', default='')
    p.add_argument('--profile', type=pathlib.Path)
    p.add_argument('--version', default=project_version())
    p.add_argument('--build-version', default='1')
    p.add_argument('--godot', default=os.environ.get('RS_GODOT', '/Applications/Godot_mono.app/Contents/MacOS/Godot'))
    args = p.parse_args()
    if platform.system() != 'Darwin':
        p.error('Run this export on macOS with Xcode command-line tools installed.')
    if not re.fullmatch(r'[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)+', args.bundle_id):
        p.error('Invalid bundle identifier')
    if not all(re.fullmatch(r'\d+(?:\.\d+){0,2}', v) for v in (args.version, args.build_version)):
        p.error('Versions must contain one to three numeric components')
    if args.store:
        if args.diagnostics or args.bundle_id.startswith(('local.', 'com.example.')) or not re.fullmatch('[A-Z0-9]{10}', args.team_id) or not args.profile or not args.profile.is_file() or not args.identity or args.identity == '-' or not args.installer_identity:
            p.error('Store export needs a registered bundle ID, team ID, app/installer identities and profile; diagnostics are forbidden.')
    template = ROOT / '.build-cache/macos.zip'
    if not template.is_file():
        p.error('Missing .build-cache/macos.zip; prepare the official Godot 4.7.2 .NET macOS export template first (docs/MAC_APP_STORE.md).')
    output = ROOT / 'dist/mac-app-store'
    output.mkdir(parents=True, exist_ok=True)
    log_path = output / ('store-export.log' if args.store else 'sandbox-export.log')
    # No developer shell variables or notarization settings are inherited by the export.
    env = {k: v for k, v in os.environ.items() if not k.startswith(('GODOT_MACOS_', 'EnableDiagnostics'))}
    env['EnableDiagnostics'] = 'true' if args.diagnostics else 'false'
    with log_path.open('w', encoding='utf-8') as log, tempfile.TemporaryDirectory(prefix='store-project-', dir=ROOT / '.build-cache') as temporary:
        stage = pathlib.Path(temporary)
        if args.store:
            run([sys.executable, ROOT / 'tools/verify_asset_inventory.py', '--release'], ROOT, env, log)
        notices = stage / 'Licenses'
        shutil.copytree(ROOT / 'docs/licenses', notices)
        for document in list(notices.glob('*.md')):
            document.rename(document.with_suffix('.txt'))
        shutil.copy2(ROOT / 'THIRD_PARTY.md', notices / 'THIRD_PARTY.txt')
        shutil.copy2(ROOT / 'LICENSE', notices / 'GAME_LICENSE.txt')
        packages = pathlib.Path(os.environ.get('NUGET_PACKAGES', str(pathlib.Path.home() / '.nuget/packages')))
        for architecture in ('arm64', 'x64'):
            packs = list((packages / ('microsoft.netcore.app.runtime.osx-' + architecture)).glob('8.*'))
            if not packs:
                raise RuntimeError('Missing .NET 8 macOS runtime notices; restore the osx-arm64 and osx-x64 runtime packs first.')
            for pack in packs:
                for name in ('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT'):
                    shutil.copy2(pack / name, notices / (architecture + '-' + pack.name + '-' + name))
        for directory in ('Assets', 'Scripts', 'localization'):
            shutil.copytree(ROOT / directory, stage / directory)
        for name in ('project.godot', 'Main.tscn', 'RS.csproj', 'RS.sln', 'NuGet.Config'):
            shutil.copy2(ROOT / name, stage / name)
        (stage / 'export_presets.cfg').write_text(preset_text((ROOT / 'export_presets.cfg').read_text(), args, template), encoding='utf-8')
        version = run([args.godot, '--version'], stage, env, log).strip()
        if not version.startswith('4.7.2.stable.mono.'):
            raise RuntimeError('Godot 4.7.2 .NET is required')
        run([args.godot, '--headless', '--path', stage, '--editor', '--import', '--quit'], stage, env, log)
        run(['dotnet', 'build', '--nologo', '-c', 'ExportRelease', '-p:EnableDiagnostics=' + env['EnableDiagnostics']], stage, env, log)
        product = stage / ('RelaySunder.pkg' if args.store else 'RelaySunder.app')
        run([args.godot, '--headless', '--path', stage, '--export-release', 'Store Candidate', product], stage, env, log)
        if args.store:
            run(['pkgutil', '--check-signature', product], stage, env, log)
        else:
            run(['codesign', '--verify', '--deep', '--strict', product], stage, env, log)
        target = output / product.name
        if target.is_dir(): shutil.rmtree(target)
        elif target.exists(): target.unlink()
        if product.is_dir(): shutil.copytree(product, target, symlinks=True)
        else: shutil.copy2(product, target)
        manifest = {'bundle_id': args.bundle_id, 'version': args.version, 'build_version': args.build_version,
                    'diagnostics': args.diagnostics, 'store_signed': args.store,
                    'source_commit': subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip(),
                    'source_dirty': bool(subprocess.check_output(['git', 'status', '--porcelain'], cwd=ROOT, text=True).strip()),
                    'source_sha256': hashlib.sha256(b''.join(p.read_bytes() for p in sorted((stage / 'Scripts').rglob('*.cs')))).hexdigest(),
                    'scope': 'Local export only; no upload or App Review acceptance.'}
        (output / (product.stem + ('-pkg' if args.store else '-app') + '.json')).write_text(json.dumps(manifest, indent=2) + '\n')
    print('STORE_PACKAGE_EXPORTED' if args.store else 'SANDBOX_APP_EXPORTED', target)

if __name__ == '__main__':
    main()
