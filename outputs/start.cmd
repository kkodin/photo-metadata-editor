@echo off
powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -File "%~dp0photo-timestamp.ps1"
if errorlevel 1 pause
