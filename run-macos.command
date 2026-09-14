#!/bin/zsh
set -e
cd "$(dirname "$0")"
RA7_GODOT="${RA7_GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
if ! command -v dotnet >/dev/null; then
  echo 'Install the .NET SDK before running Signal Front.'
  exit 1
fi
# Rebuild so a previous unoptimized Debug assembly cannot be reused.
dotnet build --nologo -t:Rebuild -p:Optimize=true
"$RA7_GODOT" --headless --path "$PWD" --import --editor --quit
mkdir -p .build-cache
touch .build-cache/.gdignore
ra7_game_log="$(mktemp "$PWD/.build-cache/game-XXXXXX")"
echo "Game log: $ra7_game_log"
exec "$RA7_GODOT" --path "$PWD" --log-file "$ra7_game_log" "$@"
