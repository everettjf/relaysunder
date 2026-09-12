"""Check that the commands and flags this repository's documentation mentions still exist.

Documentation drifts quietly: a verifier asked for an audit flag that had been removed, the manual named
keys that no longer did anything, and the Windows instructions described a script that had changed. This
scans the markdown for tool paths and command-line flags and checks each one against the source tree.

Exit 0 when every referenced tool exists and every referenced flag is handled somewhere; exit 1 otherwise.
"""
import argparse
import pathlib
import re
import sys

# Flags that belong to Godot, the shell or common Unix tools rather than to this project.
ENGINE_FLAGS = {
    "--headless", "--path", "--editor", "--import", "--export-release", "--export-debug", "--verbose",
    "--log-file", "--rendering-method", "--resolution", "--display-driver", "--audio-driver", "--main-pack",
    "--help", "--version", "--dry-run", "--wait", "--deep", "--strict", "--force", "--options", "--timestamp",
    "--sign", "--keychain-profile", "--keepParent", "--apple-id", "--team-id", "--password", "--type",
    "--display", "--verify", "--entitlements", "--app", "--profile", "--identity", "--report", "--skip-staple",
    "--assess", "--python", "--no-nologo", "--nologo",
}
# Flags this project used to have. They are named in the documentation as history (an attempt that was
# measured and reverted, or a verifier step that was replaced), so they are allowed to appear in prose and in
# code blocks without being handled by the source any more.
RETIRED_FLAGS = {
    "--battle-warmup", "--map-briefing-render", "--terrain-render", "--adaptive-batches",
}
DOC_FILES = ("README.md", "TODO.md", "THIRD_PARTY.md")


def documented_paths(text):
    return sorted(set(re.findall(r"`([A-Za-z0-9_./-]+\.(?:py|command|ps1|json|md|cfg|plist))`", text)))


def command_text(text):
    """Only the parts of a document that tell a reader to run something.

    Flags that no longer exist are still worth mentioning in prose ("the verifier asked for a flag that had
    been removed"), so the check reads fenced code blocks and command-looking lines rather than every mention.
    """
    pieces = []
    in_fence = False
    for line in text.splitlines():
        stripped = line.strip()
        if stripped.startswith("```"):
            in_fence = not in_fence
            continue
        if in_fence:
            pieces.append(stripped)
        elif stripped.startswith(("$ ", "./")) or re.search(r"\b(python3|godot|xcrun|security|dotnet)\b", stripped):
            pieces.append(stripped)
    return "\n".join(pieces)


def documented_flags(text):
    # Commands, plus flags written in backticks anywhere: both are promises to the reader that the flag works.
    flags = set(re.findall(r"(?<![\w-])(--[a-z][a-z0-9-]{2,})", command_text(text)))
    flags |= set(re.findall(r"`(--[a-z][a-z0-9-]{2,})", text))
    return sorted(flags)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=pathlib.Path, default=pathlib.Path(__file__).resolve().parents[1])
    args = parser.parse_args()
    root = args.root
    sources = [root / name for name in DOC_FILES if (root / name).is_file()]
    sources += sorted((root / "docs").glob("*.md"))
    known_files = {path.name for path in root.rglob("*") if path.is_file()
                   and path.parts[len(root.parts)] not in (".build-cache", ".godot")}
    # Paths the game writes at run time, not files that live in the repository.
    runtime_paths = ("saves/", "replays/", "settings.cfg", "session.cfg", "replay-storage.cfg")
    source_text = "\n".join(
        path.read_text(errors="ignore") for path in (root / "Scripts").glob("*.cs")
    ) + "\n" + "\n".join(path.read_text(errors="ignore") for path in (root / "tools").glob("*") if path.is_file())
    missing_paths, unknown_flags, checked_paths, checked_flags = [], {}, set(), set()
    for document in sources:
        text = document.read_text(errors="ignore")
        for reference in documented_paths(text):
            if reference.endswith(".md") and not reference.startswith(("docs/", "playtests/")):
                continue
            if reference.startswith(runtime_paths) or "user://" in reference:
                continue
            if (root / reference).exists() or pathlib.Path(reference).name in known_files:
                checked_paths.add(reference)
                continue
            missing_paths.append((document.name, reference))
        for flag in documented_flags(text):
            if flag in ENGINE_FLAGS or flag in RETIRED_FLAGS:
                continue
            if flag in source_text:
                checked_flags.add(flag)
                continue
            unknown_flags.setdefault(flag, []).append(document.name)
    print(f"DOC_CHECK paths={len(checked_paths)} flags={len(checked_flags)} documents={len(sources)}")
    failed = False
    for name, reference in missing_paths:
        print(f"DOC_MISSING_PATH {name}: {reference}")
        failed = True
    for flag, names in sorted(unknown_flags.items()):
        print(f"DOC_UNKNOWN_FLAG {flag}: {', '.join(sorted(set(names)))}")
        failed = True
    if failed:
        print("DOCS_FAILED: documentation mentions paths or flags the source tree does not have")
        return 1
    print("DOCS_OK: every documented tool path exists and every documented flag is handled in the source")
    return 0


if __name__ == "__main__":
    sys.exit(main())
