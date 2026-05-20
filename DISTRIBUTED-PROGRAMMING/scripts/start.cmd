@echo off
REM Run docker-up.cmd first. Passwords match appsettings.json (PA7).

set "ROOT=%~dp0.."
set "REDIS_PASSWORD=123321qwe"
set "RABBITMQ_USERNAME=valuator"
set "RABBITMQ_PASSWORD=123321qwe"
set "DB_ENV=set DB_MAIN=localhost:6000&& set DB_RU=localhost:6001&& set DB_EU=localhost:6002&& set DB_ASIA=localhost:6003&&"
set "MW_ENV=set REDIS_PASSWORD=%REDIS_PASSWORD%&& set RABBITMQ_HOSTNAME=localhost&& set RABBITMQ_USERNAME=%RABBITMQ_USERNAME%&& set RABBITMQ_PASSWORD=%RABBITMQ_PASSWORD%&&"
set "RB_ENV=set RABBITMQ_HOSTNAME=localhost&& set RABBITMQ_USERNAME=%RABBITMQ_USERNAME%&& set RABBITMQ_PASSWORD=%RABBITMQ_PASSWORD%&&"

pushd "%ROOT%"
dotnet build ds-2026.sln -c Debug -v q
if errorlevel 1 (
    echo Build failed.
    popd
    pause
    exit /b 1
)
popd

start "Valuator 5001" /d "%ROOT%\Valuator" cmd /c "%DB_ENV%%MW_ENV% dotnet run --no-build --urls http://0.0.0.0:5001"
start "Valuator 5002" /d "%ROOT%\Valuator" cmd /c "%DB_ENV%%MW_ENV% dotnet run --no-build --urls http://0.0.0.0:5002"
start "RankCalculator 1" /d "%ROOT%\RankCalculator" cmd /c "%DB_ENV%%MW_ENV% dotnet run --no-build"
start "RankCalculator 2" /d "%ROOT%\RankCalculator" cmd /c "%DB_ENV%%MW_ENV% dotnet run --no-build"
start "EventsLogger 1" /d "%ROOT%\EventsLogger" cmd /c "set EVENTS_LOGGER_INSTANCE=1&& %RB_ENV% dotnet run --no-build"
start "EventsLogger 2" /d "%ROOT%\EventsLogger" cmd /c "set EVENTS_LOGGER_INSTANCE=2&& %RB_ENV% dotnet run --no-build"
start "Nginx" /d C:\nginx nginx.exe -c "%ROOT%\nginx\conf\nginx.conf"

echo.
echo Started: http://localhost:8080  http://localhost:5001  http://localhost:5002
echo RabbitMQ UI: http://localhost:15672  user %RABBITMQ_USERNAME%  password %RABBITMQ_PASSWORD%
pause
