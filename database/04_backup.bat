@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp004_backup.ps1" %*
if errorlevel 1 pause
