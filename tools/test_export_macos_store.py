# test_export_macos_store.py — 商店导出参数隔离与权限回归，不签名或运行应用。
# 学习顺序：export_macos_store.preset_text → 本测试；通过 unittest 执行。
import argparse
import configparser
import pathlib
import unittest
from export_macos_store import ROOT, preset_text

class StorePresets(unittest.TestCase):
    def test_store_and_local_candidates(self):
        for store in (False,True):
            args=argparse.Namespace(store=store,bundle_id='com.example.test',version='1.0',build_version='2',identity='Apple Distribution: Test (ABCDEFGHIJ)',installer_identity='3rd Party Mac Developer Installer: Test',team_id='ABCDEFGHIJ',profile=pathlib.Path('/tmp/test profile'))
            original=(ROOT/'export_presets.cfg').read_text(encoding='utf-8')
            data=preset_text(original,args,pathlib.Path('/tmp/template with spaces.zip'))
            c=configparser.RawConfigParser();c.read_string(data);o=c['preset.0.options']
            self.assertEqual(c['preset.0']['custom_features'],'"mac_app_store"')
            self.assertEqual(o['codesign/entitlements/app_sandbox/enabled'],'true')
            self.assertEqual(o['codesign/entitlements/app_sandbox/network_client'],'true')
            self.assertEqual(o['codesign/entitlements/app_sandbox/network_server'],'false')
            self.assertEqual(o['codesign/entitlements/app_sandbox/files_user_selected'],'2')
            self.assertEqual(o['export/distribution_type'],'2' if store else '0')
            self.assertEqual(o['codesign/entitlements/disable_library_validation'],'false' if store else 'true')
            self.assertEqual((ROOT/'export_presets.cfg').read_text(encoding='utf-8'),original)

if __name__=='__main__': unittest.main()
