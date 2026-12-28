@echo off
setlocal
title SOVEREIGN - The Ages of Humanity
pushd "%~dp0" || exit /b 1
if not exist ".tools\ages-0121\SOVEREIGN.exe" (
    popd
    echo The v0.12.1 Windows package is missing. Open Play SOVEREIGN.cmd to run this checkout.
    pause
    exit /b 1
)
start "" ".tools\ages-0121\SOVEREIGN.exe"
set "SOVEREIGN_EXIT=%ERRORLEVEL%"
popd
exit /b %SOVEREIGN_EXIT%
