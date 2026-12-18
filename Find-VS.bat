@echo off
set "VSROOT="
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"

if not exist "%VSWHERE%" goto missing

set "VSOUT=%TEMP%\ParquetExplorer_vs_%RANDOM%_%RANDOM%.txt"

"%VSWHERE%" -latest -products * -version "[17.8,19.0)" -requires Microsoft.Component.MSBuild -property installationPath > "%VSOUT%"

set /p VSROOT=<"%VSOUT%"
del "%VSOUT%" 2>nul

if not defined VSROOT goto missing

if not exist "%VSROOT%\MSBuild\Current\Bin\MSBuild.exe" goto missing

echo Visual Studio found: "%VSROOT%"
exit /b 0

:missing
echo Compatible Visual Studio installation not found.
exit /b 1
