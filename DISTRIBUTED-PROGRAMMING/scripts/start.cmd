@echo off
chcp 65001 >nul 
REM Скрипт запуска системы

pushd %~dp0..
dotnet build ds-2026.sln -c Debug -v q
popd

start "Valuator 5001" /d ..\Valuator\ dotnet run --no-build --urls "http://0.0.0.0:5001"
start "Valuator 5002" /d ..\Valuator\ dotnet run --no-build --urls "http://0.0.0.0:5002"

REM Два экземпляра RankCalculator
start "RankCalculator 1" /d ..\RankCalculator\ dotnet run --no-build
start "RankCalculator 2" /d ..\RankCalculator\ dotnet run --no-build

REM PA4: два экземпляра EventsLogger (pub/sub)
start "EventsLogger 1" /d ..\EventsLogger\ cmd /c "set EVENTS_LOGGER_INSTANCE=1&& dotnet run --no-build"
start "EventsLogger 2" /d ..\EventsLogger\ cmd /c "set EVENTS_LOGGER_INSTANCE=2&& dotnet run --no-build"

start "Nginx" /d C:\nginx nginx.exe -c "%~dp0..\nginx\conf\nginx.conf"

echo.
echo Все компоненты запущены.
pause