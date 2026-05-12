@echo off
chcp 65001 >nul

REM Stop only windows started by scripts/start.cmd
taskkill /F /T /FI "WINDOWTITLE eq Valuator 5001*"
taskkill /F /T /FI "WINDOWTITLE eq Valuator 5002*"
taskkill /F /T /FI "WINDOWTITLE eq RankCalculator 1*"
taskkill /F /T /FI "WINDOWTITLE eq RankCalculator 2*"
taskkill /F /T /FI "WINDOWTITLE eq EventsLogger 1*"
taskkill /F /T /FI "WINDOWTITLE eq EventsLogger 2*"
taskkill /F /T /FI "WINDOWTITLE eq Nginx*"

REM Fallback: kill dotnet processes started from EventsLogger project
powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter ""Name='dotnet.exe'"" | Where-Object { $_.CommandLine -like '*EventsLogger*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }" >nul 2>&1

REM Stop Nginx process if running
taskkill /F /IM nginx.exe

echo.
echo All components stopped.
pause