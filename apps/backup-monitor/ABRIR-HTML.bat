@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo Abriendo pagina HTML de Backup Monitor...
start "" "%~dp0abrir.html"
exit /b 0
