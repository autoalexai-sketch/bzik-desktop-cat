@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if not exist ".\Bzik.exe" goto first
start "" ".\Bzik.exe"
exit /b %errorlevel%
:first
call ".\build.bat"
exit /b %errorlevel%
