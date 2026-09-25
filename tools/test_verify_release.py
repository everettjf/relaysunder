# test_verify_release.py — 验证发布门禁拒绝失败或不完整的基准输出。
# 学习与使用：先读 BenchmarkCompletionTests；通过 unittest 检查门禁，而非执行发布。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""The determinism gate must reject equally failed or incomplete benchmark output."""
import pathlib
import tempfile
import unittest
from unittest.mock import patch
import subprocess
import contextlib
import io
from verify_release import benchmark_lines, gate


class BenchmarkCompletionTests(unittest.TestCase):
    def test_required_lifecycle_markers_cannot_be_missing(self):
        required=("SAVE_ENTRY_OK", "PARTICIPANT_LOAD_FROM_REPLAY_OK")
        for output, expected in [("", False), ("SAVE_ENTRY_OK\n", False),
                                 ("SAVE_ENTRY_OK\nPARTICIPANT_LOAD_FROM_REPLAY_OK\n", True)]:
            with self.subTest(output=output), patch("verify_release.subprocess.run", return_value=
                    subprocess.CompletedProcess([], 0, output, "")), contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(gate("save lifecycle", ["godot"], 10, True, pathlib.Path.cwd(), required_markers=required), expected)

    def test_success_marker_cannot_hide_engine_errors(self):
        for error in ("ERROR: Invalid render operation", "SCRIPT ERROR: Invalid call"):
            with self.subTest(error=error), patch("verify_release.subprocess.run", return_value=
                    subprocess.CompletedProcess([], 0, error + "\nUI_LAYOUT_OK\n", "")):
                with contextlib.redirect_stdout(io.StringIO()):
                    self.assertFalse(gate("ui", ["godot"], 10, True, pathlib.Path.cwd()))

    def test_clean_success_passes(self):
        with patch("verify_release.subprocess.run", return_value=
                subprocess.CompletedProcess([], 0, "UI_LAYOUT_OK\n", "")):
            with contextlib.redirect_stdout(io.StringIO()):
                self.assertTrue(gate("ui", ["godot"], 10, True, pathlib.Path.cwd()))

    def test_completion_requires_successful_distinct_results(self):
        row = '{"type":"result","map":"Coast","faction":"Bastion","difficulty":"Standard"}'
        with tempfile.TemporaryDirectory() as folder:
            path = pathlib.Path(folder) / "run.log"
            for output, code in [("", 0), (row, 0), (row + "\nSKIRMISH_BENCHMARK_COMPLETE: 1 matches", 1),
                                 (row + "\nSKIRMISH_BENCHMARK_COMPLETE: 2 matches", 0),
                                 (row + "\n" + row + "\nSKIRMISH_BENCHMARK_COMPLETE: 2 matches", 0)]:
                with self.subTest(output=output, code=code):
                    path.write_text(output)
                    with self.assertRaises(ValueError):
                        benchmark_lines(path, code)
            path.write_text(row + "\nSKIRMISH_BENCHMARK_COMPLETE: 1 matches")
            self.assertEqual(benchmark_lines(path, 0), [row])


if __name__ == "__main__":
    unittest.main()
