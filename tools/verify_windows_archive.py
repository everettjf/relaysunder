# verify_windows_archive.py — 在导出目录外核对 Windows 归档字节。
# 学习与使用：先读参数和解压验证；不会运行 Windows 二进制。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Verify Windows package bytes outside the build folder; does not run Windows code."""
import hashlib, json, pathlib, stat, struct, tempfile, zipfile
root=pathlib.Path(__file__).resolve().parents[1]
archive=root/'dist/RelaySunder-Windows-x64-local.zip'
expected=(root/'dist/SHA256SUMS-Windows.txt').read_text().split()[0]
with archive.open('rb') as source:
    if hashlib.file_digest(source,'sha256').hexdigest()!=expected:raise SystemExit('Windows archive checksum mismatch')
with tempfile.TemporaryDirectory(prefix='relaysunder-windows-verify-') as temporary:
    with zipfile.ZipFile(archive) as package:
        names=package.namelist()
        if len(names)!=len(set(names)):raise SystemExit('Duplicate archive member')
        for member in package.infolist():
            p=pathlib.PurePosixPath(member.filename)
            if p.is_absolute() or '..' in p.parts or '\\' in member.filename or ':' in member.filename or stat.S_ISLNK(member.external_attr>>16):raise SystemExit('Unsafe archive member')
        if package.testzip() is not None:raise SystemExit('Windows archive CRC failed')
        package.extractall(temporary)
    stage=pathlib.Path(temporary)/'RelaySunderWindows'
    data=stage/'data_RS_windows_x86_64'
    for path in (stage/'RelaySunder.exe',stage/'RelaySunder.pck',stage/'READ_ME.md',stage/'verify_windows_runtime.ps1',stage/'Licenses/Godot-LICENSE.txt',stage/'Licenses/dotnet-win-x64-LICENSE.TXT',stage/'Licenses/dotnet-win-x64-THIRD-PARTY-NOTICES.TXT',data/'RS.dll',data/'coreclr.dll',data/'hostfxr.dll'):
        if not path.is_file() or path.stat().st_size==0:raise SystemExit(f'Missing package file: {path.name}')
    for path in (stage/'RelaySunder.exe',data/'coreclr.dll'):
        blob=path.read_bytes();offset=struct.unpack_from('<I',blob,0x3c)[0]
        if blob[:2]!=b'MZ' or blob[offset:offset+4]!=b'PE\0\0' or struct.unpack_from('<H',blob,offset+4)[0]!=0x8664:raise SystemExit('Expected x64 PE binary')
    for name in ('LICENSE', 'THIRD_PARTY.md'):
        notice = stage / 'Licenses' / name
        if not notice.is_file() or notice.read_bytes() != (root / name).read_bytes():
            raise SystemExit(f'Missing or stale license notice: {name}')
    build=json.loads((stage/'BUILD.json').read_text())
    frameworks=json.loads((data/'RS.runtimeconfig.json').read_text())['runtimeOptions']['includedFrameworks']
    if not any(f['name']=='Microsoft.NETCore.App' and f['version']==build['runtime'] for f in frameworks):raise SystemExit('Runtime version mismatch')
    if (stage/'verify_windows_runtime.ps1').read_bytes()!=(root/'tools/verify_windows_runtime.ps1').read_bytes():raise SystemExit('Stale Windows diagnostic script')
print('WINDOWS_ARCHIVE_OK: independent extraction, checksum, CRC, safe members, x64 PE, runtime metadata and notices; Windows execution NOT tested')
