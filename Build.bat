@echo off
setlocal
cd /d "%~dp0"
call Find-VS.bat || goto fail
"%VSROOT%\MSBuild\Current\Bin\MSBuild.exe" ParquetExplorer.sln /restore /t:Rebuild /p:Configuration=Release /m /nologo || goto fail
if not exist "src\ParquetExplorer\bin\Release\net48\ParquetExplorer.App.exe" goto fail
if not exist "src\ParquetExplorer\bin\Release\net48\duckdb.dll" goto fail
echo Build complete. To package the launcher and application, run Publish.bat.
exit /b 0
:fail
echo Build failed. Review the errors above.
exit /b 1
