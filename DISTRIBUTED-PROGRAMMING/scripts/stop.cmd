@echo off
chcp 65001 >nul

taskkill /F /IM dotnet.exe

REM Завершаем Nginx
taskkill /F /IM nginx.exe

echo.
echo Все компоненты остановлены.
pause