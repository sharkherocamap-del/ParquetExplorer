@echo off
rem Called by build scripts. Do not use SETLOCAL here; VSROOT is returned to the caller.
set "VSROOT="
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" goto missing
for /f "usebackq delims=" %%I in (`"%VSWHERE%" -latest -products * -version "[17.8,19.0)" -requires Microsoft.Component.MSBuild -property installationPath`) do set "VSROOT=%%I"
if not defined VSROOT goto missing
if not exist "%VSROOT%\MSBuild\Current\Bin\MSBuild.exe" goto missing
exit /b 0
:missing
echo Install or update Visual Studio 2022 17.8+ with .NET desktop development.
echo https://visualstudio.microsoft.com/downloads/
exit /b 1
