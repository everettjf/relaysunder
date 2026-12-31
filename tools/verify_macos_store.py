# verify_macos_store.py — 只读检查沙盒候选签名与权限，不把本地测试签名称为可提交。
# 学习顺序：export_macos_store.py → 本文件 → docs/MAC_APP_STORE.md。
# --submission 额外要求商店签名和 provisioning profile；不访问账号或上传。
"""Check an exported Mac App Store candidate's actual signature and entitlements."""
import argparse
import json
import pathlib
import plistlib
import subprocess

def inspect(app, submission=False):
    def command(*args):
        return subprocess.run(args, capture_output=True)
    info = plistlib.loads((app / 'Contents/Info.plist').read_bytes())
    signed = command('codesign', '--verify', '--deep', '--strict', str(app))
    signature = command('codesign', '-dv', '--verbose=4', str(app)).stderr.decode()
    ent = command('codesign', '-d', '--entitlements', ':-', str(app))
    values = plistlib.loads(ent.stdout)
    checks = {'valid_signature': signed.returncode == 0,
              'sandbox': values.get('com.apple.security.app-sandbox') is True,
              'network_client': values.get('com.apple.security.network.client') is True,
              'no_network_server': not values.get('com.apple.security.network.server', False),
              'user_selected_files': values.get('com.apple.security.files.user-selected.read-write') is True,
              'no_debugging': not values.get('com.apple.security.get-task-allow', False),
              'no_broad_file_access': not any(values.get(k) for k in ('com.apple.security.files.downloads.read-write','com.apple.security.temporary-exception.files.absolute-path.read-write','com.apple.security.temporary-exception.files.home-relative-path.read-write')),
              'managed_runtime_jit': values.get('com.apple.security.cs.allow-jit') is True}
    if submission:
        checks.update({'store_signature': 'Authority=Apple Distribution:' in signature or 'Authority=3rd Party Mac Developer Application:' in signature,
                       'profile_embedded': (app / 'Contents/embedded.provisionprofile').is_file(),
                       'team_identifier': bool(values.get('com.apple.developer.team-identifier')),
                       'application_identifier': values.get('com.apple.application-identifier','').endswith('.'+info['CFBundleIdentifier']),
                       'library_validation_enabled': not values.get('com.apple.security.cs.disable-library-validation',False)})
    return {'bundle_id': info['CFBundleIdentifier'], 'checks': checks, 'passed': all(checks.values()),
            'scope': 'Static package check; sandbox runtime, native panel interaction and App Review remain separate checks.'}

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--app',type=pathlib.Path,default=pathlib.Path('dist/mac-app-store/RelaySunder.app'))
    p.add_argument('--submission',action='store_true')
    args=p.parse_args()
    report=inspect(args.app,args.submission)
    print(json.dumps(report,indent=2))
    raise SystemExit(0 if report['passed'] else 1)

if __name__=='__main__': main()
