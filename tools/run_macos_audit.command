#!/bin/bash
# run_macos_audit.command — 在 macOS 中启动指定原生诊断。
# 学习与使用：先读参数及日志路径；需要桌面窗口的审计应在原生会话中运行。
# 相关指南：CONTRIBUTING.md、tools/README.md。

set -euo pipefail
ra7_root="$(cd "$(dirname "$0")/.." && pwd)"
ra7_binary="$ra7_root/dist/Orbifract.app/Contents/MacOS/Orbifract"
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
