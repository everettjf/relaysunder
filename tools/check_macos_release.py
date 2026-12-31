# check_macos_release.py — 只读检查 macOS 分发的技术前提。
# 学习与使用：先读 inspect 再读 main；签名、公证与游戏体验验收是不同证据。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Read-only public macOS distribution preflight; does not sign, upload or alter app.

Exit 0 means only the technical distribution checks passed, never gameplay acceptance.
"""
import argparse
import json
import pathlib
import plistlib
import subprocess


def run(*args):
    try:
        process = subprocess.run(args, capture_output=True, text=True, timeout=45)
        return {"exit_code": process.returncode, "output": (process.stdout + process.stderr).strip()}
    except (OSError, subprocess.TimeoutExpired) as error:
        return {"exit_code": -1, "output": type(error).__name__}


def inspect(app):
    info_path = app / "Contents/Info.plist"
    if not info_path.is_file():
        return {"app": str(app), "distribution_checks_passed": False, "error": "App Info.plist missing"}
    with info_path.open("rb") as source:
        info = plistlib.load(source)
    signature = run("/usr/bin/codesign", "--display", "--verbose=4", str(app))
    verification = run("/usr/bin/codesign", "--verify", "--deep", "--strict", str(app))
    ticket = run("/usr/bin/xcrun", "stapler", "validate", str(app))
    gatekeeper = run("/usr/sbin/spctl", "--assess", "--type", "execute", "--verbose=2", str(app))
    signature_text = signature["output"]
    checks = {
        "bundle_signature_valid": verification["exit_code"] == 0,
        "developer_id_signature": signature["exit_code"] == 0 and "Authority=Developer ID Application:" in signature_text,
        "hardened_runtime": signature["exit_code"] == 0 and "runtime" in signature_text.partition("flags=")[2].splitlines()[0] if "flags=" in signature_text else False,
        "notarization_ticket_stapled": ticket["exit_code"] == 0,
        "gatekeeper_accepts": gatekeeper["exit_code"] == 0,
    }
    return {
        "app": str(app), "version": info.get("CFBundleShortVersionString"),
        "bundle_identifier": info.get("CFBundleIdentifier"),
        "distribution_checks_passed": all(checks.values()), "checks": checks,
        "evidence": {"signature": signature, "verification": verification, "ticket": ticket, "gatekeeper": gatekeeper},
        "scope": "Technical distribution checks only. Gameplay, clean-machine behavior, Intel hardware, legal rights and Steam submission remain separate acceptance gates.",
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--app", type=pathlib.Path, default=pathlib.Path("dist/RelaySunder.app"))
    parser.add_argument("--report", type=pathlib.Path, default=pathlib.Path(".build-cache/macos-release-preflight.json"))
    args = parser.parse_args()
    report = inspect(args.app.resolve())
    args.report.parent.mkdir(parents=True, exist_ok=True)
    args.report.write_text(json.dumps(report, indent=2) + "\n")
    for name, passed in report.get("checks", {}).items():
        print(f'{"PASS" if passed else "FAIL"} {name}')
    print(f"Report: {args.report}")
    raise SystemExit(0 if report["distribution_checks_passed"] else 1)


if __name__ == "__main__":
    main()
