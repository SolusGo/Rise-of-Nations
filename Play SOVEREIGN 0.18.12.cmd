@echo off
setlocal
set "GAME=%~dp0.tools\seat-01812-final"
if not exist "%GAME%\SOVEREIGN.exe" goto missing
if not exist "%GAME%\SOVEREIGN.pck" goto missing
if not exist "%GAME%\data_Sovereign_windows_x86_64\Sovereign.dll" goto missing
if not exist "%GAME%\data_Sovereign_windows_x86_64\coreclr.dll" goto missing
start "" /D "%GAME%" "%GAME%\SOVEREIGN.exe"
exit /b %ERRORLEVEL%

:missing
echo The SOVEREIGN 0.18.12 installation is incomplete.
echo Keep the executable, resource pack and runtime folder together.
pause
exit /b 1
