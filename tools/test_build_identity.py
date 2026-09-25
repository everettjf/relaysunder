# test_build_identity.py — 回归检查导出身份与文件字节一致性。
# 学习与使用：先读 BuildIdentityTests；通过 unittest 运行，不需要实际发布应用。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

import json
import pathlib
import subprocess
import tempfile
import unittest
from unittest.mock import patch

import build_identity as identity


class BuildIdentityTests(unittest.TestCase):
    def test_source_content_and_untracked_changes_are_detected(self):
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            def git(*args):
                subprocess.run(['git', *args], cwd=root, check=True, capture_output=True)
            git('init')
            git('config', 'user.email', 'test@example.invalid')
            git('config', 'user.name', 'Test')
            (root / 'game.cs').write_text('initial')
            git('add', '.')
            git('commit', '-m', 'initial')
            original = identity.source_snapshot(root)
            self.assertFalse(original['dirty'])
            (root / 'game.cs').write_text('changed')
            changed = identity.source_snapshot(root)
            self.assertTrue(changed['dirty'])
            self.assertNotEqual(original['files_sha256'], changed['files_sha256'])
            (root / 'new.cs').write_text('new')
            self.assertNotEqual(changed['files_sha256'], identity.source_snapshot(root)['files_sha256'])

    def test_stale_or_modified_app_is_rejected(self):
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            app = root / 'Game.app'
            app.mkdir()
            binary = app / 'game.dll'
            binary.write_bytes(b'original')
            manifest = root / 'identity.json'
            manifest.write_text(json.dumps({'app_files': identity.app_snapshot(app)}))
            with patch.object(identity, 'IDENTITY', manifest):
                identity.verified_identity(app)
                binary.write_bytes(b'stale')
                with self.assertRaises(ValueError):
                    identity.verified_identity(app)


if __name__ == '__main__':
    unittest.main()
