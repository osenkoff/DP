@echo off
set "ROOT=%~dp0.."
set "RESET=%~1"

pushd "%ROOT%"
if /I "%RESET%"=="-reset" (
    echo Recreating volumes - user valuator, password 123321qwe
    docker compose down -v
) else (
    docker compose down
)
docker compose up -d
popd

echo.
echo Redis ports 6000-6003  password 123321qwe
echo RabbitMQ http://localhost:15672  valuator / 123321qwe
if /I not "%RESET%"=="-reset" echo If login fails: docker-up.cmd -reset
pause
