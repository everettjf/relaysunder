#!/bin/bash
set -euo pipefail
ra7_root="$(cd "$(dirname "$0")/.." && pwd)"
ra7_binary="$ra7_root/dist/Signal Front.app/Contents/MacOS/RA7 · Signal Front"
ra7_output="${RA7_AUDIT_OUTPUT:-$ra7_root/.build-cache/native-audit-$(date +%Y%m%d-%H%M%S)}"
if [[ ! -x "$ra7_binary" ]]; then
  echo "Export the macOS application before running this audit."
  exit 1
fi
if [[ $# -eq 0 ]]; then set -- --native-match-audit; fi
mkdir -p "$ra7_output"
echo "Audit output: $ra7_output"
# A PTY keeps the engine's stdout line-buffered; -F flushes the transcript.
# macOS script propagates the child's exit status. No package files are written.
/usr/bin/script -q -F "$ra7_output/runtime.log" "$ra7_binary" -- "$@" "--capture-dir=$ra7_output"

# Godot can log rendering errors without returning a failing process status.
if /usr/bin/grep -q 'ERROR:' "$ra7_output/runtime.log"; then
  echo "Native audit failed: engine errors were recorded in runtime.log." >&2
  exit 1
fi
