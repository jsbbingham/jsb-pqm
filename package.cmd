@echo off
setlocal
set "ROOT=%~dp0"
if not exist "%ROOT%dist" mkdir "%ROOT%dist"
if not exist "%ROOT%dist\README.txt" copy /Y "%ROOT%installer\PORTABLE-README.txt" "%ROOT%dist\README.txt" >nul
powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -Path '%ROOT%dist\jsb-pqm.exe','%ROOT%dist\jsb-pqm-cli.exe','%ROOT%dist\README.txt' -DestinationPath '%ROOT%dist\jsb-pqm-portable.zip' -Force"
if errorlevel 1 exit /b 1
echo Packaged %ROOT%dist\jsb-pqm-portable.zip
