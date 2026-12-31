#!/bin/zsh
# run-macos.command — 构建、导入并启动本地 Godot .NET 项目。
# 学习与使用：先读 RS_GODOT 与构建步骤；预览生成会在运行后再次导入资源。
# 相关指南：CONTRIBUTING.md、tools/README.md。

set -eu
cd "$(dirname "$0")"
# Finder-launched Terminal sessions may not include the SDK installation directory.
export PATH="/usr/local/share/dotnet:/opt/homebrew/bin:/usr/local/bin:$HOME/.dotnet:$PATH"
trap 'rs_exit=$?; if (( rs_exit != 0 )) && [[ -t 0 ]]; then read "?Launch failed. Press Return to close."; fi' EXIT
if [[ "${1-}" == "--help" || "${1-}" == "-h" ]]; then
  echo 'Usage: ./run-macos.command [Godot arguments]. Requires .NET SDK 8+ and Godot 4.7.2 .NET.'
  exit 0
fi
RS_GODOT="${RS_GODOT:-${GODOT_EXE:-/Applications/Godot_mono.app/Contents/MacOS/Godot}}"
if [[ ! -x "$RS_GODOT" ]]; then
  echo 'Install Godot 4.7.2 .NET: https://godotengine.org/download/macos/ ; set RS_GODOT to its executable.' >&2
  exit 1
fi
rs_version="$("$RS_GODOT" --version)"
if [[ "$rs_version" != 4.7.2.stable.mono.* ]]; then
  echo "Godot 4.7.2 .NET required; found $rs_version" >&2
  exit 1
fi
if ! command -v dotnet >/dev/null || ! dotnet --list-sdks | /usr/bin/grep -Eq '^(8|9|[1-9][0-9])\.'; then
  echo 'Install .NET SDK 8 or newer: https://dotnet.microsoft.com/download/dotnet/8.0' >&2
  exit 1
fi
# Build with optimization; MSBuild tracks option and source changes.
dotnet build --nologo -p:Optimize=true
"$RS_GODOT" --headless --path "$PWD" --import --editor --quit
mkdir -p .build-cache
touch .build-cache/.gdignore
rs_game_log="$(mktemp "$PWD/.build-cache/game-XXXXXX")"
echo "Game log: $rs_game_log"
rs_generating_previews=false
for rs_argument in "$@"; do
  if [[ "$rs_argument" == "--generate-map-previews" ]]; then
    rs_generating_previews=true
  fi
done
if $rs_generating_previews; then
  "$RS_GODOT" --path "$PWD" --log-file "$rs_game_log" "$@"
  # Runtime screenshots replace source PNGs after the first import above. Refresh Godot's
  # texture cache before another launch or local export can show the new briefing art.
  "$RS_GODOT" --headless --path "$PWD" --import --editor --quit
  echo 'Map previews regenerated and imported.'
else
  exec "$RS_GODOT" --path "$PWD" --log-file "$rs_game_log" "$@"
fi
