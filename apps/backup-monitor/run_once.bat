@echo off
setlocal
cd /d "%~dp0"
if not exist ".venv\Scripts\python.exe" (
  echo Primero ejecute install.bat
  exit /b 1
)
set BACKUP_MONITOR_DATA=%cd%\data
set BACKUP_MONITOR_SETTINGS=%cd%\data\settings.json
".venv\Scripts\python.exe" -c "from backup_monitor.runner import run_daily_check; import json; print(json.dumps(run_daily_check(), ensure_ascii=False, indent=2, default=str))"
endlocal
