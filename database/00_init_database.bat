@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp000_init_database.ps1" %*
if errorlevel 1 pause
