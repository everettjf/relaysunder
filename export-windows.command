#!/bin/bash
# export-windows.command — 交叉导出 Windows 应用。
# 学习与使用：先读模板与构建配置检查；本机导出不能代替 Windows 运行验证。
# 相关指南：CONTRIBUTING.md、tools/README.md。

set -euo pipefail
# These are local test packages; production ExportRelease excludes diagnostics by default.
export EnableDiagnostics=true
cd "$(dirname "$0")"
ra7_engine="${RA7_GODOT_ENGINE:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
ra7_templates="${1:-.build-cache/godot-4.7.2-mono-templates.tpz}"
ra7_version="$("$ra7_engine" --version)"
[[ "$ra7_version" == 4.7.2.stable.mono.* ]] || { echo 'Requires Godot 4.7.2 .NET'; exit 1; }
mkdir -p .build-cache/windows dist
touch .build-cache/.gdignore dist/.gdignore
python3 - "$ra7_templates" <<'PY'
import pathlib,sys,zipfile
with zipfile.ZipFile(sys.argv[1]) as z:
    if z.read('templates/version.txt').decode().strip()!='4.7.2.stable.mono':
        raise SystemExit('Wrong template version')
    for kind in ('debug','release'):
        for suffix in ('','_console'):
            name=f'windows_{kind}_x86_64{suffix}.exe'
            pathlib.Path('.build-cache/windows',name).write_bytes(z.read('templates/'+name))
PY
dotnet build --nologo
"$ra7_engine" --headless --path . --editor --import
# Preserve the previous generated folder, then export into an empty directory.
python3 - <<'PY_STAGE'
import pathlib, uuid
output=pathlib.Path('dist/windows')
if output.is_symlink(): raise SystemExit('Refusing a symlink export directory')
if output.exists(): output.rename(pathlib.Path('.build-cache')/('windows-previous-'+uuid.uuid4().hex))
output.mkdir(parents=True)
PY_STAGE
"$ra7_engine" --headless --path . --export-release 'Windows Local Test' 'dist/windows/Orbifract.exe' > .build-cache/windows-export.log 2>&1
python3 - <<'PY'
import pathlib
log=pathlib.Path('.build-cache/windows-export.log').read_text()
if 'ERROR:' in log: raise SystemExit(log[-10000:])
if not pathlib.Path('dist/windows/Orbifract.exe').is_file(): raise SystemExit('Missing executable')
print('Windows export produced. Native Windows runtime validation still required.')
PY
python3 tools/package_windows.py
python3 tools/verify_windows_archive.py
