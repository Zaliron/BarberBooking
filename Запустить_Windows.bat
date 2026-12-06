@echo off
chcp 65001 >nul
cd /d "%~dp0"

where py >nul 2>nul
if not errorlevel 1 (
    py -3 run_windows.py
    goto :end
)

where python >nul 2>nul
if not errorlevel 1 (
    python run_windows.py
    goto :end
)

echo Не найден Python 3.9+.
echo Установите Python с https://www.python.org/downloads/ и включите "Add Python to PATH".
pause

:end
