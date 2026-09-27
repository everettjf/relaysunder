# test_launchers.py — 验证启动器错误短路、路径与参数，不依赖实际引擎。
# 学习顺序：run-macos.command → run-windows.ps1 → 本测试；unittest 执行。
import os
import pathlib
import shutil
import subprocess
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]

class Launchers(unittest.TestCase):
    @unittest.skipUnless(shutil.which('zsh'), 'zsh required')
    def test_wrong_engine_rejected_before_build(self):
        with tempfile.TemporaryDirectory(prefix='launcher with spaces ') as folder:
            fake=pathlib.Path(folder)/'fake godot'
            fake.write_text('#!/bin/sh\necho 4.7.2.stable.official.123\n')
            fake.chmod(0o755)
            result=subprocess.run(['zsh',str(ROOT/'run-macos.command')],env={**os.environ,'RA7_GODOT':str(fake)},capture_output=True,text=True)
            self.assertEqual(result.returncode,1)
            self.assertIn('.NET required',result.stderr)

    @unittest.skipUnless(shutil.which('pwsh') or os.name=='nt', 'PowerShell required')
    def test_windows_help(self):
        shell=shutil.which('pwsh') or 'powershell.exe'
        result=subprocess.run([shell,'-NoProfile','-File',str(ROOT/'run-windows.ps1'),'--help'],capture_output=True,text=True)
        self.assertEqual(result.returncode,0,result.stderr)
        self.assertIn('RA7_GODOT',result.stdout)

if __name__=='__main__': unittest.main()
