# package_windows.py — 打包 Windows 交叉导出的文件。
# 学习与使用：先读参数和文件清单；结构检查不能代替 Windows 机器上的运行验证。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Package cross-exported Windows files. Structural checks are not runtime validation."""
import datetime, hashlib, json, os, pathlib, shutil, struct, sys, zipfile
root=pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'tools'))
from build_identity import project_version
stage=root/'dist/windows'
data=stage/'data_RS_windows_x86_64'
for path in (stage/'RelaySunder.exe',stage/'RelaySunder.pck',data/'RS.dll',data/'coreclr.dll',data/'hostfxr.dll',data/'RS.runtimeconfig.json'):
    if not path.is_file() or path.stat().st_size==0: raise SystemExit(f'Missing export file: {path.name}')
for path in (stage/'RelaySunder.exe',data/'coreclr.dll'):
    blob=path.read_bytes()
    if blob[:2]!=b'MZ': raise SystemExit('Invalid PE executable')
    offset=struct.unpack_from('<I',blob,0x3c)[0]
    if blob[offset:offset+4]!=b'PE\0\0' or struct.unpack_from('<H',blob,offset+4)[0]!=0x8664: raise SystemExit('Expected x64 PE')
runtime=json.loads((data/'RS.runtimeconfig.json').read_text())
version=next(f['version'] for f in runtime['runtimeOptions']['includedFrameworks'] if f['name']=='Microsoft.NETCore.App')
packages=pathlib.Path(os.environ.get('NUGET_PACKAGES',str(pathlib.Path.home()/'.nuget/packages')))
notices=stage/'Licenses';shutil.copytree(root/'docs/licenses',notices,dirs_exist_ok=True)
for name in ('LICENSE', 'THIRD_PARTY.md'):
    shutil.copy(root / name, notices / name)
for name in ('LICENSE.TXT','THIRD-PARTY-NOTICES.TXT'):
    shutil.copy(packages/'microsoft.netcore.app.runtime.win-x64'/version/name,notices/('dotnet-win-x64-'+name))
shutil.copy(root/'docs/WINDOWS_BUILD.md',stage/'READ_ME.md')
shutil.copy(root/'tools/verify_windows_runtime.ps1',stage/'verify_windows_runtime.ps1')
(stage/'BUILD.json').write_text(json.dumps(dict(version=project_version(root),engine='Godot 4.7.2 .NET',architecture='windows-x64',runtime=version,built_utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),signing='unsigned',status='cross-exported development build; Windows runtime unverified'),indent=2)+'\n')
archive=root/'dist/RelaySunder-Windows-x64-local.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
    for path in sorted(stage.rglob('*')):
        if path.is_file():z.write(path,pathlib.Path('RelaySunderWindows')/path.relative_to(stage))
with zipfile.ZipFile(archive) as z:
    if z.testzip() is not None:raise SystemExit('ZIP CRC failure')
with archive.open('rb') as f:sha=hashlib.file_digest(f,'sha256').hexdigest()
(root/'dist/SHA256SUMS-Windows.txt').write_text(f'{sha}  {archive.name}\n')
print(f'WINDOWS_PACKAGE_STRUCTURE_OK: x64 PE, game data, .NET {version}, notices, ZIP CRC and SHA256; native Windows execution NOT tested')
