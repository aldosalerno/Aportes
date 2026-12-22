@echo off
title Aportes - Publicar TEST (192.168.20.122:8290)
cd /d "%~dp0"
echo.
echo  Aportes - TEST
echo  URL: http://192.168.20.122:8290/Aportes/
echo  Health: http://192.168.20.122:8290/health
echo.
echo  Requisitos: Docker Desktop abierto. SSH va a pedir contrasena.
echo  No toca :8200-:8280.
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publicar.ps1" -Profile Test
echo.
pause
