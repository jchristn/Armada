@echo off
rem ============================================================================
rem  stop.bat - stop the minikube profile that runs Armada. Data is kept;
rem  start.bat brings it back.
rem
rem  Usage:   stop.bat
rem  Environment: MINIKUBE_PROFILE (armada)
rem ============================================================================
setlocal
if "%MINIKUBE_PROFILE%"=="" (set "PROFILE=armada") else (set "PROFILE=%MINIKUBE_PROFILE%")
if not "%~1"=="" (
  echo Usage: stop.bat
  exit /b 1
)
minikube -p %PROFILE% stop
