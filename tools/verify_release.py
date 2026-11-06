# verify_release.py — 按顺序执行本地发布门禁并汇总状态。
# 学习与使用：先读 gate 和 main；会构建并运行审计，不能代替无法在本机执行的平台验收。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Run every release gate in order and print one line per gate.

The gates live in several tools and audits; this runs them as a single reproducible sweep so "is this commit
ready?" has one answer and one log. It does not sign, notarize or execute anything on another machine: the
gates it cannot reach (Developer ID, notarization, clean machine, Intel, Windows, Steam) are listed at the end
as out of scope with the reason.

Exit 0 only when every gate passed.
"""
import argparse
import datetime
import json
import pathlib
import re
import subprocess
import sys
import time

GODOT = "/Applications/Godot_mono.app/Contents/MacOS/Godot"


def benchmark_lines(path, returncode):
    """Reject two equally empty or equally truncated runs before comparing determinism."""
    output = path.read_text()
    marker = re.search(r"^SKIRMISH_BENCHMARK_COMPLETE: (\d+) matches", output, re.MULTILINE)
    lines = [line for line in output.splitlines() if line.startswith("{")]
    if returncode != 0 or marker is None or not lines:
        raise ValueError(f"{path}: benchmark did not finish successfully (exit {returncode})")
    results = [row for row in map(json.loads, lines) if row.get("type") == "result"]
    expected = int(marker.group(1))
    cases = {(row["map"], row["faction"], row["difficulty"]) for row in results}
    if expected <= 0 or len(results) != expected or len(cases) != expected:
        raise ValueError(f"{path}: expected {expected} distinct matches, got {len(results)} results / {len(cases)} cases")
    return lines


# 运行一个门禁并记录退出状态与耗时；后续汇总必须区分失败和未执行。
def gate(name, command, timeout, headless, root, cwd=None, required_markers=()):
    printable = " ".join(str(part) for part in command)
    started = time.monotonic()
    try:
        process = subprocess.run([str(part) for part in command], capture_output=True, text=True,
                                 timeout=timeout, cwd=str(cwd or root))
        returncode, output = process.returncode, process.stdout + process.stderr
    except subprocess.TimeoutExpired as expired:
        # A gate that runs out of time fails like any other and the sweep goes on to report the rest.
        def text(value):
            return value.decode(errors="replace") if isinstance(value, bytes) else (value or "")
        returncode, output = -1, text(expired.stdout) + text(expired.stderr) + f"\nGATE_TIMEOUT after {timeout}s"
    elapsed = time.monotonic() - started
    marker = next((line for line in reversed(output.splitlines())
                   if line.startswith(("TESTS_OK", "TESTS_FAILED", "UI_LAYOUT_OK", "TERRAIN_", "CAMERA_",
                                       "TUTORIAL_FLOW_OK", "NAVAL_TRAINING_OK", "MUSIC_AUDIT_OK",
                                       "QUIT_FLOW_OK", "REPLAY_BENCHMARK_OK", "ASSET_INVENTORY_OK",
                                       "DOCS_OK", "FLAG_INDEX_OK", "ARCHIVE_OK", "LOCALE_OK", "SUPERWEAPON_AUDIT_OK", "STRIKE_AIR_AUDIT_OK", "Exception"))), "")
    # Godot can report runtime/rendering errors and still exit successfully.
    # A later success marker must never hide an earlier engine error.
    engine_error = re.search(r"^\s*(?:SCRIPT )?ERROR:", output, re.MULTILINE) is not None
    passed = returncode == 0 and "FAILED" not in marker and "Exception" not in marker and not engine_error
    passed = passed and all(any(line.startswith(required) for line in output.splitlines()) for required in required_markers)
    print(f"GATE {'PASS' if passed else 'FAIL'} {name} {elapsed:6.1f}s  {marker[:110]}")
    # Every gate's own output is kept, indented, so the log is a complete record rather than a summary of it.
    print(f"--- {name} output ({len(output.splitlines())} lines)")
    for line in output.splitlines():
        print("    " + line)
    print(f"--- end {name}")
    return passed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=pathlib.Path, default=pathlib.Path(__file__).resolve().parents[1])
    parser.add_argument("--godot", default=GODOT)
    parser.add_argument("--native", action="store_true", help="include the native archive branch")
    parser.add_argument("--determinism", action="store_true", help="include the two-run byte-identical check")
    parser.add_argument("--no-display", action="store_true",
                        help="run every gate without a window and report the pixel captures as skipped")
    args = parser.parse_args()
    root = args.root
    print(f"RELEASE_SWEEP_START {datetime.datetime.now(datetime.timezone.utc).isoformat(timespec='seconds')}")
    results = {}
    python = sys.executable
    results["asset inventory"] = gate("asset inventory", [python, "tools/verify_asset_inventory.py", "--release"], 300, True, root)
    results["sprite assets"] = gate("sprite assets", [python, "tools/verify_sprite_assets.py"], 300, True, root)
    # That gate checks the files exist and are shaped correctly; this one checks the runtime reaches them,
    # for every kind each playable faction can own. Without it a new Kind could ship invisible while every
    # count in the loading code still matched the sets that were expected.
    results["faction art load"] = gate("faction art load",
                                       [args.godot, "--headless", "--path", ".", "--", "--faction-art-load-audit"],
                                       300, True, root, required_markers=("FACTION_ART_LOAD_OK",))
    # --strict: the literal worklist reached zero, so a new English string in the interface is now a failure
    # rather than a number in a report.
    results["localization"] = gate("localization", [python, "tools/verify_locale.py", "--strict"], 300, True, root)
    results["documentation"] = gate("documentation", [python, "tools/verify_docs.py"], 300, True, root)
    results["flag index"] = gate("flag index", [python, "tools/verify_docs.py", "--require-flag-index"], 300, True, root)
    results["rule suite"] = gate("rule suite", [args.godot, "--headless", "--path", ".", "--", "--self-test"], 900, True, root)
    results["participant save lifecycle"] = gate("participant save lifecycle",
        [args.godot, "--headless", "--path", ".", "--", "--participant-load-recording-audit"], 300, True, root,
        required_markers=("SAVE_ENTRY_OK", "PARTICIPANT_REJECTED_LOAD_OK", "PARTICIPANT_LOAD_RECORDING_OK", "PARTICIPANT_LOAD_FROM_REPLAY_OK"))
    results["replay benchmark"] = gate("replay benchmark", [args.godot, "--headless", "--path", ".", "--", "--replay-benchmark"], 1200, True, root)
    # The project path is always passed; --no-display only decides whether the process gets a window.
    launch = [args.godot] + (["--headless"] if args.no_display else []) + ["--path", "."]
    results["ui layout audit"] = gate("ui layout audit", [*launch, "--", "--ui-layout-audit"], 1200, args.no_display, root)
    results["superweapon audit"] = gate("superweapon audit", [*launch, "--", "--superweapon-audit"], 600, args.no_display, root)
    results["strike air audit"] = gate("strike air audit", [*launch, "--", "--strike-air-audit"], 600, args.no_display, root)
    skipped = []
    if args.no_display:
        # These two gates compare rendered pixels, which a headless process does not produce: they are reported
        # as skipped and left out of the gate count rather than counted as passes.
        for name, flag in (("terrain audit", "--terrain-audit"), ("camera render audit", "--camera-render-audit")):
            print(f"GATE SKIP {name} (--no-display: rendered pixels need a window)")
            skipped.append(name)
    else:
        results["terrain audit"] = gate("terrain audit", [args.godot, "--path", ".", "--", "--terrain-audit"], 600, False, root)
        results["camera render audit"] = gate("camera render audit", [args.godot, "--path", ".", "--", "--camera-render-audit"], 900, False, root)
    # The battlefield has to read as ground to the screen edge with a visible operational boundary, not as a
    # bright diamond floating on the page. That was only ever visible in pixels, so this gate is a display
    # gate and asserts on the rendered frame rather than on the geometry that was supposed to produce it.
    for name, flags in (("menu and overlays", ["--menu-render", "--menu-fit-render", "--overlay-render"]),
                        ("review panels", ["--review-ui-render"]), ("debrief", ["--debrief-render"]),
                        ("field manual", ["--manual-render"]), ("map extent", ["--map-extent-render"]),
                        ("map picker", ["--map-picker-render"])):
        if args.no_display:
            print(f"GATE SKIP {name} (--no-display: rendered interface needs a window)")
            skipped.append(name)
        else:
            captures = root / ".build-cache" / ("release-" + name.replace(" ", "-"))
            results[name] = gate(name, [args.godot, "--path", ".", "--", "--camera-render-audit",
                                       "--native-resolution", *flags, f"--capture-dir={captures}"], 600, False, root)
    # The unit range fires every armed unit at each class of target and checks fire, damage and impact material
    # from a real native frame; the quick variant (grass, one faction, 23 cases) keeps the sweep under a minute.
    if args.no_display:
        print("GATE SKIP unit range (--no-display: impact captures need a window)")
        skipped.append("unit range")
    else:
        results["unit range"] = gate("unit range", [args.godot, "--path", ".", "--", "--unit-range-audit", "--unit-range-quick",
                                                    "--capture-dir=" + str(root / ".build-cache" / "release-unit-range")], 900, False, root,
                                     required_markers=("UNIT_RANGE_OK",))
    # The automated playtest loop is a gate, not only a command someone remembers to run: it asserts the
    # defect-class properties (every match ends, spawn-slot fairness, coastal and alliance coverage) and
    # reports the duration measurement separately, because that target is provisional by its own wording.
    results["playtest suite"] = gate("playtest suite",
                                     [args.godot, "--headless", "--path", ".", "--", "--playtest-suite"],
                                     3600, True, root, required_markers=("PLAYTEST_SUITE_OK",))
    # Every map x faction case (46 maps x 3 factions since the 33-battlefield atlas, ~26 s each): about an hour.
    results["tutorial flow audit"] = gate("tutorial flow audit", [*launch, "--", "--tutorial-flow-audit"], 7200, args.no_display, root)
    results["naval training audit"] = gate("naval training audit", [args.godot, "--headless", "--path", ".", "--", "--naval-training-audit"], 1200, True, root)
    results["music audit"] = gate("music audit", [args.godot, "--headless", "--path", ".", "--", "--music-audit"], 600, True, root)
    results["quit flow audit"] = gate("quit flow audit", [args.godot, "--headless", "--path", ".", "--", "--quit-flow-audit"], 600, True, root)
    archive = [python, "tools/verify_macos_archive.py"] + (["--native"] if args.native else [])
    # The archive branch replays the full tutorial catalog in four parallel processes (~25 min) among its other audits.
    results["packaged archive"] = gate("packaged archive", archive, 5400, False, root)
    if args.determinism:
        import tempfile
        first = pathlib.Path(tempfile.mkdtemp(prefix="ra7-determinism-")) / "a.log"
        second = first.with_name("b.log")
        runs = []
        for target in (first, second):
            with target.open("w") as handle:
                run = subprocess.run([args.godot, "--headless", "--path", ".", "--", "--skirmish-benchmark"],
                               stdout=handle, stderr=subprocess.STDOUT, cwd=str(root), timeout=1800)
            runs.append((target, run.returncode))
        try:
            a, b = [benchmark_lines(path, code) for path, code in runs]
            identical = a == b
            print(f"GATE {'PASS' if identical else 'FAIL'} determinism {len(a)} scripted result lines "
                  f"{'byte-identical' if identical else 'DIFFER'}")
        except (ValueError, KeyError) as error:
            identical = False
            print(f"GATE FAIL determinism {error}")
        results["determinism"] = identical
    passed = sum(1 for value in results.values() if value)
    suffix = f" (skipped without a display: {', '.join(skipped)})" if skipped else ""
    print(f"RELEASE_SWEEP_{'OK' if passed == len(results) else 'FAILED'} {passed}/{len(results)} gates{suffix}")
    print("RELEASE_SWEEP_OUT_OF_SCOPE: Developer ID signing, notarization, clean-machine install, Intel "
          "execution, native Windows execution and Steam need credentials or hardware outside this repository "
          "(docs/SIGNING.md); human acceptance of feel, balance and art is not automatable.")
    return 0 if passed == len(results) else 1


if __name__ == "__main__":
    sys.exit(main())
