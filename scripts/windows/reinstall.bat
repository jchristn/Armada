@echo off
setlocal
if /I "%~1"=="-h" goto :armada_usage
if /I "%~1"=="--help" goto :armada_usage
if "%~1"=="/?" goto :armada_usage
goto :armada_main
:armada_usage
echo(Uninstall the armada CLI when it is installed, then build, redeploy the dashboard and install it again.
echo(Fails while an Armada server is running.
echo(Usage: scripts\windows\reinstall.bat [^<framework^> ^| -f ^<framework^> ^| --framework ^<framework^>] [-k^|--insecure]
echo(  ^<framework^>  net10.0 (default, or ARMADA_TARGET_FRAMEWORK; the only supported framework)
echo(  --insecure   also -k, --no-strict-ssl, --ignore-cert-errors: skip TLS certificate checks for npm/Node only
exit /b 0
:armada_main

set "SCRIPT_DIR=%~dp0"
if "%SCRIPT_DIR:~-1%"=="\" set "SCRIPT_DIR=%SCRIPT_DIR:~0,-1%"
call "%SCRIPT_DIR%\resolve-framework.bat" %*
if errorlevel 1 exit /b 1
if defined ARMADA_UNEXPECTED_ARG goto :armada_bad_arg

where dotnet >nul 2>nul
if errorlevel 1 (
    echo ERROR: dotnet was not found on PATH. Install the .NET SDK: https://dotnet.microsoft.com/download 1>&2
    exit /b 1
)

echo.
echo [reinstall] Checking for a running Armada server...
call :armada_check_running
if defined ARMADA_RUNNING_PID goto :armada_running_error

echo.
echo [reinstall] Removing the existing global armada CLI tool...
dotnet tool list --global 2>nul | findstr /B /I /C:"armada " /C:"armadaai " /C:"armadaai.helm " /C:"armada.helm " >nul
if errorlevel 1 (
    echo [reinstall] The armada CLI global tool is not installed; continuing.
) else (
    call :armada_uninstall_tools
    if errorlevel 1 exit /b 1
)

echo.
echo [reinstall] Running fresh install...
call "%SCRIPT_DIR%\install.bat" %ARMADA_FORWARD_FRAMEWORK_ARGS%
exit /b %ERRORLEVEL%

:armada_bad_arg
echo ERROR: Unexpected argument: %ARMADA_UNEXPECTED_ARG% (run with -h for usage) 1>&2
exit /b 2

:armada_check_running
REM Sets ARMADA_RUNNING_PID to a running Admiral's PID (the published Armada.Server.exe or a dotnet host of
REM Armada.Server.dll), or clears it.
set "ARMADA_RUNNING_PID="
for /f "usebackq delims=" %%P in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT_DIR%\stop-armada-server.ps1" -List`) do set "ARMADA_RUNNING_PID=%%P"
exit /b 0

:armada_running_error
echo ERROR: An Armada server is running (PID %ARMADA_RUNNING_PID%). Stop it with powershell -File scripts\windows\stop-armada-server.ps1 and try again. 1>&2
exit /b 1

:armada_uninstall_tools
rem Uninstall the armada CLI global tool under its id (Armada) and its earlier ids (ArmadaAI, ArmadaAI.Helm, Armada.Helm).
dotnet tool list --global 2>nul | findstr /B /I /C:"armada " >nul
if not errorlevel 1 (
    call dotnet tool uninstall --global Armada
    if errorlevel 1 exit /b 1
)
dotnet tool list --global 2>nul | findstr /B /I /C:"armadaai " >nul
if not errorlevel 1 (
    call dotnet tool uninstall --global ArmadaAI
    if errorlevel 1 exit /b 1
)
dotnet tool list --global 2>nul | findstr /B /I /C:"armadaai.helm " >nul
if not errorlevel 1 (
    call dotnet tool uninstall --global ArmadaAI.Helm
    if errorlevel 1 exit /b 1
)
dotnet tool list --global 2>nul | findstr /B /I /C:"armada.helm " >nul
if not errorlevel 1 (
    call dotnet tool uninstall --global Armada.Helm
    if errorlevel 1 exit /b 1
)
exit /b 0
