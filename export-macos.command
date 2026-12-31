#!/bin/bash
# export-macos.command — 导出 macOS 应用并记录构建身份。
# 学习与使用：先读参数和构建配置；会更新 dist，发布步骤见 docs/RELEASE.md。
# 相关指南：CONTRIBUTING.md、tools/README.md。

set -euo pipefail
# These are local test packages; production ExportRelease excludes diagnostics by default.
export EnableDiagnostics=true
cd "$(dirname "$0")"
ra7_engine="${RA7_GODOT_ENGINE:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
if [[ ! -x "$ra7_engine" ]]; then
  echo "Set RA7_GODOT_ENGINE to the Godot 4.7.2 .NET executable."
  exit 1
fi
ra7_version="$("$ra7_engine" --version)"
if [[ "$ra7_version" != 4.7.2.stable.mono.* ]]; then
  echo "This export requires Godot 4.7.2 .NET. Found: $ra7_version"
  exit 1
fi
mkdir -p .build-cache dist
touch .build-cache/.gdignore dist/.gdignore
if [[ ! -f .build-cache/macos.zip ]]; then
  if [[ $# -ne 1 ]]; then
    echo "First run: pass the official Godot 4.7.2 .NET export_templates.tpz archive as argument."
    exit 1
  fi
  python3 - "$1" <<'PY'
import pathlib, shutil, sys, zipfile
with zipfile.ZipFile(sys.argv[1]) as archive:
    if archive.read('templates/version.txt').decode().strip()!='4.7.2.stable.mono':
        raise SystemExit('Wrong export template version.')
    matches=[p for p in archive.namelist() if p.endswith('/macos.zip') or p=='macos.zip']
    if len(matches)!=1:
        raise SystemExit('Expected exactly one macOS export template in archive.')
    with archive.open(matches[0]) as source, open('.build-cache/macos.zip','wb') as target:
        shutil.copyfileobj(source,target)
PY
fi
# Import may create source-side .uid files; settle them before capturing inputs.
# The local playtest preset exports arm64 only, so the package carries one copy of each GPU-compressed texture.
# The official template is universal; derive an arm64 template from it with lipo (same binaries, thinned).
if [[ ! -f .build-cache/macos-arm64.zip || .build-cache/macos.zip -nt .build-cache/macos-arm64.zip ]]; then
  python3 - <<'PY_ARM64'
import pathlib, shutil, subprocess, tempfile, zipfile
source = pathlib.Path('.build-cache/macos.zip')
target = pathlib.Path('.build-cache/macos-arm64.zip')
with tempfile.TemporaryDirectory(prefix='ra7-template-') as temporary:
    root = pathlib.Path(temporary)
    with zipfile.ZipFile(source) as archive:
        archive.extractall(root)
    macos = root / 'macos_template.app/Contents/MacOS'
    for flavour in ('debug', 'release'):
        universal = macos / f'godot_macos_{flavour}.universal'
        subprocess.run(['/usr/bin/lipo', str(universal), '-thin', 'arm64', '-output', str(macos / f'godot_macos_{flavour}.arm64')], check=True)
    partial = target.with_suffix('.partial')
    with zipfile.ZipFile(partial, 'w', zipfile.ZIP_DEFLATED) as archive:
        for path in sorted(root.rglob('*')):
            if path.is_file():
                info = zipfile.ZipInfo.from_file(path, path.relative_to(root).as_posix())
                info.compress_type = zipfile.ZIP_DEFLATED
                archive.writestr(info, path.read_bytes())
    partial.replace(target)
print('Derived arm64 export template from the universal template')
PY_ARM64
fi
"$ra7_engine" --headless --path . --editor --import
# Compressed atlases pick through shipped one-bit masks; refuse to export with missing or stale ones.
python3 tools/build_pick_masks.py --check
python3 tools/build_identity.py begin
dotnet build --nologo
"$ra7_engine" --headless --path . --export-release 'macOS Local Test' 'dist/Orbifract.app' > .build-cache/export.log 2>&1
python3 - <<'PY_CHECK'
import pathlib, plistlib, subprocess, tempfile
log=pathlib.Path('.build-cache/export.log').read_text()
if 'ERROR:' in log:
    print(log[-10000:])
    raise SystemExit('Godot reported export errors; no package produced.')
app=pathlib.Path('dist/Orbifract.app').resolve()
if not list(app.rglob('RA7.dll')):
    raise SystemExit('Export did not contain the game assembly.')
with (app/'Contents/Info.plist').open('rb') as stream:
    executable=plistlib.load(stream)['CFBundleExecutable']
# The expanded participant suite can exceed one minute on this machine.
result=subprocess.run([str(app/'Contents/MacOS'/executable),'--headless','--','--self-test'],cwd=tempfile.gettempdir(),capture_output=True,text=True,timeout=300)
pathlib.Path('.build-cache/export-self-test.log').write_text(result.stdout+result.stderr)
if result.returncode or 'TESTS_OK' not in result.stdout or 'ERROR:' in result.stdout+result.stderr:
    print(result.stdout[-5000:]+result.stderr[-5000:])
    raise SystemExit(f'Exported game failed its standalone self-test (exit {result.returncode}).')
print(result.stdout.splitlines()[-1])
PY_CHECK
/usr/bin/codesign --verify --deep --strict 'dist/Orbifract.app'
python3 tools/build_identity.py seal
python3 tools/package_macos.py
echo 'Local build ready in dist. This is not a notarized public release.'
