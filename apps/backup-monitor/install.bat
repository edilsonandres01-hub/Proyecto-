@echo off
setlocal
cd /d "%~dp0"

where python >nul 2>nul
if errorlevel 1 (
  echo ERROR: Python no esta en PATH. Instale Python 3.10+ desde https://www.python.org/downloads/
  echo Marque "Add python.exe to PATH" durante la instalacion.
  exit /b 1
)

if not exist ".venv\Scripts\python.exe" (
  echo Creando entorno virtual...
  python -m venv .venv
  if errorlevel 1 exit /b 1
)

call ".venv\Scripts\activate.bat"
python -m pip install --upgrade pip
pip install -r requirements.txt
if errorlevel 1 exit /b 1

if not exist "data" mkdir data
if not exist "data\settings.json" copy /Y "config\settings.json" "data\settings.json" >nul

echo.
echo Instalacion completa.
echo Ejecute run.bat para iniciar la aplicacion.
echo.
endlocal
