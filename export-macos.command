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
"$ra7_engine" --headless --path . --editor --import
python3 tools/build_identity.py begin
dotnet build --nologo
"$ra7_engine" --headless --path . --export-release 'macOS Local Test' 'dist/Orbiraze.app' > .build-cache/export.log 2>&1
python3 - <<'PY_CHECK'
import pathlib, plistlib, subprocess, tempfile
log=pathlib.Path('.build-cache/export.log').read_text()
if 'ERROR:' in log:
    print(log[-10000:])
    raise SystemExit('Godot reported export errors; no package produced.')
app=pathlib.Path('dist/Orbiraze.app').resolve()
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
/usr/bin/codesign --verify --deep --strict 'dist/Orbiraze.app'
python3 tools/build_identity.py seal
python3 tools/package_macos.py
echo 'Local build ready in dist. This is not a notarized public release.'
