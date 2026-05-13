@echo off
chcp 65001 >nul 
REM Скрипт запуска системы (PA6: шардирование Redis через DB_MAIN / DB_RU / DB_EU / DB_ASIA)

pushd %~dp0..
set "DB_MAIN=localhost:6000"
set "DB_RU=localhost:6001"
set "DB_EU=localhost:6002"
set "DB_ASIA=localhost:6003"
dotnet build ds-2026.sln -c Debug -v q
popd

start "Valuator 5001" /d ..\Valuator\ cmd /c "set DB_MAIN=localhost:6000&& set DB_RU=localhost:6001&& set DB_EU=localhost:6002&& set DB_ASIA=localhost:6003&& dotnet run --no-build --urls http://0.0.0.0:5001"
start "Valuator 5002" /d ..\Valuator\ cmd /c "set DB_MAIN=localhost:6000&& set DB_RU=localhost:6001&& set DB_EU=localhost:6002&& set DB_ASIA=localhost:6003&& dotnet run --no-build --urls http://0.0.0.0:5002"

REM Two RankCalculator instances
start "RankCalculator 1" /d ..\RankCalculator\ cmd /c "set DB_MAIN=localhost:6000&& set DB_RU=localhost:6001&& set DB_EU=localhost:6002&& set DB_ASIA=localhost:6003&& dotnet run --no-build"
start "RankCalculator 2" /d ..\RankCalculator\ cmd /c "set DB_MAIN=localhost:6000&& set DB_RU=localhost:6001&& set DB_EU=localhost:6002&& set DB_ASIA=localhost:6003&& dotnet run --no-build"

REM PA4: two EventsLogger instances (pub/sub)
start "EventsLogger 1" /d ..\EventsLogger\ cmd /c "set EVENTS_LOGGER_INSTANCE=1&& dotnet run --no-build"
start "EventsLogger 2" /d ..\EventsLogger\ cmd /c "set EVENTS_LOGGER_INSTANCE=2&& dotnet run --no-build"

start "Nginx" /d C:\nginx nginx.exe -c "%~dp0..\nginx\conf\nginx.conf"

echo.
echo All components started.
pause
