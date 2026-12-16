@echo off
rem ============================================================================
rem  reset.bat - delete the armada namespace in minikube, with its volumes: the
rem  Admiral database, the onboarding database, logs and docks. Destructive.
rem
rem  Usage:   reset.bat [--yes] [--delete-cluster]
rem    --yes             do not ask for confirmation
rem    --delete-cluster  also delete the whole minikube profile
rem  Environment: MINIKUBE_PROFILE (armada)
rem ============================================================================
setlocal
if "%MINIKUBE_PROFILE%"=="" (set "PROFILE=armada") else (set "PROFILE=%MINIKUBE_PROFILE%")
set "YES=false"
set "DELETE_CLUSTER=false"

:parse
if "%~1"=="" goto parsed
if /i "%~1"=="--yes" (set "YES=true" & shift & goto parse)
if /i "%~1"=="--delete-cluster" (set "DELETE_CLUSTER=true" & shift & goto parse)
echo Usage: reset.bat [--yes] [--delete-cluster]
exit /b 1
:parsed

if not "%YES%"=="true" (
  set /p "ANSWER=Delete the armada namespace and all its data in minikube profile %PROFILE%? Type yes: "
)
if not "%YES%"=="true" if not "%ANSWER%"=="yes" (
  echo Cancelled.
  exit /b 1
)

kubectl --context %PROFILE% delete namespace armada --ignore-not-found --wait=true || exit /b 1
echo Namespace armada deleted with its volumes. Run start.bat to start fresh.

if "%DELETE_CLUSTER%"=="true" minikube delete -p %PROFILE%
