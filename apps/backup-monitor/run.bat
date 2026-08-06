@echo off
setlocal
cd /d "%~dp0"

if not exist ".venv\Scripts\python.exe" (
  echo.
  echo [ERROR] Primero ejecute INICIAR.bat o install.bat
  echo.
  pause
  exit /b 1
)

set BACKUP_MONITOR_DATA=%cd%\data
set BACKUP_MONITOR_SETTINGS=%cd%\data\settings.json

echo.
echo Iniciando Backup Monitor...
echo *** Deje esta ventana abierta ***
echo Abriendo http://127.0.0.1:8787 ...
echo.

start "" cmd /c "timeout /t 2 /nobreak >nul & start http://127.0.0.1:8787/"
".venv\Scripts\python.exe" -m backup_monitor
echo.
pause
endlocal
