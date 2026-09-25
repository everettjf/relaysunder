# verify_windows_runtime.ps1 — 在解压后的 Windows 测试包执行无头验证。
# 学习与使用：先读 gameRoot 与 audit 循环；此脚本需随带诊断功能的测试包运行。
# 相关指南：CONTRIBUTING.md、tools/README.md。

# Run from an extracted Windows test package. This performs headless checks only.
$ErrorActionPreference = 'Stop'
$gameRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$gameExe = Join-Path $gameRoot 'Orbiraze.exe'
$checkRoot = Join-Path ([IO.Path]::GetTempPath()) ('orbiraze-check-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $checkRoot | Out-Null
foreach ($audit in @('simulation', 'ui')) {
    $arguments = if ($audit -eq 'simulation') { @('--headless', '--', '--self-test') } else { @('--headless', '--', '--ui-layout-audit', '--settle-audio') }
    $stdout = Join-Path $checkRoot ($audit + '.out.log')
    $stderr = Join-Path $checkRoot ($audit + '.err.log')
    $process = Start-Process -FilePath $gameExe -ArgumentList $arguments -WorkingDirectory $checkRoot -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
    if (!$process.WaitForExit(120000)) { $process.Kill(); throw "Timed out: $audit. Logs: $checkRoot" }
    $process.Refresh()
    $output = (Get-Content $stdout -Raw) + (Get-Content $stderr -Raw)
    $markers = if ($audit -eq 'simulation') { @('TESTS_OK') } else { @('UI_LAYOUT_OK', 'NAVAL_CONTROLS_OK', 'MATCH_FLOW_OK', 'DISPLAY_DEFAULTS_OK', 'TUTORIAL_MODES_OK', 'ATLAS_RECRUIT_OK', 'AEGIS_BUILD_OK', 'CAMERA_INPUT_OK', 'SHIPYARD_PICK_OK', 'BUILDING_PICK_OK', 'FIELD_MANUAL_OK', 'PRODUCTION_FEEDBACK_OK', 'MIXED_PRODUCER_ORDERS_OK', 'ATTACK_MOVE_TARGETING_OK', 'SETTINGS_SAVE_RECOVERY_OK', 'AUDIO_VISIBILITY_OK') }
    if ($process.ExitCode -ne 0 -or $output -match 'ERROR:|SCRIPT ERROR:|TESTS_FAILED') { throw "Failed: $audit. Logs: $checkRoot" }
    foreach ($marker in $markers) { if (!$output.Contains($marker)) { throw "Missing $marker. Logs: $checkRoot" } }
    Write-Host "PASS $audit"
}
Write-Host "Headless checks passed. Logs: $checkRoot. Native display, input and complete-match checks still required."
