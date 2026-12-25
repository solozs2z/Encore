@echo off
setlocal
cd /d "%~dp0"
set "ENCORE=%~dp0src\Encore\bin\Release\net10.0-windows10.0.26100.0\win-x64\Encore.exe"
powershell -NoProfile -Command "Get-Process Encore -ErrorAction SilentlyContinue | Where-Object Path -eq $env:ENCORE | ForEach-Object { Stop-Process -InputObject $_ -Force; [void]$_.WaitForExit(5000) }"
echo Building Encore
dotnet build src\Encore -c Release -v q --nologo
if errorlevel 1 exit /b 1
start "" "%ENCORE%"
echo Encore is open
