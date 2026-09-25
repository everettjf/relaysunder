#!/bin/zsh
# run-macos.command — 构建、导入并启动本地 Godot .NET 项目。
# 学习与使用：先读 RA7_GODOT 与构建步骤；预览生成会在运行后再次导入资源。
# 相关指南：CONTRIBUTING.md、tools/README.md。

set -e
cd "$(dirname "$0")"
RA7_GODOT="${RA7_GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
if ! command -v dotnet >/dev/null; then
  echo 'Install the .NET SDK before running Orbiraze.'
  exit 1
fi
# Rebuild so a previous unoptimized Debug assembly cannot be reused.
dotnet build --nologo -t:Rebuild -p:Optimize=true
"$RA7_GODOT" --headless --path "$PWD" --import --editor --quit
mkdir -p .build-cache
touch .build-cache/.gdignore
ra7_game_log="$(mktemp "$PWD/.build-cache/game-XXXXXX")"
echo "Game log: $ra7_game_log"
ra7_generating_previews=false
for ra7_argument in "$@"; do
  if [[ "$ra7_argument" == "--generate-map-previews" ]]; then
    ra7_generating_previews=true
  fi
done
if $ra7_generating_previews; then
  "$RA7_GODOT" --path "$PWD" --log-file "$ra7_game_log" "$@"
  # Runtime screenshots replace source PNGs after the first import above. Refresh Godot's
  # texture cache before another launch or local export can show the new briefing art.
  "$RA7_GODOT" --headless --path "$PWD" --import --editor --quit
  echo 'Map previews regenerated and imported.'
else
  exec "$RA7_GODOT" --path "$PWD" --log-file "$ra7_game_log" "$@"
fi
