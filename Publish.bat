@echo off
setlocal
cd /d "%~dp0"
call Build.bat || goto fail
call Run-Tests.bat || goto fail
set "OUT=%CD%\dist\ParquetExplorer"
if exist "%OUT%" rmdir /s /q "%OUT%"
mkdir "%OUT%" || goto fail
for %%F in (ParquetExplorer.App.exe ParquetExplorer.App.exe.config duckdb.dll Newtonsoft.Json.dll Guide.json) do (
 copy /y "src\ParquetExplorer\bin\Release\net48\%%F" "%OUT%\%%F" >nul || goto fail
)
call Build-Launcher.bat "%OUT%" || goto fail
start "" /wait "%OUT%\ParquetExplorer.exe" --check-prerequisites
if errorlevel 1 goto fail
copy /y README.md "%OUT%\README.md" >nul || goto fail
copy /y CHANGELOG.md "%OUT%\CHANGELOG.md" >nul || goto fail
copy /y THIRD-PARTY-NOTICES.md "%OUT%\THIRD-PARTY-NOTICES.md" >nul || goto fail
powershell -NoProfile -Command "Compress-Archive -Path 'dist\ParquetExplorer\*' -DestinationPath 'dist\ParquetExplorer-V2.2-net48-win-x64.zip' -Force" || goto fail
echo Published: dist\ParquetExplorer-V2.2-net48-win-x64.zip
if /i not "%~1"=="--ci" pause
exit /b 0
:fail
echo Publish failed. Review the errors above.
if /i not "%~1"=="--ci" pause
exit /b 1
