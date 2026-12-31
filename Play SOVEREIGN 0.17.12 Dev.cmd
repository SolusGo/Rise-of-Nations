@echo off
setlocal
set "GAME=%~dp0.tools\seat-01712-dev"
if not exist "%GAME%\SOVEREIGN.exe" goto missing
if not exist "%GAME%\SOVEREIGN.pck" goto missing
if not exist "%GAME%\data_Sovereign_windows_x86_64\Sovereign.dll" goto missing
if not exist "%GAME%\data_Sovereign_windows_x86_64\coreclr.dll" goto missing
set "SOVEREIGN_ORIGINAL_APPDATA=%APPDATA%"
set "APPDATA=%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-01712"
if not exist "%APPDATA%" mkdir "%APPDATA%"
if not exist "%APPDATA%" goto missing
start "" /D "%GAME%" "%GAME%\SOVEREIGN.exe"
exit /b %ERRORLEVEL%

:missing
echo The SOVEREIGN 0.17.12 development installation is incomplete.
echo Keep the executable, resource pack and runtime folder together.
pause
exit /b 1
