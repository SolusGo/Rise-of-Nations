@echo off
setlocal
title SOVEREIGN
pushd "%~dp0" || exit /b 1

rem No arguments means double-click play. Command-line and editor launches
rem keep using the source checkout below.
if not "%~1"=="" goto source
if not exist ".tools\seat-01814-final\SOVEREIGN.exe" goto source
if not exist ".tools\seat-01814-final\SOVEREIGN.pck" goto source
if not exist ".tools\seat-01814-final\data_Sovereign_windows_x86_64\Sovereign.dll" goto source
if not exist ".tools\seat-01814-final\data_Sovereign_windows_x86_64\coreclr.dll" goto source
start "" /D "%CD%\.tools\seat-01814-final" "%CD%\.tools\seat-01814-final\SOVEREIGN.exe"
set "SOVEREIGN_EXIT=%ERRORLEVEL%"
popd
exit /b %SOVEREIGN_EXIT%

:source
set "SOVEREIGN_EDITOR="
if defined SOVEREIGN_GODOT if exist "%SOVEREIGN_GODOT%" set "SOVEREIGN_EDITOR=%SOVEREIGN_GODOT%"
if not defined SOVEREIGN_EDITOR if exist ".godot\launcher-godot.txt" set /p SOVEREIGN_EDITOR=<".godot\launcher-godot.txt"
if defined SOVEREIGN_EDITOR if not exist "%SOVEREIGN_EDITOR%" set "SOVEREIGN_EDITOR="
if not defined SOVEREIGN_EDITOR (
    for /d %%D in (".tools\Godot*") do (
        for %%E in ("%%~fD\*mono_win64.exe") do if exist "%%~fE" set "SOVEREIGN_EDITOR=%%~fE"
    )
)
if not defined SOVEREIGN_EDITOR (
    for /f "delims=" %%E in ('powershell.exe -NoProfile -STA -Command "Add-Type -AssemblyName System.Windows.Forms; $picker = New-Object System.Windows.Forms.OpenFileDialog; $picker.Title = 'Select your Godot 4.4.1 .NET executable'; $picker.Filter = 'Godot executable' + [char]124 + 'Godot*.exe'; if ($picker.ShowDialog() -eq 'OK') { [Console]::WriteLine($picker.FileName) }"') do set "SOVEREIGN_EDITOR=%%E"
)
if not defined SOVEREIGN_EDITOR goto no_godot
for %%E in ("%SOVEREIGN_EDITOR%") do if not exist "%%~dpEGodotSharp" goto no_godot

if not exist ".godot" mkdir ".godot"
> ".godot\launcher-godot.txt" <nul set /p "=%SOVEREIGN_EDITOR%"
if exist ".tools\dotnet\dotnet.exe" (
    set "DOTNET_ROOT=%CD%\.tools\dotnet"
    set "PATH=%CD%\.tools\dotnet;%PATH%"
)
if exist ".tools\packages\godot.net.sdk" set "NUGET_PACKAGES=%CD%\.tools\packages"
if exist ".godot\mono\temp\bin\Debug\Sovereign.dll" goto launch

where dotnet.exe >nul 2>&1
if errorlevel 1 goto no_sdk
echo Building SOVEREIGN for the first launch...
dotnet build "Sovereign.csproj"
if errorlevel 1 goto build_failed

:launch
if not "%~1"=="" goto launch_with_arguments
start "" "%SOVEREIGN_EDITOR%" --path "%CD%"
set "SOVEREIGN_EXIT=%ERRORLEVEL%"
popd
exit /b %SOVEREIGN_EXIT%

:launch_with_arguments
start "" /wait "%SOVEREIGN_EDITOR%" --path "%CD%" %*
set "SOVEREIGN_EXIT=%ERRORLEVEL%"
popd
exit /b %SOVEREIGN_EXIT%

:no_godot
echo Godot 4.4.1 .NET could not be found.
echo Extract the .NET edition with the GodotSharp folder beside its executable.
echo Double-click this launcher again to choose it.
pause
exit /b 1

:no_sdk
echo The .NET 8 SDK is needed for the first build. Installation links are in README.md.
pause
exit /b 1

:build_failed
echo SOVEREIGN could not build. See the error above and README.md.
pause
exit /b 1
