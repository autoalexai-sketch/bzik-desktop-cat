@echo off
rem Builds Bzik.exe with the C# compiler that ships with Windows, then starts it.
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc
if not exist Bzik.cs goto nosrc
for %%F in (sit_r.png run_r.png run_l.png sleep_r.png call_r.png tap.png meow.wav purr.wav) do if not exist art\%%F goto nosrc

taskkill /im Bzik.exe /f >nul 2>nul
rem Windows may hold the old exe for a moment after the cat is closed: wait up to 15 seconds.
set /a TRIES=0
:waitexe
if not exist Bzik.exe goto build
del Bzik.exe >nul 2>nul
if not exist Bzik.exe goto build
set /a TRIES+=1
if %TRIES% geq 15 goto locked
ping -n 2 127.0.0.1 >nul
goto waitexe
:build
set "RES="
for %%F in (art\*.png art\*.wav) do call set "RES=%%RES%% /resource:%%F,%%~nxF"
rem Every folder in friends becomes one more character.
for /d %%D in (friends\*) do for %%N in (name.txt idle.png move.png sleep.png call.png tap.png call.wav done.wav snore.wav) do if not exist "%%D\%%N" goto nosrc
for /d %%D in (friends\*) do for %%N in (name.txt idle.png move.png sleep.png call.png tap.png call.wav done.wav snore.wav) do call set "RES=%%RES%% /resource:%%D\%%N,%%~nxD/%%N"
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /out:Bzik.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll %RES% Bzik.cs
if errorlevel 1 goto failed
start "" Bzik.exe
exit /b 0

:locked
echo Bzik.exe is still in use. Right-click the cat icon near the clock, choose Exit, then run build.bat again.
goto end
:nocsc
echo C# compiler not found. Enable .NET Framework 4.8 in Windows Features.
goto end
:nosrc
echo Files are missing. Extract the whole zip first, then run build.bat again.
goto end
:failed
echo.
echo BUILD FAILED. Take a screenshot of this window.
:end
pause
exit /b 1
