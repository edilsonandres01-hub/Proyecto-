@echo off
setlocal
cd /d "%~dp0"

if not exist ".venv\Scripts\python.exe" (
  echo Primero ejecute install.bat
  exit /b 1
)

set BACKUP_MONITOR_DATA=%cd%\data
set BACKUP_MONITOR_SETTINGS=%cd%\data\settings.json

echo Iniciando Backup Monitor...
echo Abra el navegador en http://127.0.0.1:8787
".venv\Scripts\python.exe" -m backup_monitor
endlocal
