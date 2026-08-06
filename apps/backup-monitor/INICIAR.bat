@echo off
chcp 65001 >nul
title Backup Monitor
cd /d "%~dp0"

echo ============================================
echo   Backup Monitor - Inicio automatico
echo ============================================
echo.

where python >nul 2>nul
if errorlevel 1 (
  echo [ERROR] Python no esta instalado o no esta en el PATH.
  echo.
  echo 1^) Descargue Python 3.10+ desde:
  echo    https://www.python.org/downloads/
  echo 2^) En el instalador marque: "Add python.exe to PATH"
  echo 3^) Vuelva a ejecutar este archivo INICIAR.bat
  echo.
  pause
  exit /b 1
)

if not exist ".venv\Scripts\python.exe" (
  echo [1/3] Instalando dependencias ^(solo la primera vez^)...
  call install.bat
  if errorlevel 1 (
    echo.
    echo [ERROR] Fallo la instalacion. Revise el mensaje anterior.
    pause
    exit /b 1
  )
) else (
  echo [1/3] Entorno virtual OK
)

if not exist "data" mkdir data
if not exist "data\settings.json" copy /Y "config\settings.json" "data\settings.json" >nul

set BACKUP_MONITOR_DATA=%cd%\data
set BACKUP_MONITOR_SETTINGS=%cd%\data\settings.json

echo [2/3] Iniciando servidor en http://127.0.0.1:8787
echo [3/3] Abriendo pagina HTML y panel en 3 segundos...
echo.
echo *** Deje esta ventana ABIERTA mientras use la aplicacion ***
echo *** Si la cierra, la pagina dejara de cargar ***
echo.

start "" "%~dp0abrir.html"
start "" cmd /c "timeout /t 3 /nobreak >nul & start http://127.0.0.1:8787/"

".venv\Scripts\python.exe" -m backup_monitor
set ERR=%ERRORLEVEL%

echo.
if not "%ERR%"=="0" (
  echo [ERROR] El servidor se detuvo con codigo %ERR%.
  echo Si el puerto 8787 esta ocupado, cierre la otra instancia o cambie el puerto en data\settings.json
)
echo.
pause
exit /b %ERR%
