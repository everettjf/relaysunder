# build_identity.py — 把导出绑定到构建前源码快照与实际应用字节。
# 学习与使用：先读 source_snapshot 和 app_snapshot，再读 verified_identity；导出与打包流程用它验证身份。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Bind a macOS export to its pre-build source snapshot and exact app contents."""
import argparse
import datetime
import hashlib
import json
import pathlib
import subprocess

ROOT = pathlib.Path(__file__).resolve().parents[1]
IDENTITY = ROOT / '.build-cache/export-identity.json'


def digest(path):
    sha = hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b''):
            sha.update(chunk)
    return sha.hexdigest()


# 记录受版本控制及未忽略文件的内容身份；同时保留 revision 和 dirty，不能只用提交号识别构建输入。
def source_snapshot(root):
    def git(*args):
        return subprocess.check_output(['git', *args], cwd=root)
    paths = sorted(set(git('ls-files', '-z', '--cached', '--others', '--exclude-standard').split(b'\0')) - {b''})
    files = {}
    for raw in paths:
        name = raw.decode('utf-8')
        path = root / name
        files[name] = ('symlink:' + str(path.readlink()) if path.is_symlink()
                       else digest(path) if path.is_file() else 'deleted')
    return {
        'revision': git('rev-parse', 'HEAD').decode().strip(),
        'dirty': bool(git('status', '--porcelain', '--untracked-files=all')),
        'files_sha256': hashlib.sha256(json.dumps(files, sort_keys=True).encode()).hexdigest(),
        'file_count': len(files),
    }


# 逐文件记录应用包内容和符号链接目标；空包拒绝作为有效导出。
def app_snapshot(app):
    files = {}
    for path in sorted(app.rglob('*')):
        if path.is_symlink():
            files[str(path.relative_to(app))] = 'symlink:' + str(path.readlink())
        elif path.is_file():
            files[str(path.relative_to(app))] = digest(path)
    if not files:
        raise ValueError('Export app is empty or missing')
    return files


# 把实际应用字节与已封存身份比较；不一致时要求重新导出，不能靠更新说明绕过。
def verified_identity(app):
    identity = json.loads(IDENTITY.read_text())
    if identity.get('app_files') != app_snapshot(app):
        raise ValueError('Export identity does not match app; rerun export-macos.command')
    return identity


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=('begin', 'seal'))
    args = parser.parse_args()
    if args.action == 'begin':
        data = {'source': source_snapshot(ROOT), 'build_started_utc': datetime.datetime.now(datetime.timezone.utc).isoformat()}
    else:
        data = json.loads(IDENTITY.read_text())
        if data['source'] != source_snapshot(ROOT):
            raise SystemExit('Source changed during export; rerun from a stable worktree')
        data['app_files'] = app_snapshot(ROOT / 'dist/RelaySunder.app')
        data['build_finished_utc'] = datetime.datetime.now(datetime.timezone.utc).isoformat()
    IDENTITY.write_text(json.dumps(data, indent=2) + '\n')


if __name__ == '__main__':
    main()


def project_version(root=None):
    """The game version from project.godot (application/config/version), which every package tool uses."""
    import pathlib, re
    root = pathlib.Path(root or pathlib.Path(__file__).resolve().parents[1])
    match = re.search(r'^config/version="([0-9]+(?:\.[0-9]+){2})"', (root / 'project.godot').read_text(encoding='utf-8'), re.M)
    if not match:
        raise SystemExit('project.godot has no application/config/version')
    return match.group(1)
