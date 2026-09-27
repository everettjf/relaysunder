# run-windows.ps1 — Discover dependencies, build/import, and launch the source game.
# Read README.md first. Arguments after the script name are passed unchanged to Godot.
# No downloads or machine-wide policy changes; failures stop before launching stale code.
$ErrorActionPreference = 'Stop'
$gameArgs = @($args)
try {
    Set-Location -LiteralPath $PSScriptRoot
    if ($gameArgs.Count -gt 0 -and $gameArgs[0] -in @('--help', '-h')) {
        Write-Host 'Usage: run.cmd [Godot arguments]. Requires .NET SDK 8+ and Godot 4.7.2 .NET.'
        Write-Host 'Set RA7_GODOT to the console editor executable, or put it in tools/godot or PATH.'
        exit 0
    }
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (!$dotnet) { throw 'Install the .NET SDK: https://dotnet.microsoft.com/download/dotnet/8.0' }
    $sdks = & $dotnet.Source --list-sdks
    if ($LASTEXITCODE -ne 0 -or !($sdks | Where-Object { $_ -match '^(8|9|[1-9][0-9])\.' })) { throw '.NET SDK 8 or newer is required (the runtime alone is not enough).' }
    $editor = $env:RA7_GODOT
    if (!$editor) { $editor = $env:GODOT_EXE }
    if (!$editor) {
        $local = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'tools/godot') -Filter '*mono*console.exe' -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($local) { $editor = $local.FullName }
    }
    if (!$editor) {
        foreach ($name in @('Godot_v4.7.2-stable_mono_win64_console.exe', 'godot-mono.exe', 'godot.exe')) {
            $found = Get-Command $name -ErrorAction SilentlyContinue
            if ($found) { $editor = $found.Source; break }
        }
    }
    if (!$editor -or !(Test-Path -LiteralPath $editor -PathType Leaf)) { throw 'Install Godot 4.7.2 .NET from https://godotengine.org/download/windows/ and set RA7_GODOT to its console .exe.' }
    $version = & $editor --version
    if ($LASTEXITCODE -ne 0 -or "$version" -notmatch '^4\.7\.2\.stable\.mono\.') { throw "Godot 4.7.2 .NET is required. Found: $version" }
    & $dotnet.Source build --nologo -p:Optimize=true
    if ($LASTEXITCODE -ne 0) { throw 'Build failed; game was not launched.' }
    & $editor --headless --path $PSScriptRoot --import --editor --quit
    if ($LASTEXITCODE -ne 0) { throw 'Asset import failed; game was not launched.' }
    $cache = New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot '.build-cache')
    [IO.File]::WriteAllText((Join-Path $cache.FullName '.gdignore'), '')
    $log = Join-Path $cache.FullName ('game-' + [Guid]::NewGuid().ToString('N') + '.log')
    Write-Host "Game log: $log"
    & $editor --path $PSScriptRoot --log-file $log @gameArgs
    $gameExit = $LASTEXITCODE
    if ($gameExit -eq 0 -and $gameArgs -contains '--generate-map-previews') {
        & $editor --headless --path $PSScriptRoot --import --editor --quit
        $gameExit = $LASTEXITCODE
    }
    exit $gameExit
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
