@echo off
rem ============================================================================
rem  apply.bat - apply the Armada hosted platform base (or an overlay of it) to
rem  the current kubectl context and wait for the rollout.
rem
rem  Creates the namespace and the Secrets from secrets.yaml (copy
rem  secrets.example.yaml and replace every REPLACE_ME value), then applies the
rem  kustomization. For minikube use its own scripts instead.
rem
rem  Usage:   apply.bat [kustomization-directory]
rem  Default: this directory (k8s\)
rem ============================================================================
setlocal
set "SCRIPT_DIR=%~dp0"
set "TARGET=%~1"
if "%TARGET%"=="" set "TARGET=%SCRIPT_DIR%."
if /i "%TARGET%"=="-h" goto usage
if /i "%TARGET%"=="--help" goto usage

where kubectl >nul 2>&1 || (echo kubectl is not on PATH. & exit /b 1)

set "SECRETS_FILE=%SCRIPT_DIR%secrets.yaml"
if not exist "%SECRETS_FILE%" (
  echo %SECRETS_FILE% not found. Copy secrets.example.yaml to secrets.yaml and replace the REPLACE_ME values.
  exit /b 1
)
findstr /r /c:"ARMADA_INITIAL_ADMIN_PASSWORD: *REPLACE_ME" /c:"ARMADA_MASTER_KEY: *REPLACE_ME" /c:"ARMADA_PROXY_PASSWORD: *REPLACE_ME" "%SECRETS_FILE%" >nul
if not errorlevel 1 (
  echo %SECRETS_FILE% still has a placeholder admin password, master key or proxy password.
  exit /b 1
)

kubectl config current-context
kubectl apply -f "%SCRIPT_DIR%namespace.yaml" || exit /b 1
kubectl apply -f "%SECRETS_FILE%" || exit /b 1
kubectl apply -k "%TARGET%" || exit /b 1

kubectl -n armada rollout status statefulset/armada-admiral --timeout=900s || exit /b 1
for %%D in (armada-dashboard armada-proxy armada-onboarding) do (
  kubectl -n armada rollout status deployment/%%D --timeout=300s
  if errorlevel 1 echo WARNING: %%D is not ready yet.
)
echo Done.
exit /b 0

:usage
echo Usage: apply.bat [kustomization-directory]
exit /b 0
