# verify_windows_runtime.ps1 — Smoke-test the extracted Windows production export.
# Read docs/WINDOWS_BUILD.md before use. Diagnostic markers require a separate diagnostics-enabled export.
param([switch]$Diagnostics)

$ErrorActionPreference = 'Stop'
$gameRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$gameExe = Join-Path $gameRoot 'RelaySunder.exe'
if (!(Test-Path $gameExe)) { throw "Missing $gameExe" }
$checkRoot = Join-Path ([IO.Path]::GetTempPath()) ('relaysunder-check-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $checkRoot | Out-Null
$audits = if ($Diagnostics) { @('simulation', 'ui') } else { @('startup') }
foreach ($audit in $audits) {
    $arguments = switch ($audit) {
        'simulation' { @('--headless', '--', '--self-test') }
        'ui' { @('--headless', '--', '--ui-layout-audit', '--settle-audio') }
        default { @('--headless', '--quit-after', '180') }
    }
    $stdout = Join-Path $checkRoot ($audit + '.out.log')
    $stderr = Join-Path $checkRoot ($audit + '.err.log')
    $process = Start-Process -FilePath $gameExe -ArgumentList $arguments -WorkingDirectory $checkRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
    if (!$process.WaitForExit(120000)) { $process.Kill(); throw "Timed out: $audit. Logs: $checkRoot" }
    $process.Refresh()
    $output = (Get-Content $stdout -Raw) + (Get-Content $stderr -Raw)
    if ($process.ExitCode -ne 0 -or $output -match 'ERROR:|SCRIPT ERROR:|TESTS_FAILED') {
        throw "Failed: $audit. Logs: $checkRoot"
    }
    if ($Diagnostics) {
        $markers = if ($audit -eq 'simulation') { @('TESTS_OK') } else { @('UI_LAYOUT_OK', 'MATCH_FLOW_OK', 'DISPLAY_DEFAULTS_OK') }
        foreach ($marker in $markers) { if (!$output.Contains($marker)) { throw "Missing $marker. Logs: $checkRoot" } }
    }
    Write-Host "PASS $audit"
}
Write-Host "WINDOWS_RUNTIME_SMOKE_OK Logs: $checkRoot"
