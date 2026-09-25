# verify_docs.py — 检查文档中的工具路径与参数，并维护参数索引。
# 学习与使用：先读 source_flags、flag_descriptions 与 main；普通模式只读，写索引模式更新生成文档。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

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

# Repository text is UTF-8 on every platform; never use the Windows locale codec.

# Flags that belong to Godot, the shell or common Unix tools rather than to this project.
ENGINE_FLAGS = {
    "--headless", "--path", "--editor", "--import", "--export-release", "--export-debug", "--verbose",
    "--log-file", "--rendering-method", "--resolution", "--display-driver", "--audio-driver", "--main-pack",
    "--help", "--version", "--dry-run", "--wait", "--deep", "--strict", "--force", "--options", "--timestamp",
    "--sign", "--keychain-profile", "--keepParent", "--apple-id", "--team-id", "--password", "--type",
    "--display", "--verify", "--entitlements", "--app", "--profile", "--identity", "--report", "--skip-staple",
    "--assess", "--python", "--no-nologo", "--nologo",
    # dotnet and Godot flags the build instructions quote: they belong to the host tool, not to this
    # project, and the checker cannot tell which CLI a command line is addressed to.
    "--no-restore", "--project", "--disable-vsync",
}
# Flags this project used to have. They are named in the documentation as history (an attempt that was
# measured and reverted, or a verifier step that was replaced), so they are allowed to appear in prose and in
# code blocks without being handled by the source any more.
RETIRED_FLAGS = {
    "--battle-warmup", "--map-briefing-render", "--terrain-render", "--adaptive-batches",
    "--radial-build-sites",
}
DOC_FILES = ("README.md", "TODO.md", "THIRD_PARTY.md")


# 提取文档中明确以代码格式书写的工具和数据路径；Markdown 链接需另行核对。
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


def source_flags(root):
    """Every flag literal the source handles, with the file that names it."""
    found = {}
    for directory in ("Scripts", "tools"):
        for path in sorted((root / directory).rglob("*"), key=lambda path: path.as_posix()):
            if path.suffix not in (".cs", ".py") or not path.is_file():
                continue
            if path.name == "verify_docs.py":
                continue  # this file lists retired flags as data, not as things it handles
            text = path.read_text(encoding="utf-8")
            for flag in re.findall(r'"(--[a-z][a-z0-9-]{2,})"', text):
                found.setdefault(flag, set()).add(path.relative_to(root).as_posix())
    return found


def flag_descriptions(root):
    """A one-line description for each flag, taken from the documentation that mentions it."""
    # pathlib ordering is case-insensitive on Windows; use the same POSIX text order
    # everywhere because the first description wins when several documents name a flag.
    descriptions = {}
    documents = [root / name for name in DOC_FILES if (root / name).is_file()]
    # The index itself lists every flag, so reading it as a description source would make the generated file
    # depend on its own previous contents.
    documents += [path for path in sorted((root / "docs").glob("*.md"), key=lambda path: path.as_posix()) if path.name != "DEVELOPER_FLAGS.md"]
    documents += sorted((root / "docs/development").glob("*.md"), key=lambda path: path.as_posix())
    for document in documents:
        for line in document.read_text(encoding="utf-8").splitlines():
            for flag in re.findall(r"`(--[a-z][a-z0-9-]{2,})", line):
                text = re.sub(r"^[\s>*\-]+", "", line).replace("`", "")
                text = re.sub(r"\s+", " ", text)
                if flag not in descriptions and len(text) > 12:
                    descriptions[flag] = text[:180] + ("…" if len(text) > 180 else "")
    return descriptions


# 根据已发现参数及来源生成稳定表格；生成文档不能反过来作为自身描述来源。
def flag_index(root, flags, descriptions):
    lines = [
        "# Developer flags",
        "",
        "Every command-line flag this repository's source handles, and what the documentation says about it.",
        "**Generated by `tools/verify_docs.py --write-flag-index`; `--require-flag-index` fails when it is out",
        "of date**, so a new flag cannot stay undiscoverable.",
        "",
        f"Flags: {len(flags)}.",
        "",
        "| Flag | Handled in | Documentation |",
        "| --- | --- | --- |",
    ]
    for flag in sorted(flags):
        places = ", ".join(f"`{name}`" for name in sorted(flags[flag])[:3])
        if len(flags[flag]) > 3:
            places += f" (+{len(flags[flag]) - 3})"
        described = descriptions.get(flag, "not described in prose yet")
        lines.append(f"| `{flag}` | {places} | {described} |")
    return "\n".join(lines) + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=pathlib.Path, default=pathlib.Path(__file__).resolve().parents[1])
    parser.add_argument("--write-flag-index", action="store_true", help="rewrite docs/DEVELOPER_FLAGS.md")
    parser.add_argument("--require-flag-index", action="store_true",
                        help="fail when docs/DEVELOPER_FLAGS.md is missing or out of date")
    args = parser.parse_args()
    root = args.root
    if args.write_flag_index or args.require_flag_index:
        flags = source_flags(root)
        index_path = root / "docs/DEVELOPER_FLAGS.md"
        generated = flag_index(root, flags, flag_descriptions(root))
        if args.write_flag_index:
            index_path.write_text(generated, encoding="utf-8")
            print(f"FLAG_INDEX_WRITTEN {index_path.relative_to(root)} flags={len(flags)}")
            return 0
        if not index_path.is_file() or index_path.read_text(encoding="utf-8") != generated:
            print("FLAG_INDEX_STALE docs/DEVELOPER_FLAGS.md does not match the source; run "
                  "tools/verify_docs.py --write-flag-index")
            return 1
        print(f"FLAG_INDEX_OK {len(flags)} flags documented in docs/DEVELOPER_FLAGS.md")
        return 0
    sources = [root / name for name in DOC_FILES if (root / name).is_file()]
    sources += sorted((root / "docs").glob("*.md"), key=lambda path: path.as_posix())
    sources += sorted((root / "docs/development").glob("*.md"), key=lambda path: path.as_posix())
    known_files = {path.name for path in root.rglob("*") if path.is_file()
                   and path.parts[len(root.parts)] not in (".build-cache", ".godot")}
    # Paths the game writes at run time, not files that live in the repository.
    # Artifacts the game or its audits write at run time. The keychain audit stages its cross-process
    # hand-off in the system temp directory and removes it afterwards, so the path is never a repository file.
    runtime_paths = (".build-cache/", "saves/", "replays/", "settings.cfg", "session.cfg", "replay-storage.cfg", "/private/tmp/", "/tmp/")
    source_text = "\n".join(
        path.read_text(encoding="utf-8") for path in (root / "Scripts").rglob("*.cs")
    ) + "\n" + "\n".join(path.read_text(encoding="utf-8") for path in (root / "tools").glob("*") if path.is_file())
    missing_paths, unknown_flags, checked_paths, checked_flags = [], {}, set(), set()
    for document in sources:
        text = document.read_text(encoding="utf-8")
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
