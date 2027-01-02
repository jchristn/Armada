@echo off
rem ============================================================================
rem  update.bat - pull the Armada images named in a compose file and recreate the stack.
rem
rem  Non-destructive: named volumes and the bind-mounted db\ and logs\ folders are
rem  preserved. For a destructive reset use docker\armada\factory\reset.bat.
rem
rem  Usage:   update.bat [compose-file]
rem  Default: docker\armada\compose.yaml
rem  Example: update.bat armada\compose.split.yaml
rem           update.bat proxy\compose.yaml
rem ============================================================================
setlocal
set "SCRIPT_DIR=%~dp0"
set "COMPOSE_FILE=%~1"
if "%COMPOSE_FILE%"=="" set "COMPOSE_FILE=armada\compose.yaml"
if not exist "%COMPOSE_FILE%" set "COMPOSE_FILE=%SCRIPT_DIR%%COMPOSE_FILE%"

if not exist "%COMPOSE_FILE%" (
  echo Compose file not found: %COMPOSE_FILE%
  exit /b 1
)

echo ========================================
echo  Armada Update
echo  Compose file: %COMPOSE_FILE%
echo ========================================

rem The Admiral's compose files mount the vault's master key from here (from 2.0.0). Without it the stack does not start.
for %%I in ("%COMPOSE_FILE%") do set "KEY_DIR=%%~dpIsecrets"
set "KEY_FILE=%KEY_DIR%\master.key"
if not "%ARMADA_MASTER_KEY_FILE%"=="" set "KEY_FILE=%ARMADA_MASTER_KEY_FILE%"
findstr /c:"armada-master-key" "%COMPOSE_FILE%" >nul
if errorlevel 1 goto :keyready
if exist "%KEY_FILE%" goto :keyready
echo.
echo Creating the master key %KEY_FILE%. Keep a copy of it, apart from the backups of db\.
if "%ARMADA_MASTER_KEY_FILE%"=="" if not exist "%KEY_DIR%" mkdir "%KEY_DIR%"
docker run --rm alpine:3 sh -c "head -c 32 /dev/urandom | base64" > "%KEY_FILE%"
if errorlevel 1 (
  del "%KEY_FILE%"
  echo The master key could not be created.
  exit /b 1
)
:keyready

echo.
echo [1/4] Pulling the images named in the compose file...
rem The compose files pin release tags (for example jchristn77/armada-server:v2.1.0); edit the tags to move
rem to another release before running this.
docker compose -f "%COMPOSE_FILE%" pull
if errorlevel 1 exit /b 1

echo.
echo [2/4] Stopping the stack (volumes are preserved)...
rem Never pass --timeout to "down": each container has its own stop time (stop_grace_period in the compose file), stored
rem when it was created. An Admiral container from before that setting has none and would be killed after Docker's 10
rem seconds, so it is stopped here first, with the same 120 seconds.
for %%S in (armada-server armada-demo) do (
  for /f "usebackq delims=" %%C in (`docker compose -f "%COMPOSE_FILE%" ps -q %%S 2^>nul`) do (
    for /f "usebackq delims=" %%T in (`docker inspect -f "{{if not .Config.StopTimeout}}unset{{end}}" %%C`) do (
      if "%%T"=="unset" docker stop -t 120 %%C
    )
  )
)
docker compose -f "%COMPOSE_FILE%" down
if errorlevel 1 exit /b 1

echo.
echo [3/4] Starting the stack...
docker compose -f "%COMPOSE_FILE%" up -d
if errorlevel 1 exit /b 1

echo.
echo [4/4] Container status:
docker ps -a

echo.
echo Update complete.
endlocal
exit /b 0
