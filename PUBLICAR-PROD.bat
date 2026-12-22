@echo off
title Aportes - Publicar PRODUCCION (192.168.20.110:8290)
cd /d "%~dp0"
echo.
echo  Aportes - PRODUCCION
echo  URL: http://192.168.20.110:8290/Aportes/
echo  Publica: https://app.sanidad.org.ar/Aportes/ (nginx - 110:8290)
echo.
echo  Pedira escribir SI en mayusculas.
echo  Requisitos: Docker Desktop abierto. SSH va a pedir contrasena.
echo  No toca :8200-:8280.
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publicar.ps1" -Profile Prod
echo.
pause
