#!/bin/bash
# run_macos_audit.command — 在 macOS 中启动指定原生诊断。
# 学习与使用：先读参数及日志路径；需要桌面窗口的审计应在原生会话中运行。
# 相关指南：CONTRIBUTING.md、tools/README.md。

set -euo pipefail
rs_root="$(cd "$(dirname "$0")/.." && pwd)"
rs_binary="$rs_root/dist/RelaySunder.app/Contents/MacOS/RelaySunder"
rs_output="${RS_AUDIT_OUTPUT:-$rs_root/.build-cache/native-audit-$(date +%Y%m%d-%H%M%S)}"
if [[ ! -x "$rs_binary" ]]; then
  echo "Export the macOS application before running this audit."
  exit 1
fi
if [[ $# -eq 0 ]]; then set -- --native-match-audit; fi
mkdir -p "$rs_output"
echo "Audit output: $rs_output"
# A PTY keeps the engine's stdout line-buffered; -F flushes the transcript.
# macOS script propagates the child's exit status. No package files are written.
/usr/bin/script -q -F "$rs_output/runtime.log" "$rs_binary" -- "$@" "--capture-dir=$rs_output"

# Godot can log rendering errors without returning a failing process status.
if /usr/bin/grep -q 'ERROR:' "$rs_output/runtime.log"; then
  echo "Native audit failed: engine errors were recorded in runtime.log." >&2
  exit 1
fi
