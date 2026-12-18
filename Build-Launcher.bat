@echo off
setlocal
cd /d "%~dp0"
if "%~1"=="" (echo Usage: Build-Launcher.bat OUTPUT_DIRECTORY & exit /b 1)
set "OUT=%~f1"
if not exist "%OUT%" mkdir "%OUT%" || exit /b 1
call Find-VS.bat || exit /b 1
if not exist "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" (
 echo Install Desktop development with C++ in Visual Studio Installer for the native launcher.
 exit /b 1
)
call "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" || exit /b 1
cl /nologo /std:c++17 /utf-8 /EHsc /W4 /O2 /MT /DUNICODE /D_UNICODE /Fo"%OUT%\Launcher.obj" /Fe"%OUT%\ParquetExplorer.exe" "src\Launcher\Launcher.cpp" /link /SUBSYSTEM:WINDOWS user32.lib shell32.lib advapi32.lib || exit /b 1
del /q "%OUT%\Launcher.obj" 2>nul
exit /b 0
