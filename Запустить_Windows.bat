@echo off
chcp 65001 >nul
set "EXE=%~dp0dist\windows\BarberBooking.exe"
if not exist "%EXE%" (
    echo Сборка не найдена: %EXE%
    echo Соберите её командой scripts\build-windows.ps1 или распакуйте BarberBooking-win-x64.zip.
    pause
    exit /b 1
)
start "" "%EXE%"
