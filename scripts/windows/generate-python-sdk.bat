@echo off
setlocal
REM Regenerate the generated part of the Python client (sdk\python) from the
REM OpenAPI document of a throwaway in-process Admiral (never ~\.armada), or
REM check that the committed code is current. Needs the .NET SDK and Python 3.11
REM or later (ARMADA_PYTHON names the one to use).
REM Usage: scripts\windows\generate-python-sdk.bat [--check] [--no-build] [--document <file>]
REM Unknown arguments are rejected (exit 2), as in generate-python-sdk.sh.
set "REPO_ROOT=%~dp0..\.."
set "ARGS="
:parse
if "%~1"=="" goto run
set "ARG=%~1"
if /I "%ARG%"=="-h" goto help
if /I "%ARG%"=="--help" goto help
if "%ARG%"=="/?" goto help
if /I "%ARG%"=="--document" goto parse_document
if /I "%ARG%"=="--check" goto parse_flag
if /I "%ARG%"=="--no-build" goto parse_flag
echo ERROR: unknown argument %ARG% 1>&2
goto usage
:parse_flag
set "ARGS=%ARGS% %ARG%"
shift
goto parse
:parse_document
if "%~2"=="" (
    echo ERROR: --document needs a file 1>&2
    goto usage
)
set ARGS=%ARGS% --document "%~2"
shift
shift
goto parse
:help
echo(Regenerate sdk\python from the OpenAPI document of a throwaway Admiral; --check only compares.
echo(Usage: scripts\windows\generate-python-sdk.bat [--check] [--no-build] [--document ^<file^>]
exit /b 0
:usage
echo Usage: scripts\windows\generate-python-sdk.bat [--check] [--no-build] [--document ^<file^>] 1>&2
exit /b 2
:run
where dotnet >nul 2>nul
if errorlevel 1 (
    echo ERROR: dotnet was not found on PATH. Install the .NET SDK: https://dotnet.microsoft.com/download 1>&2
    exit /b 1
)
if "%ARMADA_PYTHON%"=="" set "ARMADA_PYTHON=python"
where "%ARMADA_PYTHON%" >nul 2>nul
if errorlevel 1 if not exist "%ARMADA_PYTHON%" (
    echo ERROR: Python was not found. Install Python 3.11 or later, or name it in ARMADA_PYTHON. 1>&2
    exit /b 1
)
"%ARMADA_PYTHON%" "%REPO_ROOT%\sdk\python\generator\generate.py" %ARGS%
exit /b %errorlevel%
