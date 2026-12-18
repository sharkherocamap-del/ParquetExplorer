@echo off
setlocal
cd /d "%~dp0"
if not exist "tests\Smoke\bin\Release\net48\Smoke.exe" (
 call Build.bat || exit /b 1
)
"tests\Smoke\bin\Release\net48\Smoke.exe" %*
if errorlevel 1 (echo Smoke tests failed. & exit /b 1)
echo Smoke tests passed.
exit /b 0
