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
        data['app_files'] = app_snapshot(ROOT / 'dist/Signal Front.app')
        data['build_finished_utc'] = datetime.datetime.now(datetime.timezone.utc).isoformat()
    IDENTITY.write_text(json.dumps(data, indent=2) + '\n')


if __name__ == '__main__':
    main()
