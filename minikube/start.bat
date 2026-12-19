@echo off
rem ============================================================================
rem  start.bat - run the Armada hosted platform on minikube.
rem
rem  Starts (or reuses) the minikube profile "armada" with the ingress addon,
rem  builds the Armada images into minikube from this checkout, creates the
rem  Secrets from minikube\secrets.yaml, applies the minikube overlay and waits
rem  for the rollout. Safe to run again.
rem
rem  Usage:   start.bat [--load | --skip-images]
rem    --load         load images already built in the local Docker daemon
rem    --skip-images  use the images already in minikube
rem
rem  Environment: MINIKUBE_PROFILE (armada), MINIKUBE_MEMORY (6144),
rem               MINIKUBE_CPUS (4), MINIKUBE_CNI (calico; enforces NetworkPolicy)
rem ============================================================================
setlocal EnableDelayedExpansion
set "SCRIPT_DIR=%~dp0"
for %%I in ("%SCRIPT_DIR%..") do set "REPO_ROOT=%%~fI"
if "%MINIKUBE_PROFILE%"=="" (set "PROFILE=armada") else (set "PROFILE=%MINIKUBE_PROFILE%")
if "%MINIKUBE_MEMORY%"=="" (set "MEMORY=6144") else (set "MEMORY=%MINIKUBE_MEMORY%")
if "%MINIKUBE_CPUS%"=="" (set "CPUS=4") else (set "CPUS=%MINIKUBE_CPUS%")
if "%MINIKUBE_CNI%"=="" (set "CNI=calico") else (set "CNI=%MINIKUBE_CNI%")
set "IMAGES=build"

:parse
if "%~1"=="" goto parsed
if /i "%~1"=="--load" (set "IMAGES=load" & shift & goto parse)
if /i "%~1"=="--skip-images" (set "IMAGES=skip" & shift & goto parse)
if /i "%~1"=="-h" goto usage
if /i "%~1"=="--help" goto usage
echo Unknown argument: %~1 (see --help)
exit /b 1
:usage
echo Usage: start.bat [--load ^| --skip-images]
exit /b 0
:parsed

where minikube >nul 2>&1 || (echo minikube is not on PATH. & exit /b 1)
where kubectl >nul 2>&1 || (echo kubectl is not on PATH. & exit /b 1)

rem The release tag pinned in the base manifests (for example v2.0.0).
set "TAG="
for /f "tokens=3 delims=:" %%T in ('findstr /r /c:"image: jchristn77/armada-server:v" "%REPO_ROOT%\k8s\admiral\statefulset.yaml"') do if not defined TAG set "TAG=%%T"
if not defined TAG (echo Could not read the image tag from k8s\admiral\statefulset.yaml. & exit /b 1)

set "SECRETS_FILE=%SCRIPT_DIR%secrets.yaml"
if not exist "%SECRETS_FILE%" (
  copy "%SCRIPT_DIR%secrets.example.yaml" "%SECRETS_FILE%" >nul
  echo Created %SECRETS_FILE% from secrets.example.yaml.
  echo Replace the REPLACE_ME values ^(at least the admin password, the master key and the proxy password^), then run start.bat again.
  exit /b 1
)
findstr /r /c:"ARMADA_INITIAL_ADMIN_PASSWORD: *REPLACE_ME" /c:"ARMADA_MASTER_KEY: *REPLACE_ME" /c:"ARMADA_PROXY_PASSWORD: *REPLACE_ME" "%SECRETS_FILE%" >nul
if not errorlevel 1 (
  echo %SECRETS_FILE% still has a placeholder admin password, master key or proxy password. Replace it, then run start.bat again.
  exit /b 1
)

echo [1/5] Starting minikube profile %PROFILE%...
minikube -p %PROFILE% status >nul 2>&1
if errorlevel 1 (
  minikube start -p %PROFILE% --memory=%MEMORY% --cpus=%CPUS% --cni=%CNI%
  if errorlevel 1 exit /b 1
) else (
  echo       already running
)
minikube -p %PROFILE% addons enable ingress
if errorlevel 1 exit /b 1

echo [2/5] Images (%IMAGES%, tag %TAG%)...
call :image armada-server src\Armada.Server\Dockerfile || exit /b 1
call :image armada-dashboard src\Armada.Dashboard\Dockerfile || exit /b 1
call :image armada-proxy src\Armada.Proxy\Dockerfile || exit /b 1
call :image armada-onboarding src\Armada.Onboarding\Dockerfile || exit /b 1

echo [3/5] Namespace and Secrets...
kubectl --context %PROFILE% apply -f "%REPO_ROOT%\k8s\namespace.yaml" || exit /b 1
kubectl --context %PROFILE% apply -f "%SECRETS_FILE%" || exit /b 1

echo [4/5] Applying the minikube overlay...
kubectl --context %PROFILE% apply -k "%SCRIPT_DIR%." || exit /b 1

echo [5/5] Waiting for the rollout...
kubectl --context %PROFILE% -n armada rollout status statefulset/armada-admiral --timeout=600s || exit /b 1
for %%D in (armada-dashboard armada-proxy armada-onboarding) do (
  kubectl --context %PROFILE% -n armada rollout status deployment/%%D --timeout=180s
  if errorlevel 1 echo WARNING: %%D is not ready yet ^(kubectl -n armada describe deployment %%D^).
)

echo.
call "%SCRIPT_DIR%urls.bat"
exit /b 0

:image
set "IMAGE=jchristn77/%~1:%TAG%"
if "%IMAGES%"=="skip" exit /b 0
if "%IMAGES%"=="load" (
  echo       loading %IMAGE%
  minikube -p %PROFILE% image load %IMAGE%
  exit /b !errorlevel!
)
if not exist "%REPO_ROOT%\%~2" (
  echo       WARNING: %~2 not found; %IMAGE% was not built ^(its pods will not start^).
  exit /b 0
)
echo       building %IMAGE%
pushd "%REPO_ROOT%"
set "DOCKERFILE=%~2"
minikube -p %PROFILE% image build -t %IMAGE% -f !DOCKERFILE:\=/! .
set "RC=!errorlevel!"
popd
exit /b %RC%
