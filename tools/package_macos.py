# package_macos.py — 打包已经验证的本地 macOS 导出和声明文件。
# 学习与使用：先读参数和构建身份检查；会生成归档，导出、签名和发布各有独立入口。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Package a verified local export with notices; does not sign or publish it."""
import datetime
import hashlib
import json
import os
import pathlib
import plistlib
import shutil
import subprocess
import sys
import tempfile

from build_identity import verified_identity

root = pathlib.Path(__file__).resolve().parents[1]
subprocess.run([sys.executable, str(root / 'tools/verify_asset_inventory.py'), '--release'], check=True)
app = root / 'dist/RelaySunder.app'
archive = root / 'dist/RelaySunder-macOS-local.zip'
identity = verified_identity(app)
with (app / 'Contents/Info.plist').open('rb') as source:
    info = plistlib.load(source)
packages = pathlib.Path(os.environ.get('NUGET_PACKAGES', str(pathlib.Path.home() / '.nuget/packages')))
with tempfile.TemporaryDirectory(prefix='package-', dir=root / '.build-cache') as temporary:
    stage = pathlib.Path(temporary) / 'RelaySunderLocal'
    stage.mkdir()
    subprocess.run(['/usr/bin/ditto', str(app), str(stage / app.name)], check=True)
    verified_identity(stage / app.name)
    # Players read READ_ME.md first: install, the first-launch Gatekeeper step and how to report a problem. The
    # developer build guide (docs/LOCAL_BUILD.md) stays in the repository.
    shutil.copy(root / 'docs/PLAYER_README.md', stage / 'READ_ME.md')
    # The experimental local opponent downloads its own Python runtime and
    # checkpoint on first use; ship only the small launcher and bridge code.
    shutil.copy(root / 'run-laya-macos.command', stage / 'run-laya-macos.command')
    (stage / 'tools').mkdir()
    shutil.copy(root / 'tools/laya_server.py', stage / 'tools/laya_server.py')
    shutil.copy(root / 'docs/LAYA_LOCAL.md', stage / 'LAYA_LOCAL.md')
    # The notes for exactly this version; a missing file stops packaging rather than shipping stale notes.
    shutil.copy(root / f"docs/RELEASE_NOTES_{info['CFBundleShortVersionString']}.md", stage / 'RELEASE_NOTES.md')
    notices = stage / 'Licenses'
    shutil.copytree(root / 'docs/licenses', notices)
    for name in ('LICENSE', 'THIRD_PARTY.md'):
        shutil.copy(root / name, stage / name)
    versions = {}
    # The local playtest build is Apple silicon only (arm64, one copy of each compressed texture); a universal
    # export also carries x86_64, and each bundled runtime ships its own notices.
    for architecture in ('arm64', 'x86_64'):
        runtime = app / f'Contents/Resources/data_RS_macos_{architecture}/RS.runtimeconfig.json'
        if architecture != 'arm64' and not runtime.exists():
            continue
        data = json.loads(runtime.read_text())
        version = next(f['version'] for f in data['runtimeOptions']['includedFrameworks'] if f['name'] == 'Microsoft.NETCore.App')
        versions[architecture] = version
        rid = 'osx-arm64' if architecture == 'arm64' else 'osx-x64'
        source = packages / f'microsoft.netcore.app.runtime.{rid}' / version
        for name in ('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT'):
            shutil.copy(source / name, notices / f'dotnet-{architecture}-{name}')
    inventory = json.loads((root / 'docs/licenses/ASSET_INVENTORY.json').read_text())
    manifest = {
        'placeholder_assets': sum(1 for record in inventory['assets'] if record.get('origin') == 'third-party-placeholder'),
        'version': info['CFBundleShortVersionString'],
        'bundle_identifier': info['CFBundleIdentifier'],
        'packaged_utc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
        **identity,
        'engine': 'Godot 4.7.2 .NET',
        'runtime_versions': versions,
        'signing': 'local ad-hoc; not notarized',
        'status': 'development test build; release gates incomplete',
        'godot_notices_source': 'https://github.com/godotengine/godot/tree/4.7.2-stable',
    }
    (stage / 'BUILD.json').write_text(json.dumps(manifest, indent=2) + '\n')
    subprocess.run(['/usr/bin/ditto', '-c', '-k', '--sequesterRsrc', '--keepParent', str(stage), str(archive)], check=True)
    shutil.copy(stage / 'BUILD.json', root / 'dist/BUILD.json')
    shutil.copy(stage / 'READ_ME.md', root / 'dist/READ_ME.md')
sha = hashlib.sha256()
with archive.open('rb') as stream:
    for chunk in iter(lambda: stream.read(1024 * 1024), b''):
        sha.update(chunk)
(root / 'dist/SHA256SUMS.txt').write_text(f'{sha.hexdigest()}  {archive.name}\n')
print(f'Packaged {archive.name} with runtime notices and BUILD.json')
