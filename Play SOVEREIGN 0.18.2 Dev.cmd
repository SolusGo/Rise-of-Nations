@echo off
setlocal
set "GAME=%~dp0.tools\seat-0182h-dev"
if not exist "%GAME%\SOVEREIGN.exe" goto missing
if not exist "%GAME%\SOVEREIGN.pck" goto missing
if not exist "%GAME%\data_Sovereign_windows_x86_64\Sovereign.dll" goto missing
if not exist "%GAME%\data_Sovereign_windows_x86_64\coreclr.dll" goto missing
set "SOVEREIGN_ORIGINAL_APPDATA=%APPDATA%"
set "APPDATA=%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-0182"
if not exist "%APPDATA%" mkdir "%APPDATA%"
if not exist "%APPDATA%" goto missing
set "PACING=--disable-vsync --max-fps 60"
if defined SOVEREIGN_USE_VSYNC set "PACING=--max-fps 60"
start "" /D "%GAME%" "%GAME%\SOVEREIGN.exe" %PACING%
exit /b %ERRORLEVEL%

:missing
echo The SOVEREIGN 0.18.2 development installation is incomplete.
echo Keep the executable, resource pack and runtime folder together.
pause
exit /b 1
