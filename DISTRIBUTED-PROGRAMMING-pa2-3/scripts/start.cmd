@echo off
chcp 65001 >nul 
REM Скрипт запуска системы

start "Valuator 5001" /d ..\Valuator\ dotnet run --no-build --urls "http://0.0.0.0:5001"
start "Valuator 5002" /d ..\Valuator\ dotnet run --no-build --urls "http://0.0.0.0:5002"

REM Два экземпляра RankCalculator
start "RankCalculator 1" /d ..\RankCalculator\ dotnet run --no-build
start "RankCalculator 2" /d ..\RankCalculator\ dotnet run --no-build

start "Nginx" /d C:\nginx nginx.exe -c "C:\Studying\ThirdCourse\DP\DISTRIBUTED-PROGRAMMING-pa3\nginx\conf\nginx.conf"

echo.
echo Все компоненты запущены.
pause