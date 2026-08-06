@echo off
chcp 65001 >nul
title Copiar Backup Monitor
setlocal EnableExtensions

set "DEST=C:\Users\edilson.alvarez\Documents\Grabaciones de sonido\backup-monitor"
set "SRC=%~dp0"

echo ============================================
echo  Copiar Backup Monitor a Documents
echo ============================================
echo.
echo Origen:  %SRC%
echo Destino: %DEST%
echo.

if not exist "C:\Users\edilson.alvarez\Documents\Grabaciones de sonido" (
  echo [ERROR] No existe la carpeta destino:
  echo C:\Users\edilson.alvarez\Documents\Grabaciones de sonido
  echo.
  echo Creela o ajuste la ruta en este script.
  pause
  exit /b 1
)

echo Creando carpeta destino...
mkdir "%DEST%" 2>nul

echo Copiando archivos ^(excepto .venv y datos temporales^)...
robocopy "%SRC%." "%DEST%" /E /XD .venv __pycache__ data\demo_share .git /XF *.pyc /NFL /NDL /NJH /NJS /nc /ns /np
set "RC=%ERRORLEVEL%"

rem robocopy codes 0-7 are success
if %RC% GEQ 8 (
  echo.
  echo [ERROR] Fallo la copia. Codigo robocopy=%RC%
  pause
  exit /b 1
)

echo.
echo Copia completada.
echo Destino: %DEST%
echo.
echo Siguiente paso:
echo  1^) Abra esa carpeta
echo  2^) Doble clic en INICIAR.bat
echo  3^) Abra http://127.0.0.1:8787  o  abrir.html
echo.

explorer "%DEST%"
pause
endlocal
