# test_ci_text_encoding.py — 验证 CI 检查器在非 UTF-8 系统默认编码下仍正确读取仓库。
# 学习顺序：先读 legacy_locale，再看真实架构扫描和双语参数索引往返测试。
# 使用：python3 -m unittest discover -s tools -p 'test_*.py'；不依赖 Windows 或外部服务。

import contextlib
import io
from pathlib import Path
import runpy
import tempfile
import unittest
from unittest.mock import patch

import verify_docs


@contextlib.contextmanager
def legacy_locale():
    """Emulate pathlib's Windows-1252 fallback while honoring explicit encodings."""
    read_text, write_text = Path.read_text, Path.write_text

    def read(path, encoding=None, errors=None, **kwargs):
        return read_text(path, encoding=encoding or 'cp1252', errors=errors, **kwargs)

    def write(path, data, encoding=None, errors=None, **kwargs):
        return write_text(path, data, encoding=encoding or 'cp1252', errors=errors, **kwargs)

    with patch.object(Path, 'read_text', read), patch.object(Path, 'write_text', write):
        yield


class CiTextEncodingTests(unittest.TestCase):
    """Exercise checker behavior, including lossless Chinese index generation."""

    def test_architecture_checker_reads_real_utf8_sources(self):
        output = io.StringIO()
        with legacy_locale(), contextlib.redirect_stdout(output):
            runpy.run_path(str(Path(__file__).with_name('verify_architecture.py')))
        self.assertIn('ARCHITECTURE_OK', output.getvalue())

    def test_flag_description_order_is_platform_independent(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / 'docs').mkdir()
            flag = '--' + 'ordering-fixture'
            (root / 'docs/Z_FIRST.md').write_text(
                '`' + flag + '` first description wins.\n', encoding='utf-8')
            (root / 'docs/a_SECOND.md').write_text(
                '`' + flag + '` second description loses.\n', encoding='utf-8')
            with patch.object(Path, '__lt__', lambda left, right: str(left).lower() < str(right).lower()):
                descriptions = verify_docs.flag_descriptions(root)
            self.assertIn('first description wins', descriptions[flag])

    def test_bilingual_docs_and_index_roundtrip(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / 'Scripts').mkdir()
            (root / 'tools').mkdir()
            (root / 'docs').mkdir()
            flag = '--' + 'encoding-fixture'
            (root / 'Scripts/Example.cs').write_text(
                '// 学习入口：中文源码\nvar flag = "' + flag + '";\n', encoding='utf-8')
            (root / 'README.md').write_text(
                '# 指南\n`' + flag + '`：保留中文说明与标点。\n'
                '`.build-cache/jev-live-result.json` is generated at runtime.\n', encoding='utf-8')
            output = io.StringIO()
            # Run validation, generation and comparison with the same legacy default.
            for mode in (None, 'write', 'require'):
                args = ['verify_docs.py', '--root', directory]
                if mode:
                    args.append('--' + mode + '-flag-index')
                with legacy_locale(), patch('sys.argv', args), contextlib.redirect_stdout(output):
                    self.assertEqual(verify_docs.main(), 0)
            generated = (root / 'docs/DEVELOPER_FLAGS.md').read_text(encoding='utf-8')
            self.assertIn('保留中文说明与标点。', generated)
            self.assertIn('FLAG_INDEX_OK 1', output.getvalue())
            # Ignoring generated output must not hide a missing maintained source file.
            with (root / 'README.md').open('a', encoding='utf-8') as document:
                document.write('`tools/missing_checker.py` should fail validation.\n')
            with legacy_locale(), patch('sys.argv', ['verify_docs.py', '--root', directory]), contextlib.redirect_stdout(output):
                self.assertEqual(verify_docs.main(), 1)
            self.assertIn('DOC_MISSING_PATH', output.getvalue())


if __name__ == '__main__':
    unittest.main()
