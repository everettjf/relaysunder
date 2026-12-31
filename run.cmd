@echo off
rem Windows double-click entry; scope execution policy to this process only.
rem Read README.md and run-windows.ps1 for dependency discovery and build behavior.
setlocal
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0run-windows.ps1" %*
set "rs_exit=%errorlevel%"
if not "%rs_exit%"=="0" pause
exit /b %rs_exit%
