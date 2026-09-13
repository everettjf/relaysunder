"""The determinism gate must reject equally failed or incomplete benchmark output."""
import pathlib
import tempfile
import unittest
from verify_release import benchmark_lines


class BenchmarkCompletionTests(unittest.TestCase):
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
