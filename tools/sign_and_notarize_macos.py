# sign_and_notarize_macos.py — 执行 macOS 签名、公证及后续验证。
# 学习与使用：先读 main 与 signable_files；需要真实凭据并会修改应用和调用外部公证服务。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Sign and notarize the local macOS build with a Developer ID, then re-verify it.

This is the step that turns an ad-hoc signed development build into one Gatekeeper accepts on
another machine. It needs credentials this repository does not hold, so it refuses to run
without them and prints exactly what to provide. Use --dry-run to see every command first.

Prepare once, on the machine that builds:
  xcrun notarytool store-credentials signal-front-notary \
      --apple-id <your Apple ID> --team-id <your team> --password <app-specific password>
"""
import argparse
import os
import pathlib
import subprocess
import sys


def run(command, check=True):
    printable = " ".join(str(part) for part in command)
    print(f"$ {printable}")
    process = subprocess.run([str(part) for part in command], capture_output=True, text=True)
    if process.stdout.strip():
        print(process.stdout.strip())
    if process.stderr.strip():
        print(process.stderr.strip(), file=sys.stderr)
    if check and process.returncode != 0:
        raise SystemExit(f"Command failed ({process.returncode}): {printable}")
    return process


def signable_files(app):
    """Everything inside the bundle that codesign must sign before the bundle itself.

    Leaving these to --deep produces a signature that notarization rejects, so they are signed
    inside-out: dylibs and the bundled .NET host binaries first, then the app.
    """
    contents = app / "Contents"
    found = []
    for pattern in ("**/*.dylib", "**/*.so", "**/RS", "**/RS.*", "**/*.runtimeconfig.json"):
        for path in sorted(contents.glob(pattern)):
            if path.is_file() and path.suffix != ".json":
                found.append(path)
    return [path for path in dict.fromkeys(found)]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--app", type=pathlib.Path, default=pathlib.Path("dist/RelaySunder.app"))
    parser.add_argument("--identity", default=os.environ.get("DEVELOPER_ID_APPLICATION", ""))
    parser.add_argument("--profile", default=os.environ.get("NOTARY_PROFILE", "signal-front-notary"))
    parser.add_argument("--dry-run", action="store_true", help="print the commands without running them")
    parser.add_argument("--skip-staple", action="store_true", help="submit but do not staple the ticket")
    args = parser.parse_args()
    app = args.app.resolve()
    if not (app / "Contents/Info.plist").is_file():
        raise SystemExit(
            f"No app bundle at {app}. Export and package one first:\n"
            "  godot --headless --path . --export-release \"macOS Local Test\" \"dist/RelaySunder.app\"\n"
            "  python3 tools/package_macos.py"
        )
    if not args.identity:
        raise SystemExit(
            "No signing identity. Pass --identity \"Developer ID Application: Name (TEAMID)\" or set\n"
            "DEVELOPER_ID_APPLICATION. List the installed identities with:\n"
            "  security find-identity -v -p codesigning"
        )
    entitlements = pathlib.Path("tools/macos_entitlements.plist")
    sign_command = ["/usr/bin/codesign", "--force", "--options", "runtime", "--timestamp",
                    "--sign", args.identity]
    if entitlements.is_file():
        sign_command += ["--entitlements", str(entitlements)]
    targets = signable_files(app)
    print(f"# app: {app}")
    print(f"# identity: {args.identity}")
    print(f"# notary profile: {args.profile}")
    print(f"# inner binaries to sign first: {len(targets)}")
    if args.dry_run:
        for target in targets[:3]:
            print("$ " + " ".join(sign_command + [str(target)]))
        if len(targets) > 3:
            print(f"# … and {len(targets) - 3} more inner binaries")
        print("$ " + " ".join(sign_command + [str(app)]))
        print(f"$ /usr/bin/ditto -c -k --keepParent {app} dist/Signal%20Front-macOS-notarize.zip")
        print(f"$ /usr/bin/xcrun notarytool submit dist/Signal%20Front-macOS-notarize.zip --keychain-profile {args.profile} --wait")
        if not args.skip_staple:
            print(f"$ /usr/bin/xcrun stapler staple {app}")
        print("$ python3 tools/check_macos_release.py --app " + str(app))
        print("$ python3 tools/verify_macos_archive.py")
        return 0
    for target in targets:
        run(sign_command + [target])
    run(sign_command + [app])
    run(["/usr/bin/codesign", "--verify", "--deep", "--strict", "--verbose=2", app])
    archive = pathlib.Path("dist/RelaySunder-macOS-notarize.zip")
    archive.parent.mkdir(parents=True, exist_ok=True)
    run(["/usr/bin/ditto", "-c", "-k", "--keepParent", app, archive])
    run(["/usr/bin/xcrun", "notarytool", "submit", archive, "--keychain-profile", args.profile, "--wait"])
    if not args.skip_staple:
        run(["/usr/bin/xcrun", "stapler", "staple", app])
    run([sys.executable, "tools/check_macos_release.py", "--app", app], check=False)
    print("SIGN_AND_NOTARIZE_DONE")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
