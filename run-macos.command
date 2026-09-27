#!/bin/zsh
# run-macos.command — 构建、导入并启动本地 Godot .NET 项目。
# 学习与使用：先读 RA7_GODOT 与构建步骤；预览生成会在运行后再次导入资源。
# 相关指南：CONTRIBUTING.md、tools/README.md。

set -eu
cd "$(dirname "$0")"
# Finder-launched Terminal sessions may not include the SDK installation directory.
export PATH="/usr/local/share/dotnet:/opt/homebrew/bin:/usr/local/bin:$HOME/.dotnet:$PATH"
trap 'ra7_exit=$?; if (( ra7_exit != 0 )) && [[ -t 0 ]]; then read "?Launch failed. Press Return to close."; fi' EXIT
if [[ "${1-}" == "--help" || "${1-}" == "-h" ]]; then
  echo 'Usage: ./run-macos.command [Godot arguments]. Requires .NET SDK 8+ and Godot 4.7.2 .NET.'
  exit 0
fi
RA7_GODOT="${RA7_GODOT:-${GODOT_EXE:-/Applications/Godot_mono.app/Contents/MacOS/Godot}}"
if [[ ! -x "$RA7_GODOT" ]]; then
  echo 'Install Godot 4.7.2 .NET: https://godotengine.org/download/macos/ ; set RA7_GODOT to its executable.' >&2
  exit 1
fi
ra7_version="$("$RA7_GODOT" --version)"
if [[ "$ra7_version" != 4.7.2.stable.mono.* ]]; then
  echo "Godot 4.7.2 .NET required; found $ra7_version" >&2
  exit 1
fi
if ! command -v dotnet >/dev/null || ! dotnet --list-sdks | /usr/bin/grep -Eq '^(8|9|[1-9][0-9])\.'; then
  echo 'Install .NET SDK 8 or newer: https://dotnet.microsoft.com/download/dotnet/8.0' >&2
  exit 1
fi
# Build with optimization; MSBuild tracks option and source changes.
dotnet build --nologo -p:Optimize=true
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
