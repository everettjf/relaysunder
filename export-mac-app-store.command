#!/bin/zsh
# export-mac-app-store.command — 独立沙盒测试/商店候选导出入口；不上传。
# 学习与使用：docs/MAC_APP_STORE.md → tools/export_macos_store.py。
set -eu
cd "$(dirname "$0")"
export PATH="/usr/local/share/dotnet:/opt/homebrew/bin:/usr/local/bin:$HOME/.dotnet:$PATH"
exec python3 tools/export_macos_store.py "$@"
